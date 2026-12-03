using System.Security.Cryptography;
using GrupoTecnofix_Api.BLL.Cobranca;
using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.Data;
using GrupoTecnofix_Api.Data.Repositories;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GrupoTecnofix_Api.Tests.Cobranca;

public class RemessasServiceTests
{
    private sealed class FakeUser : ICurrentUserService
    {
        public int GetUsuarioLogadoId() => 7;
    }

    private sealed class TestDb : AppDbContext
    {
        public bool TransienteNoPrimeiroSave { get; set; }
        public TestDb(DbContextOptions<AppDbContext> o) : base(o) { }
        public override Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            if (TransienteNoPrimeiroSave) { TransienteNoPrimeiroSave = false; throw new TransienteTeste(); }
            foreach (var e in ChangeTracker.Entries<ParcelaReceber>().Where(e => e.State == EntityState.Added && e.Entity.RowVersion == null!))
                e.Entity.RowVersion = new byte[8];
            return base.SaveChangesAsync(ct);
        }
    }

    private static (RemessasService svc, TestDb db) Criar(string estrategia = "NF_PARCELA")
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new TestDb(opts);
        db.Empresas.Add(new Empresa { IdEmpresa = 1, Bairro = "b", Cep = "0", Cnpj = "12345678000195", Endereco = "e", NomeFantasia = "f", RazaoSocial = "Tecnofix Ltda", Regime = "1" });
        db.Municipios.Add(new Municipio { IdMunicipio = 1, Nome = "Manaus", Uf = "AM" });
        db.Clientes.Add(new Cliente
        {
            IdCliente = 1, Nome = "Cliente Um", Fantasia = "f", Contato = "c", Email = "e", Cep = "69000000", Endereco = "Rua A",
            Bairro = "Centro", Numero = 10, Cnpj = "98765432000110", IdMunicipio = 1
        });
        db.ContaBancaria.Add(new ContaBancarium
        {
            IdContaBancaria = 1, IdEmpresa = 1, Descricao = "Itau", CodigoBanco = "341", Agencia = "0123", Conta = "45678", ContaDigito = "9",
            Carteira = "109", Provedor = "CNAB400_ITAU", EstrategiaNossoNumero = estrategia, ProximaSequenciaRemessa = 5, Padrao = true, Ativo = true,
            DataCadastro = DateTime.Now
        });
        db.SaveChanges();
        var factory = new ProvedorCobrancaFactory(new IProvedorCobranca[] { new Cnab400Itau() });
        return (new RemessasService(new RemessasRepository(db), factory, new FakeUser()), db);
    }

    // Cria titulo com NF (numero informado) e 'n' parcelas; devolve ids das parcelas.
    private static int[] Titulo(TestDb db, long nf, int n, bool comNf = true, int idCliente = 1)
    {
        long? idNf = null;
        if (comNf)
        {
            idNf = nf + 1000;
            db.NotaFiscals.Add(new NotaFiscal
            {
                IdNotaFiscal = idNf.Value, NumeroNota = nf, Serie = 1, Modelo = "55", TipoMovimento = "SAIDA", TipoOperacao = "VENDA",
                DataEmissao = new DateOnly(2026, 11, 20), Status = "AUTORIZADA", ValorNota = 100m * n, UsuarioEmissao = "7", DataCadastro = DateTime.Now
            });
        }
        var t = new TituloReceber
        {
            IdCliente = idCliente, IdEmpresa = 1, IdNotaFiscal = idNf, NumeroDocumento = nf.ToString(), DataEmissao = new DateOnly(2026, 11, 20),
            ValorTotal = 100m * n, Status = "ABERTO", DataCadastro = DateTime.Now
        };
        for (var i = 1; i <= n; i++)
            t.ParcelaRecebers.Add(new ParcelaReceber
            {
                Numero = (byte)i, Desdobramento = ((char)(64 + i)).ToString(), VencimentoOriginal = new DateOnly(2027, 1, 4).AddDays(30 * i),
                ValorOriginal = 100m, Saldo = 100m, Status = "ABERTA", RowVersion = new byte[8], ChaveIdempotencia = $"T{i}:{Guid.NewGuid():N}", DataCadastro = DateTime.Now
            });
        db.TituloRecebers.Add(t);
        db.SaveChanges();
        return t.ParcelaRecebers.OrderBy(p => p.Numero).Select(p => p.IdParcelaReceber).ToArray();
    }

    [Fact]
    public async Task Gera_remessa_persiste_arquivo_hash_itens_e_marca_parcelas()
    {
        var (svc, db) = Criar();
        var ids = Titulo(db, 12345, 6);
        var r = await svc.GerarAsync(1, ids, default);

        var rem = await db.Remessas.AsNoTracking().SingleAsync();
        Assert.Equal(5, rem.Sequencial);
        Assert.Equal("GERADA", rem.Status);
        Assert.Equal(6, rem.QuantidadeItens);
        Assert.Equal(600m, rem.ValorTotal);
        Assert.Equal(7, rem.IdUsuario);
        Assert.Equal(1, rem.IdEmpresa);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(rem.Conteudo!)).ToLowerInvariant(), rem.HashArquivo);
        Assert.Equal(r.HashArquivo, rem.HashArquivo);
        Assert.Equal(6, await db.RemessaItems.CountAsync());
        var ps = await db.ParcelaRecebers.AsNoTracking().OrderBy(p => p.Numero).ToListAsync();
        Assert.All(ps, p => { Assert.Equal(rem.IdRemessa, p.IdRemessaVigente); Assert.Equal(1, p.IdContaBancaria); });
        Assert.Equal(6, ps.Select(p => p.NossoNumero).Distinct().Count());
        Assert.Equal("0123451", ps[0].NossoNumero);
        Assert.Equal("0123456", ps[5].NossoNumero);
        Assert.Equal(6, (await db.ContaBancaria.AsNoTracking().SingleAsync()).ProximaSequenciaRemessa);
    }

    [Fact]
    public async Task Sequencial_incrementa_e_segunda_remessa_usa_proximo_numero()
    {
        var (svc, db) = Criar();
        var a = Titulo(db, 100, 1);
        var b = Titulo(db, 200, 1);
        await svc.GerarAsync(1, a, default);
        Assert.Equal(6, (await db.ContaBancaria.AsNoTracking().SingleAsync()).ProximaSequenciaRemessa);
        await svc.GerarAsync(1, b, default);
        Assert.Equal(7, (await db.ContaBancaria.AsNoTracking().SingleAsync()).ProximaSequenciaRemessa);
        Assert.Equal(new[] { 5, 6 }, await db.Remessas.AsNoTracking().OrderBy(r => r.Sequencial).Select(r => r.Sequencial).ToArrayAsync());
    }

    [Fact]
    public async Task Parcela_ja_remetida_da_Conflict()
    {
        var (svc, db) = Criar();
        var ids = Titulo(db, 100, 2);
        await svc.GerarAsync(1, ids, default);
        await Assert.ThrowsAsync<ConflictException>(() => svc.GerarAsync(1, new[] { ids[0] }, default));
        Assert.Equal(1, await db.Remessas.CountAsync());
    }

    [Fact]
    public async Task Id_inelegivel_nao_aplica_nada()
    {
        var (svc, db) = Criar();
        var ok = Titulo(db, 100, 1);
        var paga = Titulo(db, 200, 1);
        var p = await db.ParcelaRecebers.SingleAsync(x => x.IdParcelaReceber == paga[0]);
        p.Status = "PAGA";
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        await Assert.ThrowsAsync<ConflictException>(() => svc.GerarAsync(1, new[] { ok[0], paga[0] }, default));

        Assert.Equal(0, await db.Remessas.CountAsync());
        Assert.Equal(0, await db.RemessaItems.CountAsync());
        Assert.Equal(5, (await db.ContaBancaria.AsNoTracking().SingleAsync()).ProximaSequenciaRemessa);
        Assert.All(await db.ParcelaRecebers.AsNoTracking().ToListAsync(), x => { Assert.Null(x.NossoNumero); Assert.Null(x.IdRemessaVigente); });
    }

    [Fact]
    public async Task Id_inexistente_ou_titulo_sem_NF_da_BadRequest_e_nao_aplica_nada()
    {
        var (svc, db) = Criar();
        var ok = Titulo(db, 100, 1);
        var manual = Titulo(db, 300, 1, comNf: false);
        await Assert.ThrowsAsync<BadRequestException>(() => svc.GerarAsync(1, new[] { ok[0], manual[0] }, default));
        await Assert.ThrowsAsync<BadRequestException>(() => svc.GerarAsync(1, new[] { ok[0], 9999 }, default));
        await Assert.ThrowsAsync<BadRequestException>(() => svc.GerarAsync(1, Array.Empty<int>(), default));
        await Assert.ThrowsAsync<BadRequestException>(() => svc.GerarAsync(1, Enumerable.Range(1, 501).ToArray(), default));
        Assert.Equal(0, await db.Remessas.CountAsync());
        Assert.Equal(5, (await db.ContaBancaria.AsNoTracking().SingleAsync()).ProximaSequenciaRemessa);
    }

    [Fact]
    public async Task NF_com_7_digitos_da_Conflict_e_nao_aplica_nada()
    {
        var (svc, db) = Criar();
        var ids = Titulo(db, 1234567, 1);
        await Assert.ThrowsAsync<ConflictException>(() => svc.GerarAsync(1, ids, default));
        Assert.Equal(0, await db.Remessas.CountAsync());
        Assert.Equal(5, (await db.ContaBancaria.AsNoTracking().SingleAsync()).ProximaSequenciaRemessa);
        Assert.Null((await db.ParcelaRecebers.AsNoTracking().SingleAsync()).NossoNumero);
    }

    [Fact]
    public async Task Estrategia_SEQUENCIAL_aceita_titulo_manual_e_usa_id_da_parcela()
    {
        var (svc, db) = Criar("SEQUENCIAL");
        var ids = Titulo(db, 300, 1, comNf: false);
        await svc.GerarAsync(1, ids, default);
        var p = await db.ParcelaRecebers.AsNoTracking().SingleAsync();
        Assert.Equal(ids[0].ToString("D7"), p.NossoNumero);
    }

    [Fact]
    public async Task Cancelar_libera_parcelas_nao_reutiliza_sequencial_e_permite_nova_remessa()
    {
        var (svc, db) = Criar();
        var ids = Titulo(db, 100, 2);
        var r = await svc.GerarAsync(1, ids, default);
        await svc.CancelarAsync(r.IdRemessa, "erro de digitacao", default);

        var rem = await db.Remessas.AsNoTracking().SingleAsync();
        Assert.Equal("CANCELADA", rem.Status);
        Assert.All(await db.ParcelaRecebers.AsNoTracking().ToListAsync(), p => { Assert.Null(p.IdRemessaVigente); Assert.Null(p.NossoNumero); });
        Assert.Equal(6, (await db.ContaBancaria.AsNoTracking().SingleAsync()).ProximaSequenciaRemessa);

        var r2 = await svc.GerarAsync(1, ids, default);
        Assert.Equal(6, r2.Sequencial);
    }

    [Fact]
    public async Task Cancelar_ENVIADA_ou_CANCELADA_da_Conflict()
    {
        var (svc, db) = Criar();
        var ids = Titulo(db, 100, 1);
        var r = await svc.GerarAsync(1, ids, default);
        var rem = await db.Remessas.SingleAsync();
        rem.Status = "ENVIADA";
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<ConflictException>(() => svc.CancelarAsync(r.IdRemessa, "x", default));
        rem.Status = "CANCELADA";
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<ConflictException>(() => svc.CancelarAsync(r.IdRemessa, "x", default));
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CancelarAsync(r.IdRemessa, " ", default));
    }

    [Fact]
    public async Task Cancelar_com_parcela_PAGA_da_Conflict_e_nao_altera_nada()
    {
        var (svc, db) = Criar();
        var ids = Titulo(db, 100, 2);
        var r = await svc.GerarAsync(1, ids, default);
        var paga = await db.ParcelaRecebers.SingleAsync(p => p.IdParcelaReceber == ids[0]);
        paga.Status = "PAGA";
        await db.SaveChangesAsync();
        var nossoPaga = paga.NossoNumero;
        db.ChangeTracker.Clear();

        var ex = await Assert.ThrowsAsync<ConflictException>(() => svc.CancelarAsync(r.IdRemessa, "engano", default));
        Assert.Contains("paga", ex.Message);

        Assert.Equal("GERADA", (await db.Remessas.AsNoTracking().SingleAsync()).Status);
        var ps = await db.ParcelaRecebers.AsNoTracking().OrderBy(p => p.Numero).ToListAsync();
        Assert.All(ps, p => { Assert.Equal(r.IdRemessa, p.IdRemessaVigente); Assert.NotNull(p.NossoNumero); });
        Assert.Equal(nossoPaga, ps[0].NossoNumero);
    }

    [Theory]
    [InlineData("PARCIAL")]
    [InlineData("CANCELADA")]
    public async Task Cancelar_com_parcela_nao_aberta_da_Conflict(string status)
    {
        var (svc, db) = Criar();
        var ids = Titulo(db, 100, 1);
        var r = await svc.GerarAsync(1, ids, default);
        var p = await db.ParcelaRecebers.SingleAsync();
        p.Status = status;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        await Assert.ThrowsAsync<ConflictException>(() => svc.CancelarAsync(r.IdRemessa, "x", default));
        Assert.NotNull((await db.ParcelaRecebers.AsNoTracking().SingleAsync()).NossoNumero);
    }

    [Fact]
    public async Task Cancelar_com_item_de_retorno_vinculado_da_Conflict_e_nao_altera_nada()
    {
        var (svc, db) = Criar();
        var ids = Titulo(db, 100, 1);
        var r = await svc.GerarAsync(1, ids, default);
        var nosso = (await db.ParcelaRecebers.AsNoTracking().SingleAsync()).NossoNumero;
        db.Retornos.Add(new Retorno
        {
            IdContaBancaria = 1, HashArquivo = "h", ProcessadoEm = DateTime.Now, TotalItens = 1, DataCadastro = DateTime.Now,
            RetornoItems = { new RetornoItem { IdParcelaReceber = ids[0], NossoNumero = nosso, Ocorrencia = "02", Resultado = "CONFIRMADO", DataCadastro = DateTime.Now } }
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        await Assert.ThrowsAsync<ConflictException>(() => svc.CancelarAsync(r.IdRemessa, "x", default));

        Assert.Equal("GERADA", (await db.Remessas.AsNoTracking().SingleAsync()).Status);
        var p = await db.ParcelaRecebers.AsNoTracking().SingleAsync();
        Assert.Equal(r.IdRemessa, p.IdRemessaVigente);
        Assert.Equal(nosso, p.NossoNumero);
    }

    // Simula a corrida baixa x remessa: a parcela vira PAGA entre a validacao (leitura sem tracking) e a leitura tracked.
    private sealed class CorridaRepo : RemessasRepository
    {
        private readonly AppDbContext _ctx;
        public CorridaRepo(AppDbContext db) : base(db) => _ctx = db;
        public override async Task<List<ParcelaReceber>> GetParcelasTrackedAsync(IReadOnlyCollection<int> ids, CancellationToken ct)
        {
            var p = await _ctx.ParcelaRecebers.FirstAsync(x => ids.Contains(x.IdParcelaReceber), ct);
            p.Status = "PAGA";
            await _ctx.SaveChangesAsync(ct);
            _ctx.ChangeTracker.Clear();
            return await base.GetParcelasTrackedAsync(ids, ct);
        }
    }

    [Fact]
    public async Task Gerar_revalida_elegibilidade_nas_linhas_alteradas_e_da_Conflict_sem_gerar_remessa()
    {
        var (_, db) = Criar();
        var ids = Titulo(db, 100, 2);
        var svc = new RemessasService(new CorridaRepo(db), new ProvedorCobrancaFactory(new IProvedorCobranca[] { new Cnab400Itau() }), new FakeUser());

        await Assert.ThrowsAsync<ConflictException>(() => svc.GerarAsync(1, ids, default));

        Assert.Equal(0, await db.Remessas.CountAsync());
        Assert.Equal(0, await db.RemessaItems.CountAsync());
        Assert.Equal(5, (await db.ContaBancaria.AsNoTracking().SingleAsync()).ProximaSequenciaRemessa);
        Assert.All(await db.ParcelaRecebers.AsNoTracking().ToListAsync(), p => { Assert.Null(p.NossoNumero); Assert.Null(p.IdRemessaVigente); });
    }

    [Fact]
    public async Task Arquivo_retorna_conteudo_e_hash_confere()
    {
        var (svc, db) = Criar();
        var ids = Titulo(db, 100, 1);
        var r = await svc.GerarAsync(1, ids, default);
        var arq = await svc.GetArquivoAsync(r.IdRemessa, default);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(arq.Conteudo)).ToLowerInvariant(), r.HashArquivo);
        Assert.Equal(3 * 402, arq.Conteudo.Length);
    }

    [Fact]
    public async Task Elegiveis_lista_apenas_abertas_sem_remessa_da_conta()
    {
        var (svc, db) = Criar();
        var a = Titulo(db, 100, 2);
        await svc.GerarAsync(1, new[] { a[0] }, default);
        var res = await svc.GetElegiveisPagedAsync(1, 1, 50, default);
        Assert.Equal(new[] { a[1] }, res.Items.Select(i => i.IdParcelaReceber));
    }

    [Fact]
    public async Task Parcela_de_NF_cancelada_ou_titulo_cancelado_nao_e_elegivel_nem_gera_remessa()
    {
        var (svc, db) = Criar();
        var ok = Titulo(db, 100, 1);
        var nfCancelada = Titulo(db, 200, 1);
        var tituloCancelado = Titulo(db, 300, 1);
        (await db.NotaFiscals.SingleAsync(n => n.NumeroNota == 200)).Status = "CANCELADA";
        var nf300 = await db.NotaFiscals.SingleAsync(n => n.NumeroNota == 300);
        (await db.TituloRecebers.SingleAsync(t => t.IdNotaFiscal == nf300.IdNotaFiscal)).Status = "CANCELADO";
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var res = await svc.GetElegiveisPagedAsync(1, 1, 50, default);
        Assert.Equal(new[] { ok[0] }, res.Items.Select(i => i.IdParcelaReceber));

        await Assert.ThrowsAsync<ConflictException>(() => svc.GerarAsync(1, new[] { ok[0], nfCancelada[0] }, default));
        await Assert.ThrowsAsync<ConflictException>(() => svc.GerarAsync(1, new[] { tituloCancelado[0] }, default));
        Assert.Equal(0, await db.Remessas.CountAsync());
    }

    [Fact]
    public async Task Vencimento_e_o_original_e_nosso_numero_vem_da_letra_do_desdobramento()
    {
        // Legado: vencimento_inicial (nao o acordado) e Ord(desdobramento[1])-64.
        var (svc, db) = Criar();
        var ids = Titulo(db, 12345, 1);
        var p = await db.ParcelaRecebers.SingleAsync();
        p.VencimentoAcordado = new DateOnly(2030, 5, 5);
        p.Desdobramento = "C";
        var orig = p.VencimentoOriginal;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var r = await svc.GerarAsync(1, ids, default);
        var arq = await svc.GetArquivoAsync(r.IdRemessa, default);
        var det = System.Text.Encoding.ASCII.GetString(arq.Conteudo).Split("\r\n")[1];
        Assert.Equal(orig.ToString("ddMMyy"), det[120..126]);
        Assert.Equal("0123453", det[37..44]);
    }

    // ---- retry da estrategia de execucao (Task 9b) ----
    private sealed class TransienteTeste : Exception { }

    // Simula o ExecutionStrategy: se o delegate falha de forma transitoria, reexecuta-o no mesmo contexto (com o estado rastreado remanescente).
    private sealed class RetryRepo : RemessasRepository
    {
        public int Execucoes { get; private set; }
        public RetryRepo(AppDbContext db) : base(db) { }
        public override async Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct)
        {
            for (var t = 0; ; t++)
            {
                Execucoes++;
                try { await base.ExecuteInTransactionAsync(action, ct); return; }
                catch (TransienteTeste) when (t < 2) { }
            }
        }
    }

    [Fact]
    public async Task Retry_da_estrategia_gera_uma_remessa_com_itens_unicos_e_sequencial_incrementado_uma_vez()
    {
        var (_, db) = Criar();
        var ids = Titulo(db, 12345, 3);
        var repo = new RetryRepo(db);
        var svc = new RemessasService(repo, new ProvedorCobrancaFactory(new IProvedorCobranca[] { new Cnab400Itau() }), new FakeUser());
        db.TransienteNoPrimeiroSave = true;   // 1a tentativa: muta tudo (remessa, itens, parcelas, sequencial) e falha no SaveChanges

        var r = await svc.GerarAsync(1, ids, default);

        Assert.Equal(2, repo.Execucoes);
        var rem = await db.Remessas.AsNoTracking().SingleAsync();
        Assert.Equal(5, rem.Sequencial);
        Assert.Equal(r.IdRemessa, rem.IdRemessa);
        Assert.Equal(3, rem.QuantidadeItens);
        Assert.Equal(3, await db.RemessaItems.AsNoTracking().CountAsync());
        var ps = await db.ParcelaRecebers.AsNoTracking().ToListAsync();
        Assert.All(ps, p => Assert.Equal(rem.IdRemessa, p.IdRemessaVigente));
        Assert.Equal(6, (await db.ContaBancaria.AsNoTracking().SingleAsync()).ProximaSequenciaRemessa);
    }

    [Fact]
    public async Task Retry_da_estrategia_no_cancelamento_cancela_uma_vez_e_libera_as_parcelas()
    {
        var (_, db) = Criar();
        var ids = Titulo(db, 12345, 2);
        var repo = new RetryRepo(db);
        var svc = new RemessasService(repo, new ProvedorCobrancaFactory(new IProvedorCobranca[] { new Cnab400Itau() }), new FakeUser());
        var r = await svc.GerarAsync(1, ids, default);
        var antes = repo.Execucoes;
        db.TransienteNoPrimeiroSave = true;   // 1a tentativa: muta remessa + parcelas e falha no SaveChanges

        await svc.CancelarAsync(r.IdRemessa, "erro de digitacao", default);

        Assert.Equal(antes + 2, repo.Execucoes);
        Assert.Equal("CANCELADA", (await db.Remessas.AsNoTracking().SingleAsync()).Status);
        Assert.All(await db.ParcelaRecebers.AsNoTracking().ToListAsync(), p => { Assert.Null(p.IdRemessaVigente); Assert.Null(p.NossoNumero); });
    }
}
