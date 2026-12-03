using AutoMapper;
using GrupoTecnofix_Api.BLL.Cobranca;
using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.Data;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Data.Repositories;
using GrupoTecnofix_Api.Dtos.Retorno;
using GrupoTecnofix_Api.Mappings;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static GrupoTecnofix_Api.Tests.Cobranca.RetornoArquivoBuilder;

namespace GrupoTecnofix_Api.Tests.Cobranca;

// Parser/layout NAO validado contra arquivo real do banco (testes usam arquivos sinteticos).
public class RetornosServiceTests
{
    private sealed class FakeUser : ICurrentUserService
    {
        public int GetUsuarioLogadoId() => 7;
    }

    private sealed class TestDb : AppDbContext
    {
        public bool Throw { get; set; }
        public bool TransienteNoPrimeiroSave { get; set; }
        public TestDb(DbContextOptions<AppDbContext> o) : base(o) { }
        public override Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            if (Throw) throw new InvalidOperationException("falha inesperada");
            if (TransienteNoPrimeiroSave) { TransienteNoPrimeiroSave = false; throw new TransienteTeste(); }
            foreach (var e in ChangeTracker.Entries<ParcelaReceber>().Where(e => e.State == EntityState.Added && e.Entity.RowVersion == null!))
                e.Entity.RowVersion = new byte[8];
            return base.SaveChangesAsync(ct);
        }
    }

    private static readonly DateOnly Hoje = DateOnly.FromDateTime(DateTime.Today);
    private static readonly DateOnly Ontem = Hoje.AddDays(-1);

    private static (RetornosService svc, TestDb db) Criar(int empresaConta = 1, string estrategia = "NF_PARCELA")
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new TestDb(opts);
        db.Empresas.Add(new Empresa { IdEmpresa = 1, Bairro = "b", Cep = "0", Cnpj = "12345678000195", Endereco = "e", NomeFantasia = "f", RazaoSocial = "Tecnofix Ltda", Regime = "1" });
        db.Empresas.Add(new Empresa { IdEmpresa = 2, Bairro = "b", Cep = "0", Cnpj = "12345678000276", Endereco = "e", NomeFantasia = "f", RazaoSocial = "Outra Ltda", Regime = "1" });
        db.Clientes.Add(new Cliente { IdCliente = 1, Nome = "Cliente Um", Fantasia = "f", Contato = "c", Email = "e", Cep = "0", Endereco = "e", Bairro = "b" });
        db.ContaBancaria.Add(new ContaBancarium
        {
            IdContaBancaria = 1, IdEmpresa = empresaConta, Descricao = "Itau", CodigoBanco = "341", Agencia = "0123", Conta = "45678", ContaDigito = "9",
            Carteira = "109", Provedor = "CNAB400_ITAU", EstrategiaNossoNumero = estrategia, ProximaSequenciaRemessa = 1, Padrao = true, Ativo = true, DataCadastro = DateTime.Now
        });
        db.SaveChanges();
        var mapper = new MapperConfiguration(c => { c.AddProfile<TitulosReceberProfile>(); c.AddProfile<ContasBancariasProfile>(); },
            Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();
        var user = new FakeUser();
        var contas = new ContasBancariasService(new ContasBancariasRepository(db), user, mapper);
        var titulos = new TitulosReceberService(new TitulosReceberRepository(db), contas, user, mapper);
        var factory = new ProvedorCobrancaFactory(new IProvedorCobranca[] { new Cnab400Itau() });
        return (new RetornosService(new RetornosRepository(db), titulos, factory, user), db);
    }

    // Titulo com 'n' parcelas de 'valor', todas com o MESMO vencimento; nosso numero = NF(6)+parcela, ja "remetidas" (IdRemessaVigente=99).
    private static int[] Titulo(TestDb db, long nf, int n, decimal valor = 100m, int idConta = 1)
    {
        var t = new TituloReceber
        {
            IdCliente = 1, IdEmpresa = 1, NumeroDocumento = nf.ToString(), DataEmissao = Ontem, ValorTotal = valor * n, Status = "ABERTO", DataCadastro = DateTime.Now
        };
        for (var i = 1; i <= n; i++)
            t.ParcelaRecebers.Add(new ParcelaReceber
            {
                Numero = (byte)i, Desdobramento = ((char)(64 + i)).ToString(), VencimentoOriginal = new DateOnly(2026, 12, 5), ValorOriginal = valor, Saldo = valor,
                Status = "ABERTA", NossoNumero = nf.ToString("D6") + i, IdContaBancaria = idConta, IdRemessaVigente = 99,
                RowVersion = new byte[8], ChaveIdempotencia = $"T{nf}:{i}:{Guid.NewGuid():N}", DataCadastro = DateTime.Now
            });
        db.TituloRecebers.Add(t);
        db.SaveChanges();
        return t.ParcelaRecebers.OrderBy(p => p.Numero).Select(p => p.IdParcelaReceber).ToArray();
    }

    private static Task<RetornoDetalheDto> Proc(RetornosService svc, params string[] detalhes)
        => svc.ProcessarAsync(1, "RT.txt", Stream(Arquivo(detalhes)), default);

    private static string D(string nosso, decimal pago, string oc = "06", decimal juros = 0, decimal desc = 0, DateOnly? cred = null, DateOnly? ocData = null,
        string seu = "12345", decimal valTit = 100m, DateOnly? venc = null)
        => Detalhe(nosso, oc, dataOcorrencia: ocData ?? Ontem, credito: cred ?? Ontem, pago: pago, juros: juros, desconto: desc,
            seuNumero: seu, valorTitulo: valTit, vencimento: venc ?? new DateOnly(2026, 12, 5));

    [Fact]
    public async Task Liquida_parcelas_A_a_F_de_uma_NF()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 6);
        var r = await Proc(svc, Enumerable.Range(1, 6).Select(i => D("012345" + i, 100m)).ToArray());

        Assert.Equal(6, r.TotalItens);
        Assert.Equal(6, r.TotalBaixados);
        Assert.Equal(0, r.TotalDivergencias);
        var parcelas = await db.ParcelaRecebers.AsNoTracking().OrderBy(p => p.Numero).ToListAsync();
        Assert.Equal(6, parcelas.Count);
        Assert.All(parcelas, p => { Assert.Equal(0m, p.Saldo); Assert.Equal("PAGA", p.Status); });
        Assert.Equal("PAGO", (await db.TituloRecebers.AsNoTracking().SingleAsync()).Status);
        var baixas = await db.BaixaRecebers.AsNoTracking().ToListAsync();
        Assert.Equal(6, baixas.Count);
        Assert.All(baixas, b => { Assert.Equal("RETORNO", b.Origem); Assert.Equal("PAGAMENTO", b.Tipo); Assert.Equal(r.IdRetorno, b.IdRetorno); Assert.Equal(Ontem, b.DataPagamento); });
        Assert.Equal(6, await db.RetornoItems.CountAsync(i => i.Resultado == "PROCESSADO" && i.IdParcelaReceber != null));
        var ret = await db.Retornos.AsNoTracking().SingleAsync();
        Assert.Equal(64, ret.HashArquivo.Length);
        Assert.NotNull(ret.Conteudo);
    }

    [Fact]
    public async Task Mesmo_arquivo_de_novo_e_Conflict_e_nada_muda()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 2);
        var bytes = Arquivo(new[] { D("0123451", 100m) });
        await svc.ProcessarAsync(1, "a.txt", Stream(bytes), default);
        var baixas = await db.BaixaRecebers.CountAsync();

        var ex = await Assert.ThrowsAsync<ConflictException>(() => svc.ProcessarAsync(1, "a.txt", Stream(bytes), default));
        Assert.Contains("já processado", ex.Message);
        Assert.Equal(1, await db.Retornos.CountAsync());
        Assert.Equal(baixas, await db.BaixaRecebers.CountAsync());
    }

    [Fact]
    public async Task Nosso_numero_desconhecido_e_divergencia_e_os_demais_processam()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        var r = await Proc(svc, D("0999991", 100m), D("0123451", 100m));
        Assert.Equal(1, r.TotalBaixados);
        Assert.Equal(1, r.TotalDivergencias);
        var div = Assert.Single(r.Itens, i => i.Resultado == "DIVERGENCIA");
        Assert.Equal("0999991", div.NossoNumero);
        Assert.Null(div.IdParcelaReceber);
        Assert.Contains("desconhecido", div.Erro);
        Assert.Equal("PAGA", (await db.ParcelaRecebers.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task Rejeicao_libera_a_parcela_e_grava_motivo()
    {
        var (svc, db) = Criar();
        var ids = Titulo(db, 12345, 1);
        var r = await Proc(svc, Detalhe("0123451", "03", erros: "03  0500", dataOcorrencia: Ontem));
        var p = await db.ParcelaRecebers.AsNoTracking().SingleAsync();
        Assert.Null(p.IdRemessaVigente);
        Assert.Null(p.NossoNumero);
        Assert.Equal("ABERTA", p.Status);
        var item = await db.RetornoItems.AsNoTracking().SingleAsync();
        Assert.Equal("PROCESSADO", item.Resultado);
        Assert.Equal(ids[0], item.IdParcelaReceber);
        Assert.Contains("03", item.Erro);
        Assert.Equal(0, r.TotalBaixados);
        Assert.Equal("0123451", item.NossoNumero);
    }

    [Fact]
    public async Task Entrada_confirmada_baixado_e_protestado_sao_IGNORADO_sem_mudar_estado()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 3);
        var r = await Proc(svc, D("0123451", 0, "02"), D("0123452", 0, "09"), D("0123453", 0, "23"));
        Assert.All(r.Itens, i => Assert.Equal("IGNORADO", i.Resultado));
        var ps = await db.ParcelaRecebers.AsNoTracking().ToListAsync();
        Assert.All(ps, p => { Assert.Equal("ABERTA", p.Status); Assert.Equal(100m, p.Saldo); Assert.NotNull(p.NossoNumero); Assert.Equal(99, p.IdRemessaVigente); });
    }

    [Theory]
    [MemberData(nameof(ArquivosInvalidos))]
    public async Task Arquivo_invalido_e_BadRequest_sem_baixa_nem_retorno(byte[] bytes)
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        await Assert.ThrowsAsync<BadRequestException>(() => svc.ProcessarAsync(1, "x.txt", Stream(bytes), default));
        Assert.Equal(0, await db.Retornos.CountAsync());
        Assert.Equal(0, await db.RetornoItems.CountAsync());
        Assert.Equal(0, await db.BaixaRecebers.CountAsync());
        Assert.Equal(100m, (await db.ParcelaRecebers.AsNoTracking().SingleAsync()).Saldo);
    }

    public static IEnumerable<object[]> ArquivosInvalidos()
    {
        yield return new object[] { Array.Empty<byte>() };
        yield return new object[] { Arquivo(new[] { Detalhe("0123451", pago: 100m)[..399] }) };
        yield return new object[] { Arquivo(new[] { Detalhe("0123451", pago: 100m) }, header: Linha((1, "01REMESSA01COBRANCA"))) };
        yield return new object[] { Arquivo(new[] { Detalhe("0123451", pago: 100m) }, comTrailer: false) };
        yield return new object[] { new byte[2 * 1024 * 1024 + 1] };
    }

    [Fact]
    public async Task Conta_inexistente_e_KeyNotFound()
    {
        var (svc, _) = Criar();
        await Assert.ThrowsAsync<KeyNotFoundException>(() => svc.ProcessarAsync(99, "x.txt", Stream(Arquivo(Array.Empty<string>())), default));
    }

    [Fact]
    public async Task Parcelas_da_mesma_NF_com_mesmo_vencimento_nao_se_afetam()
    {
        var (svc, db) = Criar();
        var ids = Titulo(db, 12345, 2);
        await Proc(svc, D("0123452", 100m));
        var ps = await db.ParcelaRecebers.AsNoTracking().OrderBy(p => p.Numero).ToListAsync();
        Assert.Equal("ABERTA", ps[0].Status);
        Assert.Equal(100m, ps[0].Saldo);
        Assert.Equal("PAGA", ps[1].Status);
        Assert.Equal(ids[1], (await db.BaixaRecebers.AsNoTracking().SingleAsync()).IdParcelaReceber);
        Assert.Equal("PARCIAL", (await db.TituloRecebers.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task Parcela_ja_paga_em_outro_arquivo_e_divergencia_sem_nova_baixa()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        await Proc(svc, D("0123451", 100m));
        var r = await Proc(svc, D("0123451", 100m, ocData: Ontem.AddDays(-1), cred: Ontem.AddDays(-1)));
        var item = Assert.Single(r.Itens);
        Assert.Equal("DIVERGENCIA", item.Resultado);
        Assert.Equal(0, r.TotalBaixados);
        Assert.Equal(1, await db.BaixaRecebers.CountAsync());
    }

    [Fact]
    public async Task Mesmo_nosso_numero_duas_vezes_no_mesmo_arquivo_aplica_so_a_primeira()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        var r = await Proc(svc, D("0123451", 40m), D("0123451", 40m));
        Assert.Equal(1, r.TotalBaixados);
        Assert.Equal(1, r.TotalDivergencias);
        Assert.Equal(60m, (await db.ParcelaRecebers.AsNoTracking().SingleAsync()).Saldo);
        Assert.Equal(1, await db.BaixaRecebers.CountAsync());
    }

    [Fact]
    public async Task Valor_menor_que_o_saldo_baixa_parcial()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        await Proc(svc, D("0123451", 40m, "07"));
        var p = await db.ParcelaRecebers.AsNoTracking().SingleAsync();
        Assert.Equal(60m, p.Saldo);
        Assert.Equal("PARCIAL", p.Status);
        Assert.Equal("PARCIAL", (await db.TituloRecebers.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task Valor_maior_que_o_saldo_e_divergencia_sem_excecao()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        var r = await Proc(svc, D("0123451", 150m));
        var item = Assert.Single(r.Itens);
        Assert.Equal("DIVERGENCIA", item.Resultado);
        Assert.Contains("150", item.Erro);
        Assert.Contains("100", item.Erro);
        Assert.Equal(100m, (await db.ParcelaRecebers.AsNoTracking().SingleAsync()).Saldo);
        Assert.Equal(0, await db.BaixaRecebers.CountAsync());
    }

    [Fact]
    public async Task Juros_e_desconto_do_arquivo_geram_linhas_e_principal_correto()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        // pago 107,50 - juros 10,00 + desconto 2,50 = principal 100,00
        await Proc(svc, D("0123451", 107.50m, juros: 10m, desc: 2.50m));
        var baixas = await db.BaixaRecebers.AsNoTracking().OrderBy(b => b.IdBaixaReceber).ToListAsync();
        Assert.Equal(new[] { "PAGAMENTO", "JUROS", "DESCONTO" }, baixas.Select(b => b.Tipo));
        Assert.Equal(new[] { 107.50m, 10m, 2.50m }, baixas.Select(b => b.Valor));
        Assert.Single(baixas.Select(b => b.DataBaixa).Distinct());
        var p = await db.ParcelaRecebers.AsNoTracking().SingleAsync();
        Assert.Equal(0m, p.Saldo);
        Assert.Equal("PAGA", p.Status);
    }

    [Fact]
    public async Task Regra_de_data_empresa_1_usa_credito_outra_usa_ocorrencia()
    {
        var cred = Ontem.AddDays(-3);
        var oco = Ontem.AddDays(-5);
        var (svc1, db1) = Criar(empresaConta: 1);
        Titulo(db1, 12345, 1);
        await Proc(svc1, D("0123451", 100m, cred: cred, ocData: oco));
        Assert.Equal(cred, (await db1.BaixaRecebers.AsNoTracking().SingleAsync()).DataPagamento);

        var (svc2, db2) = Criar(empresaConta: 2);
        Titulo(db2, 12345, 1);
        await Proc(svc2, D("0123451", 100m, cred: cred, ocData: oco));
        Assert.Equal(oco, (await db2.BaixaRecebers.AsNoTracking().SingleAsync()).DataPagamento);
    }

    [Fact]
    public async Task Credito_futuro_baixa_com_data_da_ocorrencia_em_vez_de_divergencia()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        var r = await Proc(svc, D("0123451", 100m, cred: Hoje.AddDays(3), ocData: Ontem));
        Assert.Equal(1, r.TotalBaixados);
        Assert.Equal(Ontem, (await db.BaixaRecebers.AsNoTracking().SingleAsync()).DataPagamento);
        Assert.Equal("PAGA", (await db.ParcelaRecebers.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task Credito_e_ocorrencia_futuros_baixam_com_hoje()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        await Proc(svc, D("0123451", 100m, cred: Hoje.AddDays(3), ocData: Hoje.AddDays(1)));
        Assert.Equal(Hoje, (await db.BaixaRecebers.AsNoTracking().SingleAsync()).DataPagamento);
    }

    [Fact]
    public async Task Linha_com_erro_de_leitura_vira_item_ERRO_e_as_demais_processam()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 2);
        var ruim = D("0123451", 100m).Remove(253, 13).Insert(253, "ABCDEFGHIJKLM");
        var r = await Proc(svc, ruim, D("0123452", 100m));
        Assert.Contains(r.Itens, i => i.Resultado == "ERRO");
        Assert.Equal(1, r.TotalBaixados);
        Assert.Equal("ABERTA", (await db.ParcelaRecebers.AsNoTracking().SingleAsync(p => p.Numero == 1)).Status);
    }

    [Fact]
    public async Task Acentos_1252_no_arquivo_nao_quebram()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        var linha = D("0123451", 100m).Remove(314, 14).Insert(314, "JOSÉ AÇAÍ ÑOÑO");
        var r = await Proc(svc, linha);
        Assert.Equal(1, r.TotalBaixados);
    }

    [Fact]
    public async Task SaveChanges_que_lanca_nao_deixa_Retorno_itens_nem_baixas_no_banco()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 2);
        db.Throw = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => Proc(svc, D("0123451", 100m), D("0123452", 100m)));
        db.Throw = false;
        Assert.Equal(0, await db.Retornos.AsNoTracking().CountAsync());
        Assert.Equal(0, await db.RetornoItems.AsNoTracking().CountAsync());
        Assert.Equal(0, await db.BaixaRecebers.AsNoTracking().CountAsync());
        Assert.All(await db.ParcelaRecebers.AsNoTracking().ToListAsync(), p => Assert.Equal(100m, p.Saldo));
    }

    // ---- 2o fator (I2) ----
    [Fact]
    public async Task Seu_numero_diferente_da_NF_do_nosso_numero_e_divergencia()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        var r = await Proc(svc, D("0123451", 100m, seu: "99999"));
        var i = Assert.Single(r.Itens);
        Assert.Equal("DIVERGENCIA", i.Resultado);
        Assert.Contains("Seu número", i.Erro);
        Assert.Equal(0, await db.BaixaRecebers.CountAsync());
    }

    [Fact]
    public async Task Seu_numero_com_digito_de_parcela_do_legado_confere()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        var r = await Proc(svc, D("0123451", 100m, seu: "0123451"));
        Assert.Equal("PROCESSADO", Assert.Single(r.Itens).Resultado);
    }

    [Fact]
    public async Task Seu_numero_nao_numerico_e_pulado()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        var r = await Proc(svc, D("0123451", 100m, seu: "ABC"));
        Assert.Equal("PROCESSADO", Assert.Single(r.Itens).Resultado);
    }

    [Fact]
    public async Task Valor_do_titulo_diferente_do_valor_original_e_divergencia()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        var r = await Proc(svc, D("0123451", 100m, valTit: 250m));
        var i = Assert.Single(r.Itens);
        Assert.Equal("DIVERGENCIA", i.Resultado);
        Assert.Contains("Valor do título", i.Erro);
        Assert.Equal(0, await db.BaixaRecebers.CountAsync());
    }

    [Fact]
    public async Task Vencimento_diferente_do_original_e_do_acordado_e_divergencia_mas_acordado_confere()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 2);
        var p2 = await db.ParcelaRecebers.SingleAsync(p => p.Numero == 2);
        p2.VencimentoAcordado = new DateOnly(2027, 1, 20);
        await db.SaveChangesAsync();

        var r = await Proc(svc, D("0123451", 100m, venc: new DateOnly(2026, 12, 6)), D("0123452", 100m, venc: new DateOnly(2027, 1, 20)));
        var i1 = r.Itens.Single(i => i.NossoNumero == "0123451");
        Assert.Equal("DIVERGENCIA", i1.Resultado);
        Assert.Contains("Vencimento", i1.Erro);
        Assert.Equal("PROCESSADO", r.Itens.Single(i => i.NossoNumero == "0123452").Resultado);
    }

    [Fact]
    public async Task Parcela_parcialmente_paga_e_reenviada_volta_com_o_saldo_e_baixa()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        var p = await db.ParcelaRecebers.SingleAsync();
        p.Saldo = 60m;
        p.Status = "PARCIAL";
        await db.SaveChangesAsync();

        var r = await Proc(svc, D("0123451", 60m, valTit: 60m));
        Assert.Equal("PROCESSADO", Assert.Single(r.Itens).Resultado);
        var pa = await db.ParcelaRecebers.AsNoTracking().SingleAsync();
        Assert.Equal(0m, pa.Saldo);
        Assert.Equal("PAGA", pa.Status);
    }

    [Fact]
    public async Task Valor_do_titulo_que_nao_e_original_nem_saldo_e_divergencia()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        var p = await db.ParcelaRecebers.SingleAsync();
        p.Saldo = 60m;
        p.Status = "PARCIAL";
        await db.SaveChangesAsync();

        var r = await Proc(svc, D("0123451", 60m, valTit: 75m));
        Assert.Equal("DIVERGENCIA", Assert.Single(r.Itens).Resultado);
        Assert.Equal(0, await db.BaixaRecebers.CountAsync());
    }

    [Fact]
    public async Task Caso_legitimo_completo_com_vencimento_acordado_tudo_confere_e_parcela_fica_PAGA()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        var p = await db.ParcelaRecebers.SingleAsync();
        p.VencimentoAcordado = new DateOnly(2027, 1, 20);
        await db.SaveChangesAsync();

        var r = await Proc(svc, D("0123451", 100m, seu: "12345", valTit: 100m, venc: new DateOnly(2027, 1, 20)));
        var i = Assert.Single(r.Itens);
        Assert.Equal("PROCESSADO", i.Resultado);
        Assert.Null(i.Erro);
        Assert.Equal("PAGA", (await db.ParcelaRecebers.AsNoTracking().SingleAsync()).Status);
        Assert.Equal("PAGO", (await db.TituloRecebers.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task Seu_numero_com_sufixo_de_letra_compara_os_digitos_iniciais()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 2);
        var r = await Proc(svc, D("0123451", 100m, seu: "12345A"), D("0123452", 100m, seu: "99999B"));
        Assert.Equal("PROCESSADO", r.Itens.Single(i => i.NossoNumero == "0123451").Resultado);
        var div = r.Itens.Single(i => i.NossoNumero == "0123452");
        Assert.Equal("DIVERGENCIA", div.Resultado);
        Assert.Contains("Seu número", div.Erro);
    }

    // ---- estrategia SEQUENCIAL (a chave nao contem a NF: (a) pulado; (b)/(c) obrigatorios quando legiveis) ----
    private static async Task<int> TituloSeq(TestDb db, string nosso = "0000007")
    {
        var ids = Titulo(db, 12345, 1);
        var p = await db.ParcelaRecebers.SingleAsync();
        p.NossoNumero = nosso;
        await db.SaveChangesAsync();
        return ids[0];
    }

    [Fact]
    public async Task Sequencial_liquidacao_pula_o_seu_numero_e_baixa_quando_valor_e_vencimento_conferem()
    {
        var (svc, db) = Criar(estrategia: "SEQUENCIAL");
        await TituloSeq(db);
        var r = await Proc(svc, D("0000007", 100m, seu: "99999", valTit: 100m, venc: new DateOnly(2026, 12, 5)));
        Assert.Equal("PROCESSADO", Assert.Single(r.Itens).Resultado);
        Assert.Equal("PAGA", (await db.ParcelaRecebers.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task Sequencial_liquidacao_com_valor_divergente_e_divergencia()
    {
        var (svc, db) = Criar(estrategia: "SEQUENCIAL");
        await TituloSeq(db);
        var r = await Proc(svc, D("0000007", 100m, valTit: 250m));
        var i = Assert.Single(r.Itens);
        Assert.Equal("DIVERGENCIA", i.Resultado);
        Assert.Contains("Valor do título", i.Erro);
        Assert.Equal(0, await db.BaixaRecebers.CountAsync());
    }

    [Fact]
    public async Task Sequencial_liquidacao_com_vencimento_divergente_e_divergencia()
    {
        var (svc, db) = Criar(estrategia: "SEQUENCIAL");
        await TituloSeq(db);
        var r = await Proc(svc, D("0000007", 100m, venc: new DateOnly(2026, 12, 6)));
        var i = Assert.Single(r.Itens);
        Assert.Equal("DIVERGENCIA", i.Resultado);
        Assert.Contains("Vencimento", i.Erro);
        Assert.Equal(0, await db.BaixaRecebers.CountAsync());
    }

    [Fact]
    public async Task Sequencial_rejeicao_com_vencimento_divergente_nao_libera_a_parcela()
    {
        var (svc, db) = Criar(estrategia: "SEQUENCIAL");
        await TituloSeq(db);
        var r = await Proc(svc, Detalhe("0000007", "03", erros: "03", dataOcorrencia: Ontem, vencimento: new DateOnly(2026, 12, 6)));
        var i = Assert.Single(r.Itens);
        Assert.Equal("DIVERGENCIA", i.Resultado);
        Assert.Contains("Vencimento", i.Erro);
        var p = await db.ParcelaRecebers.AsNoTracking().SingleAsync();
        Assert.Equal("0000007", p.NossoNumero);
        Assert.Equal(99, p.IdRemessaVigente);
    }

    [Fact]
    public async Task Sequencial_rejeicao_com_vencimento_conferindo_libera_a_parcela()
    {
        var (svc, db) = Criar(estrategia: "SEQUENCIAL");
        await TituloSeq(db);
        var r = await Proc(svc, Detalhe("0000007", "03", erros: "03", dataOcorrencia: Ontem, vencimento: new DateOnly(2026, 12, 5)));
        Assert.Equal("PROCESSADO", Assert.Single(r.Itens).Resultado);
        var p = await db.ParcelaRecebers.AsNoTracking().SingleAsync();
        Assert.Null(p.NossoNumero);
        Assert.Null(p.IdRemessaVigente);
    }

    [Fact]
    public async Task Seu_numero_que_comeca_por_letra_tem_a_conferencia_a_pulada_documentado()
    {
        // 'A12345' nao tem digitos iniciais: (a) e pulado (nao e divergencia); (b) e (c) continuam valendo.
        var (svc, db) = Criar();
        Titulo(db, 12345, 2);
        var r = await Proc(svc, D("0123451", 100m, seu: "A12345"), D("0123452", 100m, seu: "A12345", valTit: 250m));
        Assert.Equal("PROCESSADO", r.Itens.Single(i => i.NossoNumero == "0123451").Resultado);
        Assert.Equal("DIVERGENCIA", r.Itens.Single(i => i.NossoNumero == "0123452").Resultado);
    }

    [Fact]
    public async Task Rejeicao_com_seu_numero_com_letra_inicial_exige_o_vencimento()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        var r = await Proc(svc, Detalhe("0123451", "03", erros: "03", dataOcorrencia: Ontem, seuNumero: "A12345", vencimento: new DateOnly(2026, 12, 6)));
        Assert.Equal("DIVERGENCIA", Assert.Single(r.Itens).Resultado);
        Assert.NotNull((await db.ParcelaRecebers.AsNoTracking().SingleAsync()).NossoNumero);
    }

    [Fact]
    public async Task Rejeicao_com_seu_numero_divergente_nao_libera_a_parcela()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        var r = await Proc(svc, Detalhe("0123451", "03", erros: "03", dataOcorrencia: Ontem, seuNumero: "99999"));
        Assert.Equal("DIVERGENCIA", Assert.Single(r.Itens).Resultado);
        var p = await db.ParcelaRecebers.AsNoTracking().SingleAsync();
        Assert.Equal(99, p.IdRemessaVigente);
        Assert.NotNull(p.NossoNumero);
    }

    [Fact]
    public async Task Rejeicao_sem_remessa_vigente_e_IGNORADO()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        var p = await db.ParcelaRecebers.SingleAsync();
        p.IdRemessaVigente = null;
        await db.SaveChangesAsync();
        var r = await Proc(svc, Detalhe("0123451", "03", erros: "03", dataOcorrencia: Ontem));
        var i = Assert.Single(r.Itens);
        Assert.Equal("IGNORADO", i.Resultado);
        Assert.Contains("sem remessa vigente", i.Erro);
        Assert.Equal("0123451", (await db.ParcelaRecebers.AsNoTracking().SingleAsync()).NossoNumero);
    }

    [Fact]
    public async Task Baixa_parcial_fica_PROCESSADO_com_nota_informativa()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        var r = await Proc(svc, D("0123451", 40m));
        var i = Assert.Single(r.Itens);
        Assert.Equal("PROCESSADO", i.Resultado);
        Assert.Contains("Baixa parcial: principal 40,00 de saldo 100,00", i.Erro);
        Assert.Equal(1, r.TotalBaixados);
        Assert.Equal(0, r.TotalDivergencias);
    }

    [Fact]
    public async Task Nosso_numero_em_branco_no_38_44_e_ERRO_sem_tentar_casar()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        var r = await Proc(svc, D("       ", 100m));
        Assert.Equal("ERRO", Assert.Single(r.Itens).Resultado);
        Assert.Equal(0, await db.BaixaRecebers.CountAsync());
    }

    // ---- retry da estrategia de execucao (I3) ----
    private sealed class TransienteTeste : Exception { }

    private sealed class RetryRepo : IRetornosRepository
    {
        private readonly RetornosRepository _i;
        public int Execucoes { get; private set; }
        public RetryRepo(RetornosRepository i) => _i = i;
        // Simula o ExecutionStrategy: se o delegate falha de forma transitoria, reexecuta-o (no mesmo contexto, com estado rastreado remanescente).
        public async Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct)
        {
            for (var t = 0; ; t++)
            {
                Execucoes++;
                try { await _i.ExecuteInTransactionAsync(action, ct); return; }
                catch (TransienteTeste) when (t < 2) { }
            }
        }
        public Task<GrupoTecnofix_Api.Dtos.PagedResult<RetornoListDto>> GetListPagedAsync(int page, int pageSize, int? idConta, DateOnly? de, DateOnly? ate, CancellationToken ct) => _i.GetListPagedAsync(page, pageSize, idConta, de, ate, ct);
        public Task<RetornoDetalheDto?> GetDetalheAsync(int id, CancellationToken ct) => _i.GetDetalheAsync(id, ct);
        public Task<ContaBancarium?> GetContaAsync(int idConta, CancellationToken ct) => _i.GetContaAsync(idConta, ct);
        public Task<bool> HashExisteAsync(int idConta, string hash, CancellationToken ct) => _i.HashExisteAsync(idConta, hash, ct);
        public Task<List<int>> GetTituloIdsPorNossoNumeroAsync(int idConta, IReadOnlyCollection<string> nossos, CancellationToken ct) => _i.GetTituloIdsPorNossoNumeroAsync(idConta, nossos, ct);
        public Task LockTitulosAsync(IEnumerable<int> idsTitulo, CancellationToken ct) => _i.LockTitulosAsync(idsTitulo, ct);
        public Task<List<ParcelaReceber>> GetParcelasPorNossoNumeroAsync(int idConta, IReadOnlyCollection<string> nossos, CancellationToken ct) => _i.GetParcelasPorNossoNumeroAsync(idConta, nossos, ct);
        public Task AddRetornoAsync(Retorno retorno, CancellationToken ct) => _i.AddRetornoAsync(retorno, ct);
        public void ResetTracking() => _i.ResetTracking();
        public Task SaveAsync(CancellationToken ct) => _i.SaveAsync(ct);
    }

    [Fact]
    public async Task Retry_da_estrategia_apos_falha_no_meio_gera_um_Retorno_sem_itens_duplicados_e_baixas_uma_vez()
    {
        var (_, db) = Criar();
        Titulo(db, 12345, 2);
        db.TransienteNoPrimeiroSave = true;   // 1a tentativa: muta tudo e falha no SaveChanges
        var mapper = new MapperConfiguration(c => { c.AddProfile<TitulosReceberProfile>(); c.AddProfile<ContasBancariasProfile>(); },
            Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();
        var user = new FakeUser();
        var titulos = new TitulosReceberService(new TitulosReceberRepository(db),
            new ContasBancariasService(new ContasBancariasRepository(db), user, mapper), user, mapper);
        var repo = new RetryRepo(new RetornosRepository(db));
        var svc = new RetornosService(repo, titulos, new ProvedorCobrancaFactory(new IProvedorCobranca[] { new Cnab400Itau() }), user);

        var r = await Proc(svc, D("0123451", 100m), D("0123452", 40m));

        Assert.Equal(2, repo.Execucoes);
        Assert.Equal(1, await db.Retornos.AsNoTracking().CountAsync());
        Assert.Equal(2, await db.RetornoItems.AsNoTracking().CountAsync());
        Assert.Equal(2, r.Itens.Count);
        var baixas = await db.BaixaRecebers.AsNoTracking().ToListAsync();
        Assert.Equal(2, baixas.Count);
        var ps = await db.ParcelaRecebers.AsNoTracking().OrderBy(p => p.Numero).ToListAsync();
        Assert.Equal(0m, ps[0].Saldo);
        Assert.Equal(60m, ps[1].Saldo);
    }

    [Fact]
    public async Task Listagem_e_detalhe()
    {
        var (svc, db) = Criar();
        Titulo(db, 12345, 1);
        var r = await Proc(svc, D("0123451", 100m), D("0999991", 1m));
        var lista = await svc.GetPagedAsync(1, 500, 1, null, null, default);
        Assert.Equal(200, lista.PageSize);
        Assert.Single(lista.Items);
        var det = await svc.GetByIdAsync(r.IdRetorno, default);
        Assert.Equal(2, det.Itens.Count);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => svc.GetByIdAsync(999, default));
    }
}
