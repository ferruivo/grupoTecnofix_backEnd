using AutoMapper;
using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.Data;
using GrupoTecnofix_Api.Data.Repositories;
using GrupoTecnofix_Api.Dtos.TituloReceber;
using GrupoTecnofix_Api.Mappings;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GrupoTecnofix_Api.Tests.Financeiro;

public class TitulosReceberServiceTests
{
    private sealed class FakeUser : ICurrentUserService
    {
        public int GetUsuarioLogadoId() => 7;
    }

    // Seam de concorrencia: InMemory nao aplica RowVersion; este contexto simula o conflito do SQL Server.
    private sealed class ConcurrentDb : AppDbContext
    {
        public bool Throw { get; set; }
        public bool TransienteNoPrimeiroSave { get; set; }
        public ConcurrentDb(DbContextOptions<AppDbContext> o) : base(o) { }
        public override Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            if (Throw) throw new DbUpdateConcurrencyException("rowversion");
            if (TransienteNoPrimeiroSave) { TransienteNoPrimeiroSave = false; throw new TransienteTeste(); }
            // InMemory nao gera rowversion (SQL Server gera); simula para a coluna NOT NULL.
            foreach (var e in ChangeTracker.Entries<ParcelaReceber>().Where(e => e.State == EntityState.Added && e.Entity.RowVersion == null!))
                e.Entity.RowVersion = new byte[8];
            return base.SaveChangesAsync(ct);
        }
    }

    private static readonly DateOnly Hoje = DateOnly.FromDateTime(DateTime.Today);

    private static (TitulosReceberService svc, ConcurrentDb db) Criar()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new ConcurrentDb(opts);
        db.Empresas.Add(new Empresa { IdEmpresa = 1, Bairro = "b", Cep = "0", Cnpj = "0", Endereco = "e", NomeFantasia = "f", RazaoSocial = "r", Regime = "1" });
        db.Clientes.Add(new Cliente { IdCliente = 1, Nome = "Cliente Um", Fantasia = "f", Contato = "c", Email = "e", Cep = "0", Endereco = "e", Bairro = "b" });
        db.SaveChanges();
        var mapper = new MapperConfiguration(c => { c.AddProfile<TitulosReceberProfile>(); c.AddProfile<ContasBancariasProfile>(); },
            Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();
        var user = new FakeUser();
        var contas = new ContasBancariasService(new ContasBancariasRepository(db), user, mapper);
        return (new TitulosReceberService(new TitulosReceberRepository(db), contas, user, mapper), db);
    }

    private static Task<(int idTitulo, int[] idsParcela)> NovoTitulo(TitulosReceberService svc, ConcurrentDb db, params decimal[] valores) => NovoTituloVenc(svc, db, new DateOnly(2026, 12, 10), valores);

    private static async Task<(int idTitulo, int[] idsParcela)> NovoTituloVenc(TitulosReceberService svc, ConcurrentDb db, DateOnly venc, params decimal[] valores)
    {
        var dto = new TituloReceberCreateDto
        {
            IdCliente = 1, IdEmpresa = 1, NumeroDocumento = "NF1", DataEmissao = Hoje,
            Parcelas = valores.Select(v => new ParcelaReceberCreateDto { Vencimento = venc, Valor = v }).ToList()
        };
        var id = await svc.CreateAsync(dto, default);
        var ids = await db.ParcelaRecebers.AsNoTracking().Where(p => p.IdTituloReceber == id).OrderBy(p => p.Numero).Select(p => p.IdParcelaReceber).ToArrayAsync();
        return (id, ids);
    }

    private static BaixaReceberDto Baixa(decimal pago, decimal juros = 0, decimal desc = 0) => new()
    { ValorPago = pago, Juros = juros, Desconto = desc, DataPagamento = Hoje };

    [Fact]
    public async Task Cria_titulo_manual_soma_total_e_desdobramento_AB()
    {
        var (svc, db) = Criar();
        var (id, _) = await NovoTitulo(svc, db, 60m, 40m);
        var t = await db.TituloRecebers.Include(x => x.ParcelaRecebers).AsNoTracking().SingleAsync(x => x.IdTituloReceber == id);
        Assert.Equal(100m, t.ValorTotal);
        Assert.Equal("ABERTO", t.Status);
        Assert.Null(t.IdNotaFiscal);
        var ps = t.ParcelaRecebers.OrderBy(p => p.Numero).ToList();
        Assert.Equal(new[] { "A", "B" }, ps.Select(p => p.Desdobramento));
        Assert.All(ps, p => { Assert.Equal("ABERTA", p.Status); Assert.Equal(p.ValorOriginal, p.Saldo); Assert.StartsWith("MAN:", p.ChaveIdempotencia); });
        Assert.NotEqual(ps[0].ChaveIdempotencia, ps[1].ChaveIdempotencia);
    }

    [Fact]
    public async Task Cria_titulo_com_cliente_inexistente_da_BadRequest()
    {
        var (svc, _) = Criar();
        var dto = new TituloReceberCreateDto { IdCliente = 99, IdEmpresa = 1, NumeroDocumento = "x", DataEmissao = Hoje,
            Parcelas = new() { new() { Vencimento = Hoje, Valor = 1m } } };
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(dto, default));
    }

    [Fact]
    public async Task Baixa_total_zera_saldo_e_marca_parcela_e_titulo_pagos()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoTitulo(svc, db, 100m);
        await svc.BaixarAsync(ids[0], Baixa(100m));

        var p = await db.ParcelaRecebers.AsNoTracking().SingleAsync();
        Assert.Equal(0m, p.Saldo);
        Assert.Equal("PAGA", p.Status);
        Assert.Equal("PAGO", (await db.TituloRecebers.AsNoTracking().SingleAsync()).Status);
        var b = await db.BaixaRecebers.AsNoTracking().SingleAsync();
        Assert.Equal("PAGAMENTO", b.Tipo);
        Assert.Equal("MANUAL", b.Origem);
        Assert.Equal(7, b.IdUsuario);
    }

    [Fact]
    public async Task Baixa_parcial_40_de_100_deixa_saldo_60_parcial()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoTitulo(svc, db, 100m);
        await svc.BaixarAsync(ids[0], Baixa(40m));
        var p = await db.ParcelaRecebers.AsNoTracking().SingleAsync();
        Assert.Equal(60m, p.Saldo);
        Assert.Equal("PARCIAL", p.Status);
        Assert.Equal("PARCIAL", (await db.TituloRecebers.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task Baixa_em_parcela_paga_da_Conflict()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoTitulo(svc, db, 100m);
        await svc.BaixarAsync(ids[0], Baixa(100m));
        await Assert.ThrowsAsync<ConflictException>(() => svc.BaixarAsync(ids[0], Baixa(10m)));
    }

    [Fact]
    public async Task Principal_maior_que_saldo_da_BadRequest()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoTitulo(svc, db, 100m);
        // 105 - 3 + 0 = 102 > 100
        await Assert.ThrowsAsync<BadRequestException>(() => svc.BaixarAsync(ids[0], Baixa(105m, 3m)));
        Assert.Empty(db.BaixaRecebers);
    }

    [Fact]
    public async Task Baixa_com_juros_e_desconto_grava_linhas_e_principal_100()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoTitulo(svc, db, 100m);
        await svc.BaixarAsync(ids[0], Baixa(105m, 7m, 2m)); // principal 105-7+2 = 100

        var p = await db.ParcelaRecebers.AsNoTracking().SingleAsync();
        Assert.Equal(0m, p.Saldo);
        var bs = await db.BaixaRecebers.AsNoTracking().ToListAsync();
        Assert.Equal(3, bs.Count);
        Assert.Equal(105m, bs.Single(b => b.Tipo == "PAGAMENTO").Valor);
        Assert.Equal(7m, bs.Single(b => b.Tipo == "JUROS").Valor);
        Assert.Equal(2m, bs.Single(b => b.Tipo == "DESCONTO").Valor);
        Assert.Single(bs.Select(b => b.DataBaixa).Distinct());
    }

    [Fact]
    public async Task Estorno_restaura_saldo_mantem_historico_e_segundo_estorno_da_Conflict()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoTitulo(svc, db, 100m);
        await svc.BaixarAsync(ids[0], Baixa(105m, 7m, 2m));
        var pag = await db.BaixaRecebers.AsNoTracking().SingleAsync(b => b.Tipo == "PAGAMENTO");

        await svc.EstornarAsync(pag.IdBaixaReceber, "erro de lancamento");

        var p = await db.ParcelaRecebers.AsNoTracking().SingleAsync();
        Assert.Equal(100m, p.Saldo);
        Assert.Equal("ABERTA", p.Status);
        Assert.Equal("ABERTO", (await db.TituloRecebers.AsNoTracking().SingleAsync()).Status);
        var bs = await db.BaixaRecebers.AsNoTracking().ToListAsync();
        Assert.Equal(4, bs.Count);
        Assert.Equal(105m, bs.Single(b => b.IdBaixaReceber == pag.IdBaixaReceber).Valor);
        var est = bs.Single(b => b.Tipo == "ESTORNO");
        Assert.Equal(100m, est.Valor);
        Assert.Equal(pag.IdBaixaReceber, est.IdBaixaEstornada);
        Assert.Equal("erro de lancamento", est.Motivo);

        await Assert.ThrowsAsync<ConflictException>(() => svc.EstornarAsync(pag.IdBaixaReceber, "de novo"));
    }

    [Fact]
    public async Task Estorno_de_uma_de_duas_baixas_parciais_deixa_parcela_parcial()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoTitulo(svc, db, 100m);
        await svc.BaixarAsync(ids[0], Baixa(40m));
        await svc.BaixarAsync(ids[0], Baixa(10m));
        var primeira = await db.BaixaRecebers.AsNoTracking().OrderBy(b => b.IdBaixaReceber).FirstAsync();
        await svc.EstornarAsync(primeira.IdBaixaReceber, "x");
        var p = await db.ParcelaRecebers.AsNoTracking().SingleAsync();
        Assert.Equal(90m, p.Saldo);
        Assert.Equal("PARCIAL", p.Status);
    }

    [Fact]
    public async Task Estorno_exige_motivo()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoTitulo(svc, db, 100m);
        await svc.BaixarAsync(ids[0], Baixa(40m));
        var b = await db.BaixaRecebers.AsNoTracking().SingleAsync();
        await Assert.ThrowsAsync<BadRequestException>(() => svc.EstornarAsync(b.IdBaixaReceber, " "));
    }

    [Fact]
    public async Task Lote_baixa_apenas_ids_informados_mesmo_com_mesmo_vencimento()
    {
        var (svc, db) = Criar();
        var (_, a) = await NovoTitulo(svc, db, 100m);
        var (_, b) = await NovoTitulo(svc, db, 50m);   // mesmo vencimento 2026-12-10
        await CriarConta(db, 5, false);

        await svc.BaixarLoteAsync(new[] { a[0] }, Hoje, 5);

        var ps = await db.ParcelaRecebers.AsNoTracking().ToListAsync();
        var pa = ps.Single(p => p.IdParcelaReceber == a[0]);
        Assert.Equal("PAGA", pa.Status);
        Assert.Equal(5, pa.IdContaBancaria);
        Assert.Equal("ABERTA", ps.Single(p => p.IdParcelaReceber == b[0]).Status);
        var bx = await db.BaixaRecebers.AsNoTracking().SingleAsync();
        Assert.Equal("LOTE", bx.Origem);
        Assert.Equal(100m, bx.Valor);
    }

    [Fact]
    public async Task Lote_e_atomico_quando_um_id_ja_esta_pago()
    {
        var (svc, db) = Criar();
        var (_, a) = await NovoTitulo(svc, db, 100m);
        var (_, b) = await NovoTitulo(svc, db, 50m);
        await CriarConta(db, 5, false);
        await svc.BaixarAsync(b[0], Baixa(50m));
        var antes = await db.BaixaRecebers.CountAsync();

        await Assert.ThrowsAsync<ConflictException>(() => svc.BaixarLoteAsync(new[] { a[0], b[0] }, Hoje, 5));

        Assert.Equal(antes, await db.BaixaRecebers.CountAsync());
        Assert.Equal(100m, (await db.ParcelaRecebers.AsNoTracking().SingleAsync(p => p.IdParcelaReceber == a[0])).Saldo);
    }

    [Fact]
    public async Task Concorrencia_DbUpdateConcurrencyException_vira_Conflict()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoTitulo(svc, db, 100m);
        db.Throw = true;
        var ex = await Assert.ThrowsAsync<ConflictException>(() => svc.BaixarAsync(ids[0], Baixa(100m)));
        Assert.Contains("outro usuário", ex.Message);
    }

    private static async Task CriarConta(ConcurrentDb db, int id, bool padrao, int carencia = 3, decimal juros = 3m, decimal multa = 2m)
    {
        db.ContaBancaria.Add(new ContaBancarium
        {
            IdContaBancaria = id, IdEmpresa = 1, Descricao = "d" + id, CodigoBanco = "341", Agencia = "1", Conta = "1",
            Provedor = "CNAB400_ITAU", EstrategiaNossoNumero = "NF_PARCELA", Padrao = padrao, Ativo = true,
            DiasCarencia = carencia, JurosMesPercentual = juros, MultaPercentual = multa
        });
        await db.SaveChangesAsync();
    }


    [Fact]
    public async Task Cancelar_sem_baixa_cancela_titulo_e_parcelas()
    {
        var (svc, db) = Criar();
        var (id, _) = await NovoTitulo(svc, db, 60m, 40m);
        await svc.CancelAsync(id, default);
        Assert.Equal("CANCELADO", (await db.TituloRecebers.AsNoTracking().SingleAsync()).Status);
        Assert.All(await db.ParcelaRecebers.AsNoTracking().ToListAsync(), p => { Assert.Equal("CANCELADA", p.Status); Assert.Equal(p.ValorOriginal, p.Saldo); });
    }

    [Fact]
    public async Task Cancelar_com_baixa_da_Conflict()
    {
        var (svc, db) = Criar();
        var (id, ids) = await NovoTitulo(svc, db, 100m);
        await svc.BaixarAsync(ids[0], Baixa(10m));
        await Assert.ThrowsAsync<ConflictException>(() => svc.CancelAsync(id, default));
    }

    [Fact]
    public async Task Cancelar_apos_pagamento_estornado_funciona()
    {
        var (svc, db) = Criar();
        var (id, ids) = await NovoTitulo(svc, db, 100m);
        await svc.BaixarAsync(ids[0], Baixa(100m));
        var pag = await db.BaixaRecebers.AsNoTracking().SingleAsync();
        await svc.EstornarAsync(pag.IdBaixaReceber, "x");
        await svc.CancelAsync(id, default);
        Assert.Equal("CANCELADO", (await db.TituloRecebers.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task Sugestao_respeita_carencia_e_inclui_multa()
    {
        var (svc, db) = Criar();
        await CriarConta(db, 1, true);
        // carencia 3: vencida ha 3 dias -> sem encargos; ha 4 dias -> 1 dia de juros (0.30) + multa (6.00)
        var (_, a) = await NovoTituloVenc(svc, db, Hoje.AddDays(-3), 300m);
        var (_, b) = await NovoTituloVenc(svc, db, Hoje.AddDays(-4), 300m);
        Assert.Equal(300m, await svc.CalcularSugestaoAsync(a[0], Hoje));
        Assert.Equal(306.30m, await svc.CalcularSugestaoAsync(b[0], Hoje));
    }

    [Fact]
    public async Task Sugestao_sem_conta_padrao_nao_cobra_juros()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoTituloVenc(svc, db, Hoje.AddDays(-60), 300m);
        Assert.Equal(300m, await svc.CalcularSugestaoAsync(ids[0], Hoje));
    }

    [Fact]
    public async Task Sugestao_com_data_futura_da_BadRequest()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoTitulo(svc, db, 300m);
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CalcularSugestaoAsync(ids[0], Hoje.AddDays(1)));
    }

    [Fact]
    public async Task Valor_com_mais_de_duas_casas_da_BadRequest()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoTitulo(svc, db, 100m);
        await Assert.ThrowsAsync<BadRequestException>(() => svc.BaixarAsync(ids[0], Baixa(50.005m)));
        await Assert.ThrowsAsync<BadRequestException>(() => svc.BaixarAsync(ids[0], Baixa(50m, 0.001m)));
        await Assert.ThrowsAsync<BadRequestException>(() => svc.BaixarAsync(ids[0], Baixa(50m, 0m, 0.001m)));
        var dto = new TituloReceberCreateDto { IdCliente = 1, IdEmpresa = 1, NumeroDocumento = "x", DataEmissao = Hoje,
            Parcelas = new() { new() { Vencimento = Hoje, Valor = 10.005m } } };
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(dto, default));
        Assert.Empty(db.BaixaRecebers);
    }

    [Fact]
    public async Task Data_de_pagamento_futura_ou_vazia_da_BadRequest()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoTitulo(svc, db, 100m);
        var futura = Baixa(10m); futura.DataPagamento = Hoje.AddDays(1);
        var vazia = Baixa(10m); vazia.DataPagamento = default;
        await Assert.ThrowsAsync<BadRequestException>(() => svc.BaixarAsync(ids[0], futura));
        await Assert.ThrowsAsync<BadRequestException>(() => svc.BaixarAsync(ids[0], vazia));
        await Assert.ThrowsAsync<BadRequestException>(() => svc.BaixarLoteAsync(new[] { ids[0] }, Hoje.AddDays(1), 5));
    }

    [Fact]
    public async Task Lote_acima_de_500_da_BadRequest()
    {
        var (svc, _) = Criar();
        await Assert.ThrowsAsync<BadRequestException>(() => svc.BaixarLoteAsync(Enumerable.Range(1, 501), Hoje, 5));
    }

    [Fact]
    public async Task Estorno_com_saldo_inconsistente_lanca_Conflict_e_nao_persiste()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoTitulo(svc, db, 100m);
        await svc.BaixarAsync(ids[0], Baixa(40m));   // saldo 60
        // PAGAMENTO forjado de 500 numa parcela de 100: restaurar estouraria ValorOriginal
        db.BaixaRecebers.Add(new BaixaReceber { IdParcelaReceber = ids[0], Tipo = "PAGAMENTO", Valor = 500m, DataPagamento = Hoje,
            DataBaixa = DateTime.Now.AddMinutes(1), IdUsuario = 7, Origem = "MANUAL" });
        await db.SaveChangesAsync();
        var forjada = await db.BaixaRecebers.AsNoTracking().SingleAsync(b => b.Valor == 500m);

        await Assert.ThrowsAsync<ConflictException>(() => svc.EstornarAsync(forjada.IdBaixaReceber, "x"));

        Assert.DoesNotContain(db.BaixaRecebers.AsNoTracking(), b => b.Tipo == "ESTORNO");
        Assert.Equal(60m, (await db.ParcelaRecebers.AsNoTracking().SingleAsync()).Saldo);
    }

    [Fact]
    public async Task Titulo_fica_PAGO_quando_ultimas_duas_parcelas_sao_pagas_em_sequencia()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoTitulo(svc, db, 50m, 50m);
        await svc.BaixarAsync(ids[0], Baixa(50m));
        Assert.Equal("PARCIAL", (await db.TituloRecebers.AsNoTracking().SingleAsync()).Status);
        await svc.BaixarAsync(ids[1], Baixa(50m));
        Assert.Equal("PAGO", (await db.TituloRecebers.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task Lote_nao_troca_conta_de_parcela_com_nosso_numero()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoTitulo(svc, db, 100m, 100m);
        await CriarConta(db, 5, false);
        await CriarConta(db, 6, false);
        var p0 = await db.ParcelaRecebers.SingleAsync(p => p.IdParcelaReceber == ids[0]);
        p0.NossoNumero = "123"; p0.IdContaBancaria = 6;
        await db.SaveChangesAsync();

        await svc.BaixarLoteAsync(ids, Hoje, 5);

        var ps = await db.ParcelaRecebers.AsNoTracking().ToListAsync();
        Assert.Equal(6, ps.Single(p => p.IdParcelaReceber == ids[0]).IdContaBancaria);
        Assert.Equal(5, ps.Single(p => p.IdParcelaReceber == ids[1]).IdContaBancaria);
    }

    [Fact]
    public async Task Update_rejeita_vencimento_acordado_anterior_a_emissao()
    {
        var (svc, db) = Criar();
        var (id, ids) = await NovoTitulo(svc, db, 100m);
        var dto = new TituloReceberUpdateDto { NumeroDocumento = "NF1",
            Parcelas = new() { new() { IdParcelaReceber = ids[0], VencimentoAcordado = Hoje.AddDays(-1) } } };
        await Assert.ThrowsAsync<BadRequestException>(() => svc.UpdateAsync(id, dto, default));
    }

    [Fact]
    public async Task Lote_falha_no_meio_nao_persiste_nenhuma_baixa_nem_saldo()
    {
        var (svc, db) = Criar();
        var (_, a) = await NovoTitulo(svc, db, 100m);
        var (_, b) = await NovoTitulo(svc, db, 50m);
        await CriarConta(db, 5, false);
        db.Throw = true;   // falha no commit da unidade de trabalho, apos todas as parcelas terem sido aplicadas em memoria

        await Assert.ThrowsAsync<ConflictException>(() => svc.BaixarLoteAsync(new[] { a[0], b[0] }, Hoje, 5));

        Assert.Equal(0, await db.BaixaRecebers.AsNoTracking().CountAsync());
        var ps = await db.ParcelaRecebers.AsNoTracking().ToListAsync();
        Assert.All(ps, p => { Assert.Equal(p.ValorOriginal, p.Saldo); Assert.Equal("ABERTA", p.Status); });
    }

    // ---- retry da estrategia de execucao (Task 9b) ----
    private sealed class TransienteTeste : Exception { }

    // Simula o ExecutionStrategy: se o delegate falha de forma transitoria, reexecuta-o no mesmo contexto (com o estado rastreado remanescente).
    private sealed class RetryRepo : TitulosReceberRepository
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

    private static (TitulosReceberService svc, RetryRepo repo) CriarRetry(ConcurrentDb db)
    {
        var mapper = new MapperConfiguration(c => { c.AddProfile<TitulosReceberProfile>(); c.AddProfile<ContasBancariasProfile>(); },
            Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();
        var user = new FakeUser();
        var repo = new RetryRepo(db);
        return (new TitulosReceberService(repo, new ContasBancariasService(new ContasBancariasRepository(db), user, mapper), user, mapper), repo);
    }

    [Fact]
    public async Task Retry_da_estrategia_na_baixa_aplica_uma_vez_saldo_e_status_corretos()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoTitulo(svc, db, 100m);
        var (svcRetry, repo) = CriarRetry(db);
        db.TransienteNoPrimeiroSave = true;   // 1a tentativa: muta parcela + adiciona baixas e falha no SaveChanges

        await svcRetry.BaixarAsync(ids[0], Baixa(105m, 7m, 2m));

        Assert.Equal(2, repo.Execucoes);
        var bs = await db.BaixaRecebers.AsNoTracking().ToListAsync();
        Assert.Equal(3, bs.Count);   // PAGAMENTO + JUROS + DESCONTO, uma unica vez
        var p = await db.ParcelaRecebers.AsNoTracking().SingleAsync();
        Assert.Equal(0m, p.Saldo);
        Assert.Equal("PAGA", p.Status);
        Assert.Equal("PAGO", (await db.TituloRecebers.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task Retry_da_estrategia_no_estorno_gera_um_estorno_e_restaura_saldo_uma_vez()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoTitulo(svc, db, 100m);
        await svc.BaixarAsync(ids[0], Baixa(40m));
        var pag = await db.BaixaRecebers.AsNoTracking().SingleAsync(b => b.Tipo == "PAGAMENTO");
        var (svcRetry, repo) = CriarRetry(db);
        db.TransienteNoPrimeiroSave = true;

        await svcRetry.EstornarAsync(pag.IdBaixaReceber, "erro");

        Assert.Equal(2, repo.Execucoes);
        Assert.Equal(1, await db.BaixaRecebers.AsNoTracking().CountAsync(b => b.Tipo == "ESTORNO"));
        var p = await db.ParcelaRecebers.AsNoTracking().SingleAsync();
        Assert.Equal(100m, p.Saldo);
        Assert.Equal("ABERTA", p.Status);
        Assert.Equal("ABERTO", (await db.TituloRecebers.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task Retry_da_estrategia_na_baixa_em_lote_aplica_cada_parcela_uma_vez()
    {
        var (svc, db) = Criar();
        var (_, a) = await NovoTitulo(svc, db, 100m);
        var (_, b) = await NovoTitulo(svc, db, 50m);
        await CriarConta(db, 5, false);
        var (svcRetry, repo) = CriarRetry(db);
        db.TransienteNoPrimeiroSave = true;

        await svcRetry.BaixarLoteAsync(new[] { a[0], b[0] }, Hoje, 5);

        Assert.Equal(2, repo.Execucoes);
        Assert.Equal(2, await db.BaixaRecebers.AsNoTracking().CountAsync());
        Assert.All(await db.ParcelaRecebers.AsNoTracking().ToListAsync(), p => { Assert.Equal(0m, p.Saldo); Assert.Equal("PAGA", p.Status); });
    }
}
