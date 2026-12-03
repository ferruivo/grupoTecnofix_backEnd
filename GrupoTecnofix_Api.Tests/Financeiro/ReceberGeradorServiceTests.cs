using GrupoTecnofix_Api.BLL.Financeiro;
using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.Data;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Data.Repositories;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace GrupoTecnofix_Api.Tests.Financeiro;

public class ReceberGeradorServiceTests
{
    private sealed class FakeUser : ICurrentUserService
    {
        public int GetUsuarioLogadoId() => 7;
    }

    // InMemory nao gera rowversion (SQL Server gera); simula para a coluna NOT NULL.
    private sealed class TestDb : AppDbContext
    {
        public TestDb(DbContextOptions<AppDbContext> o) : base(o) { }
        public override Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            foreach (var e in ChangeTracker.Entries<ParcelaReceber>().Where(e => e.State == EntityState.Added && e.Entity.RowVersion == null!))
                e.Entity.RowVersion = new byte[8];
            return base.SaveChangesAsync(ct);
        }
    }

    // Seam de corrida: simula a violacao de indice unico do SQL Server na N-esima gravacao.
    private sealed class RacyRepo : ReceberGeradorRepository
    {
        public int FalhasRestantes { get; set; }
        public HashSet<int> FalharNasGravacoes { get; } = new(); // numeros (1-based) das chamadas de SaveAsync que lancam erro generico
        public bool FalharSempre { get; set; }
        private int _chamadas;
        public RacyRepo(AppDbContext db) : base(db) { }
        public override Task SaveAsync(CancellationToken ct)
        {
            _chamadas++;
            if (FalharSempre || FalharNasGravacoes.Contains(_chamadas))
                throw new InvalidOperationException("falha simulada de gravacao");
            if (FalhasRestantes > 0)
            {
                FalhasRestantes--;
                throw new RegistroDuplicadoException();
            }
            return base.SaveAsync(ct);
        }
    }

    private static readonly DateOnly Emissao = new(2026, 12, 2);

    private static (ReceberGeradorService svc, TestDb db, RacyRepo repo) Criar(bool contaPadrao = true)
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new TestDb(opts);
        db.Empresas.Add(new Empresa { IdEmpresa = 1, Bairro = "b", Cep = "0", Cnpj = "0", Endereco = "e", NomeFantasia = "f", RazaoSocial = "r", Regime = "1" });
        db.Clientes.Add(new Cliente { IdCliente = 1, Nome = "Cliente Um", Fantasia = "f", Contato = "c", Email = "e", Cep = "0", Endereco = "e", Bairro = "b" });
        db.Cfops.Add(new Cfop { IdCfop = 10, Cfop1 = "5102", Descricao = "Venda", TipoOperacao = "S", Venda = "S", DataCadastro = DateTime.Now });
        db.Cfops.Add(new Cfop { IdCfop = 11, Cfop1 = "5949", Descricao = "Outras", TipoOperacao = "S", Venda = "N", DataCadastro = DateTime.Now });
        db.Condicoespagamentos.Add(new Condicoespagamento { IdCondicoespagamento = 1, Descricao = "30/60/90", Venc01 = "30", Venc02 = "60", Venc03 = "90", Forames = "N" });
        db.Condicoespagamentos.Add(new Condicoespagamento { IdCondicoespagamento = 2, Descricao = "vazia", Venc01 = "" });
        db.Condicoespagamentos.Add(new Condicoespagamento { IdCondicoespagamento = 3, Descricao = "6x", Venc01 = "30", Venc02 = "60", Venc03 = "90", Venc04 = "120", Venc05 = "150", Venc06 = "180", Forames = "N" });
        if (contaPadrao)
            db.ContaBancaria.Add(new ContaBancarium
            {
                IdContaBancaria = 1, IdEmpresa = 1, Descricao = "Itau", CodigoBanco = "341", Agencia = "1", Conta = "1",
                Provedor = "CNAB400_ITAU", EstrategiaNossoNumero = "NF_PARCELA", Padrao = true, Ativo = true, DataCadastro = DateTime.Now
            });
        db.SaveChanges();

        var user = new FakeUser();
        var mapper = new AutoMapper.MapperConfiguration(c => c.AddProfile<GrupoTecnofix_Api.Mappings.ContasBancariasProfile>(), NullLoggerFactory.Instance).CreateMapper();
        var contas = new ContasBancariasService(new ContasBancariasRepository(db), user, mapper);
        var repo = new RacyRepo(db);
        return (new ReceberGeradorService(repo, contas, user, new ParcelasDaNotaService(repo), NullLogger<ReceberGeradorService>.Instance), db, repo);
    }

    private static void Nota(TestDb db, long id = 100, string status = "AUTORIZADA", int cfop = 10, int? cond = 1,
        decimal total = 100m, string? tipoDest = "C", int? dest = 1, string usuario = "7")
    {
        db.NotaFiscals.Add(new NotaFiscal
        {
            IdNotaFiscal = id, NumeroNota = 4321, Serie = 1, Modelo = "55", TipoMovimento = "SAIDA", TipoOperacao = "VENDA",
            DataEmissao = Emissao, IdDestinatario = dest, TipoDestinatario = tipoDest, IdPagamento = cond, IdNaturezaOperacao = cfop,
            Status = status, ValorNota = total, UsuarioEmissao = usuario, DataCadastro = DateTime.Now
        });
        db.SaveChanges();
    }

    private static Task<List<ParcelaReceber>> Parcelas(TestDb db)
        => db.ParcelaRecebers.AsNoTracking().OrderBy(p => p.Numero).ToListAsync();

    [Fact]
    public async Task Gera_tres_parcelas_A_B_C_com_valores_e_vencimentos_esperados()
    {
        var (svc, db, _) = Criar();
        Nota(db);

        var r = await svc.GerarDaNotaAsync(100);

        Assert.True(r.Gerou);
        Assert.False(r.JaExistia);
        Assert.NotNull(r.IdTituloReceber);
        var t = await db.TituloRecebers.AsNoTracking().SingleAsync();
        Assert.Equal(1, t.IdCliente);
        Assert.Equal(1, t.IdEmpresa);
        Assert.Equal(100L, t.IdNotaFiscal);
        Assert.Equal("4321", t.NumeroDocumento);
        Assert.Equal(Emissao, t.DataEmissao);
        Assert.Equal(100m, t.ValorTotal);
        Assert.Equal("ABERTO", t.Status);
        Assert.Equal(7, t.IdUsuarioCadastro);
        var ps = await Parcelas(db);
        Assert.Equal(new[] { "A", "B", "C" }, ps.Select(p => p.Desdobramento));
        Assert.Equal(new[] { 33.33m, 33.33m, 33.34m }, ps.Select(p => p.ValorOriginal));
        Assert.Equal(100m, ps.Sum(p => p.ValorOriginal));
        Assert.Equal(new[] { new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31), new DateOnly(2027, 3, 2) }, ps.Select(p => p.VencimentoOriginal));
        Assert.All(ps, p =>
        {
            Assert.Equal("ABERTA", p.Status);
            Assert.Equal(p.ValorOriginal, p.Saldo);
            Assert.Equal(1, p.IdContaBancaria);
        });
        Assert.Equal(new[] { "100:1", "100:2", "100:3" }, ps.Select(p => p.ChaveIdempotencia));
    }

    [Fact]
    public async Task Seis_parcelas_A_ate_F()
    {
        var (svc, db, _) = Criar();
        Nota(db, cond: 3, total: 600m);
        await svc.GerarDaNotaAsync(100);
        var ps = await Parcelas(db);
        Assert.Equal(new[] { "A", "B", "C", "D", "E", "F" }, ps.Select(p => p.Desdobramento));
        Assert.All(ps, p => Assert.Equal(100m, p.ValorOriginal));
    }

    [Fact]
    public async Task Autorizar_duas_vezes_gera_uma_so_vez()
    {
        var (svc, db, _) = Criar();
        Nota(db);

        var r1 = await svc.GerarDaNotaAsync(100);
        var r2 = await svc.GerarDaNotaAsync(100);

        Assert.True(r1.Gerou);
        Assert.False(r2.Gerou);
        Assert.True(r2.JaExistia);
        Assert.Equal(r1.IdTituloReceber, r2.IdTituloReceber);
        Assert.Equal(1, await db.TituloRecebers.CountAsync());
        Assert.Equal(3, await db.ParcelaRecebers.CountAsync());
    }

    [Fact]
    public async Task Corrida_com_violacao_de_unico_vira_JaExistia_sem_erro()
    {
        var (svc, db, repo) = Criar();
        Nota(db);
        repo.FalhasRestantes = 1; // gravacao do titulo falha como se outra chamada ja tivesse gerado

        var r = await svc.GerarDaNotaAsync(100);

        Assert.False(r.Gerou);
        Assert.True(r.JaExistia);
        Assert.Null(r.PendenciaId);
        Assert.Equal(0, await db.PendenciaFinanceiras.CountAsync());
        Assert.Equal(0, await db.TituloRecebers.CountAsync()); // o titulo descartado nao ficou no contexto
    }

    [Fact]
    public async Task Cfop_nao_venda_e_ignorado_sem_pendencia()
    {
        var (svc, db, _) = Criar();
        Nota(db, cfop: 11);
        var r = await svc.GerarDaNotaAsync(100);
        Assert.True(r.Ignorada);
        Assert.False(r.Gerou);
        Assert.Equal(0, await db.TituloRecebers.CountAsync());
        Assert.Equal(0, await db.PendenciaFinanceiras.CountAsync());
    }

    [Fact]
    public async Task Nota_nao_autorizada_nao_gera()
    {
        var (svc, db, _) = Criar();
        Nota(db, status: "REJEITADA");
        var r = await svc.GerarDaNotaAsync(100);
        Assert.True(r.Ignorada);
        Assert.Equal(0, await db.TituloRecebers.CountAsync());
        Assert.Equal(0, await db.PendenciaFinanceiras.CountAsync());
    }

    [Fact]
    public async Task Nota_inexistente_lanca_KeyNotFound()
    {
        var (svc, _, _) = Criar();
        await Assert.ThrowsAsync<KeyNotFoundException>(() => svc.GerarDaNotaAsync(999));
    }

    [Theory]
    [InlineData("semvenc")]
    [InlineData("semcondicao")]
    [InlineData("condinexistente")]
    [InlineData("total0")]
    [InlineData("semconta")]
    [InlineData("dia9")]
    [InlineData("destfornecedor")]
    public async Task Falhas_de_negocio_gravam_pendencia_GERACAO_FALHOU_e_AoAutorizar_nao_lanca(string cenario)
    {
        var (svc, db, _) = Criar(contaPadrao: cenario != "semconta");
        switch (cenario)
        {
            case "semvenc": Nota(db, cond: 2); break;
            case "semcondicao": Nota(db, cond: null); break;
            case "condinexistente": Nota(db, cond: 99); break;
            case "total0": Nota(db, total: 0m); break;
            case "dia9":
                Nota(db);
                db.ClienteDiaPagamentos.Add(new ClienteDiaPagamento { IdCliente = 1, DiaSemana = 9, DataCadastro = DateTime.Now });
                db.SaveChanges();
                break;
            case "destfornecedor": Nota(db, tipoDest: "F"); break;
            default: Nota(db); break;
        }

        await svc.AoAutorizarAsync(100); // nao lanca

        Assert.Equal(0, await db.TituloRecebers.CountAsync());
        Assert.Equal(0, await db.ParcelaRecebers.CountAsync());
        var p = await db.PendenciaFinanceiras.AsNoTracking().SingleAsync();
        Assert.Equal("GERACAO_FALHOU", p.Tipo);
        Assert.Equal(100L, p.IdNotaFiscal);
        Assert.False(p.Resolvida);
        Assert.Equal(1, p.Tentativas);
        Assert.False(string.IsNullOrWhiteSpace(p.Motivo));
    }

    [Fact]
    public async Task GerarDaNota_em_falha_retorna_PendenciaId_sem_lancar()
    {
        var (svc, db, _) = Criar();
        Nota(db, cond: 2);
        var r = await svc.GerarDaNotaAsync(100);
        Assert.False(r.Gerou);
        Assert.NotNull(r.PendenciaId);
        Assert.Contains("Venc01", (await db.PendenciaFinanceiras.SingleAsync()).Motivo);
    }

    [Fact]
    public async Task Dia_de_pagamento_segunda_desloca_vencimentos()
    {
        var (svc, db, _) = Criar();
        Nota(db);
        db.ClienteDiaPagamentos.Add(new ClienteDiaPagamento { IdCliente = 1, DiaSemana = 2, DataCadastro = DateTime.Now });
        db.SaveChanges();

        await svc.GerarDaNotaAsync(100);

        var ps = await Parcelas(db);
        // 2027-01-01 (sex) -> 01-04; 2027-01-31 (dom) -> 02-01; 2027-03-02 (ter) -> 03-08
        Assert.Equal(new[] { new DateOnly(2027, 1, 4), new DateOnly(2027, 2, 1), new DateOnly(2027, 3, 8) }, ps.Select(p => p.VencimentoOriginal));
        Assert.All(ps, p => Assert.Equal(DayOfWeek.Monday, p.VencimentoOriginal.DayOfWeek));
    }

    [Fact]
    public async Task Geracao_bem_sucedida_resolve_pendencia_aberta()
    {
        var (svc, db, _) = Criar();
        Nota(db);
        db.PendenciaFinanceiras.Add(new PendenciaFinanceira { IdNotaFiscal = 100, Tipo = "GERACAO_FALHOU", Motivo = "x", Tentativas = 1, DataCadastro = DateTime.Now });
        db.SaveChanges();

        var r = await svc.GerarDaNotaAsync(100);

        Assert.True(r.Gerou);
        var p = await db.PendenciaFinanceiras.AsNoTracking().SingleAsync();
        Assert.True(p.Resolvida);
        Assert.NotNull(p.DataResolucao);
    }

    [Fact]
    public async Task Upsert_de_pendencia_incrementa_tentativas_sem_duplicar()
    {
        var (svc, db, _) = Criar();
        Nota(db, cond: 2);

        await svc.GerarDaNotaAsync(100);
        await svc.GerarDaNotaAsync(100);
        await svc.GerarDaNotaAsync(100);

        var p = await db.PendenciaFinanceiras.AsNoTracking().SingleAsync();
        Assert.Equal(3, p.Tentativas);
    }

    [Fact]
    public async Task Upsert_com_corrida_na_insercao_refaz_como_update()
    {
        var (svc, db, repo) = Criar();
        Nota(db, cond: 2);
        repo.FalhasRestantes = 1; // 1a gravacao da pendencia colide com a aberta inserida por outra chamada
        db.PendenciaFinanceiras.Add(new PendenciaFinanceira { IdNotaFiscal = 100, Tipo = "GERACAO_FALHOU", Motivo = "outra", Tentativas = 1, DataCadastro = DateTime.Now });
        db.SaveChanges();

        var r = await svc.GerarDaNotaAsync(100);

        Assert.NotNull(r.PendenciaId);
        var p = await db.PendenciaFinanceiras.AsNoTracking().SingleAsync();
        Assert.Equal(2, p.Tentativas);
    }

    // ---------------- cancelamento ----------------

    private static async Task<(ReceberGeradorService svc, TestDb db)> ComParcelas()
    {
        var (svc, db, _) = Criar();
        Nota(db);
        await svc.GerarDaNotaAsync(100);
        return (svc, db);
    }

    private static async Task Baixar(TestDb db, int numero, bool parcial = false)
    {
        var p = await db.ParcelaRecebers.SingleAsync(x => x.Numero == numero);
        if (parcial) { p.Saldo -= 10m; p.Status = "PARCIAL"; }
        else { p.Saldo = 0m; p.Status = "PAGA"; }
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task TemParcelaBaixada_false_sem_baixa_e_true_com_baixa_ou_parcial()
    {
        var (svc, db) = await ComParcelas();
        Assert.False(await svc.TemParcelaBaixadaAsync(100));
        await Baixar(db, 2, parcial: true);
        Assert.True(await svc.TemParcelaBaixadaAsync(100));
    }

    [Fact]
    public async Task TemParcelaBaixada_false_para_nota_sem_titulo()
    {
        var (svc, db, _) = Criar();
        Nota(db);
        Assert.False(await svc.TemParcelaBaixadaAsync(100));
    }

    [Fact]
    public async Task CancelarParcelasEmAberto_cancela_abertas_e_preserva_baixadas()
    {
        var (svc, db) = await ComParcelas();
        await Baixar(db, 1);

        await svc.CancelarParcelasEmAbertoAsync(100);

        var ps = await Parcelas(db);
        Assert.Equal(new[] { "PAGA", "CANCELADA", "CANCELADA" }, ps.Select(p => p.Status));
        Assert.Equal("ABERTO", (await db.TituloRecebers.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task CancelarParcelasEmAberto_sem_baixas_cancela_tudo_e_o_titulo()
    {
        var (svc, db) = await ComParcelas();
        await svc.CancelarParcelasEmAbertoAsync(100);
        Assert.All(await Parcelas(db), p => Assert.Equal("CANCELADA", p.Status));
        Assert.Equal("CANCELADO", (await db.TituloRecebers.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task AntesDeCancelar_lanca_Conflict_com_baixada_e_passa_sem_baixa()
    {
        var (svc, db) = await ComParcelas();
        await svc.AntesDeCancelarAsync(100); // sem baixa: ok
        await Baixar(db, 1);
        var ex = await Assert.ThrowsAsync<ConflictException>(() => svc.AntesDeCancelarAsync(100));
        Assert.Equal("Estorne as baixas das parcelas antes de cancelar a NF-e", ex.Message);
    }

    [Fact]
    public async Task AposCancelar_externo_com_baixada_cria_pendencia_CANCELADA_COM_BAIXA_e_nao_lanca()
    {
        var (svc, db) = await ComParcelas();
        await Baixar(db, 1);

        await svc.AposCancelarAsync(100, eventoExterno: true);

        var p = await db.PendenciaFinanceiras.AsNoTracking().SingleAsync();
        Assert.Equal("CANCELADA_COM_BAIXA", p.Tipo);
        Assert.False(p.Resolvida);
        Assert.Equal(new[] { "PAGA", "CANCELADA", "CANCELADA" }, (await Parcelas(db)).Select(x => x.Status));

        await svc.AposCancelarAsync(100, true); // repetir nao duplica
        Assert.Equal(2, (await db.PendenciaFinanceiras.AsNoTracking().SingleAsync()).Tentativas);
    }

    [Fact]
    public async Task AposCancelar_sem_baixa_cancela_abertas_sem_pendencia()
    {
        var (svc, db) = await ComParcelas();
        await svc.AposCancelarAsync(100, false);
        Assert.All(await Parcelas(db), p => Assert.Equal("CANCELADA", p.Status));
        Assert.Equal(0, await db.PendenciaFinanceiras.CountAsync());
    }

    [Fact]
    public async Task Pendencias_paginadas_filtram_por_tipo_e_resolvida_e_limitam_pageSize()
    {
        var (svc, db, _) = Criar();
        Nota(db, cond: 2);
        await svc.GerarDaNotaAsync(100);
        db.PendenciaFinanceiras.Add(new PendenciaFinanceira { IdNotaFiscal = 100, Tipo = "CANCELADA_COM_BAIXA", Motivo = "m", Tentativas = 1, Resolvida = true, DataCadastro = DateTime.Now });
        db.SaveChanges();

        var abertas = await svc.GetPendenciasPagedAsync(1, 5000, null, false, default);
        Assert.Equal(200, abertas.PageSize);
        Assert.Equal(1, abertas.TotalItems);
        Assert.Equal(4321L, abertas.Items[0].NumeroNota);
        var tipo = await svc.GetPendenciasPagedAsync(1, 10, "cancelada_com_baixa", null, default);
        Assert.Single(tipo.Items);
    }

    // ---------------- caminhos de falha ----------------

    [Fact]
    public async Task AposCancelar_com_falha_registra_CANCELAMENTO_FALHOU_e_nao_lanca()
    {
        var (svc, db, repo) = Criar();
        Nota(db);
        await svc.GerarDaNotaAsync(100);
        repo.FalharNasGravacoes.Add(2); // gravacao #1 = geracao; #2 = cancelar parcelas (falha); #3 = pendencia (ok)

        await svc.AposCancelarAsync(100, true);

        var p = await db.PendenciaFinanceiras.AsNoTracking().SingleAsync();
        Assert.Equal("CANCELAMENTO_FALHOU", p.Tipo);
        Assert.False(p.Resolvida);
    }

    [Fact]
    public async Task Falha_ao_gravar_a_propria_pendencia_nao_propaga_nem_envenena_o_contexto()
    {
        var (svc, db, repo) = Criar();
        Nota(db);
        await svc.GerarDaNotaAsync(100);
        repo.FalharSempre = true;

        await svc.AposCancelarAsync(100, true); // nao lanca

        Assert.Empty(db.ChangeTracker.Entries<PendenciaFinanceira>().Where(e => e.State == EntityState.Added));
        repo.FalharSempre = false;
        await db.SaveChangesAsync(); // contexto continua utilizavel
        Assert.Equal(0, await db.PendenciaFinanceiras.CountAsync());
    }

    [Fact]
    public async Task AoAutorizar_com_erro_inesperado_registra_pendencia_e_nao_lanca()
    {
        var (svc, db, repo) = Criar();
        Nota(db);
        repo.FalharNasGravacoes.Add(1); // gravacao do titulo falha com erro generico
        await svc.AoAutorizarAsync(100);
        var p = await db.PendenciaFinanceiras.AsNoTracking().SingleAsync();
        Assert.Equal("GERACAO_FALHOU", p.Tipo);
        Assert.Equal(0, await db.TituloRecebers.CountAsync());
    }

    [Fact]
    public async Task Falha_ao_resolver_pendencia_apos_commit_mantem_Gerou_true_sem_nova_pendencia()
    {
        var (svc, db, repo) = Criar();
        Nota(db);
        db.PendenciaFinanceiras.Add(new PendenciaFinanceira { IdNotaFiscal = 100, Tipo = "GERACAO_FALHOU", Motivo = "x", Tentativas = 1, DataCadastro = DateTime.Now });
        db.SaveChanges();
        repo.FalharNasGravacoes.Add(2); // #1 = titulo (ok); #2 = resolver pendencia (falha)

        var r = await svc.GerarDaNotaAsync(100);
        Assert.True(r.Gerou);

        await svc.AoAutorizarAsync(100); // titulo ja existe: JaExistia, sem lancar
        var p = await db.PendenciaFinanceiras.AsNoTracking().SingleAsync();
        Assert.Equal("GERACAO_FALHOU", p.Tipo);
        Assert.Equal(1, p.Tentativas); // nao foi gravado "Erro inesperado"
        Assert.Equal(1, await db.TituloRecebers.CountAsync());
    }

    // ---- retry da estrategia de execucao (9c) ----
    private sealed class TransienteTeste : Exception { }

    // Simula o ExecutionStrategy: reexecuta o delegate no mesmo contexto; a 1a gravacao falha DEPOIS de o titulo ser montado/rastreado.
    private sealed class RetryRepo : ReceberGeradorRepository
    {
        public int Execucoes { get; private set; }
        public bool FalharPrimeiroSave { get; set; }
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
        public override Task SaveAsync(CancellationToken ct)
        {
            if (FalharPrimeiroSave) { FalharPrimeiroSave = false; throw new TransienteTeste(); }
            return base.SaveAsync(ct);
        }
    }

    [Fact]
    public async Task Retry_da_estrategia_gera_um_titulo_com_tres_parcelas_uma_vez()
    {
        var (_, db, _) = Criar();
        Nota(db);
        var user = new FakeUser();
        var mapper = new AutoMapper.MapperConfiguration(c => c.AddProfile<GrupoTecnofix_Api.Mappings.ContasBancariasProfile>(), NullLoggerFactory.Instance).CreateMapper();
        var contas = new ContasBancariasService(new ContasBancariasRepository(db), user, mapper);
        var repo = new RetryRepo(db) { FalharPrimeiroSave = true };
        var svc = new ReceberGeradorService(repo, contas, user, new ParcelasDaNotaService(repo), NullLogger<ReceberGeradorService>.Instance);

        var r = await svc.GerarDaNotaAsync(100);

        Assert.True(r.Gerou);
        Assert.Equal(2, repo.Execucoes);
        Assert.Equal(1, await db.TituloRecebers.AsNoTracking().CountAsync());
        var ps = await Parcelas(db);
        Assert.Equal(3, ps.Count);
        Assert.Equal(new[] { "100:1", "100:2", "100:3" }, ps.Select(p => p.ChaveIdempotencia));
    }
}
