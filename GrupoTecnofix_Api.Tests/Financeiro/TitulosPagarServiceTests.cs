using AutoMapper;
using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.Data;
using GrupoTecnofix_Api.Data.Repositories;
using GrupoTecnofix_Api.Dtos.TituloPagar;
using GrupoTecnofix_Api.Mappings;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GrupoTecnofix_Api.Tests.Financeiro;

public class TitulosPagarServiceTests
{
    private sealed class FakeUser : ICurrentUserService
    {
        public int GetUsuarioLogadoId() => 7;
    }

    // Seam de concorrencia/commit: InMemory nao aplica RowVersion; simula o conflito do SQL Server.
    private sealed class PagarDb : AppDbContext
    {
        public bool Throw { get; set; }
        public bool TransienteNoPrimeiroSave { get; set; }
        public PagarDb(DbContextOptions<AppDbContext> o) : base(o) { }
        public override Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            if (Throw) throw new DbUpdateConcurrencyException("rowversion");
            if (TransienteNoPrimeiroSave) { TransienteNoPrimeiroSave = false; throw new TransienteTeste(); }
            foreach (var e in ChangeTracker.Entries<ParcelaPagar>().Where(e => e.State == EntityState.Added && e.Entity.RowVersion == null!))
                e.Entity.RowVersion = new byte[8];
            return base.SaveChangesAsync(ct);
        }
    }

    private static readonly DateOnly Hoje = DateOnly.FromDateTime(DateTime.Today);

    private static (TitulosPagarService svc, PagarDb db) Criar()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new PagarDb(opts);
        db.Empresas.Add(new Empresa { IdEmpresa = 1, Bairro = "b", Cep = "0", Cnpj = "0", Endereco = "e", NomeFantasia = "f", RazaoSocial = "r", Regime = "1" });
        db.Fornecedores.Add(new Fornecedore { IdFornecedor = 1, Razaosocial = "Forn Um", Cpfcnpj = "1", Ie = "1", Cep = "0", Endereco = "e", Numero = "1", Bairro = "b", IdMunicipio = 1, Ipi = "N", Icms = "N" });
        db.Fornecedores.Add(new Fornecedore { IdFornecedor = 2, Razaosocial = "Forn Dois", Cpfcnpj = "2", Ie = "1", Cep = "0", Endereco = "e", Numero = "1", Bairro = "b", IdMunicipio = 1, Ipi = "N", Icms = "N" });
        db.PlanoConta.Add(new PlanoContum { IdPlanoConta = 1, Codigo = "1", Descricao = "Ativo", Nivel = 1, Natureza = "D", Ativo = true });
        db.PlanoConta.Add(new PlanoContum { IdPlanoConta = 2, Codigo = "2", Descricao = "Inativo", Nivel = 1, Natureza = "D", Ativo = false });
        db.TipoPagamentos.Add(new TipoPagamento { IdTipoPagamento = 1, Descricao = "Boleto", Ativo = true });
        db.Condicoespagamentos.Add(new Condicoespagamento { IdCondicoespagamento = 1, Descricao = "30/60", Venc01 = "30", Venc02 = "60", Forames = "N" });
        db.SaveChanges();
        var mapper = new MapperConfiguration(c => c.AddProfile<TitulosPagarProfile>(),
            Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();
        return (new TitulosPagarService(new TitulosPagarRepository(db), new FakeUser(), mapper), db);
    }

    private static TituloPagarCreateDto Dto(decimal total, params (DateOnly venc, decimal valor)[] parcelas) => new()
    {
        IdFornecedor = 1, IdEmpresa = 1, NumeroDocumento = "D1", DataEmissao = Hoje, ValorTotal = total,
        Parcelas = parcelas.Select(p => new ParcelaPagarCreateDto { Vencimento = p.venc, Valor = p.valor }).ToList()
    };

    private static async Task<(int idTitulo, int[] ids)> Novo(TitulosPagarService svc, PagarDb db, TituloPagarCreateDto dto)
    {
        var id = await svc.CreateAsync(dto, default);
        var ids = await db.ParcelaPagars.AsNoTracking().Where(p => p.IdTituloPagar == id).OrderBy(p => p.Numero).Select(p => p.IdParcelaPagar).ToArrayAsync();
        return (id, ids);
    }

    private static Task<(int idTitulo, int[] ids)> NovoValores(TitulosPagarService svc, PagarDb db, DateOnly venc, params decimal[] valores)
        => Novo(svc, db, Dto(valores.Sum(), valores.Select(v => (venc, v)).ToArray()));

    private static BaixaPagarDto Baixa(decimal pago, decimal juros = 0, decimal desc = 0) => new()
    { ValorPago = pago, Juros = juros, Desconto = desc, DataPagamento = Hoje };

    // ---------------- criacao ----------------

    [Fact]
    public async Task Geracao_3_parcelas_intervalo_30_de_100_trunca_e_resto_na_ultima()
    {
        var (svc, db) = Criar();
        var dto = new TituloPagarCreateDto
        {
            IdFornecedor = 1, IdEmpresa = 1, DataEmissao = Hoje, ValorTotal = 100m,
            Geracao = new GeracaoParcelasDto { Quantidade = 3, PrimeiroVencimento = Hoje.AddDays(10), IntervaloDias = 30 }
        };
        var (id, _) = await Novo(svc, db, dto);
        var ps = await db.ParcelaPagars.AsNoTracking().Where(p => p.IdTituloPagar == id).OrderBy(p => p.Numero).ToListAsync();
        Assert.Equal(new[] { 33.33m, 33.33m, 33.34m }, ps.Select(p => p.Valor));
        Assert.Equal(new[] { Hoje.AddDays(10), Hoje.AddDays(40), Hoje.AddDays(70) }, ps.Select(p => p.Vencimento));
        Assert.Equal(100m, ps.Sum(p => p.Valor));
        Assert.All(ps, p => { Assert.Equal("ABERTA", p.Status); Assert.Equal(p.Valor, p.Saldo); });
        var t = await db.TituloPagars.AsNoTracking().SingleAsync();
        Assert.Equal("ABERTO", t.Status);
        Assert.Equal(100m, t.ValorTotal);
    }

    [Fact]
    public async Task Parcelas_explicitas_com_soma_diferente_do_total_da_BadRequest()
    {
        var (svc, _) = Criar();
        var dto = Dto(100m, (Hoje, 60m), (Hoje.AddDays(30), 30m));
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(dto, default));
    }

    [Fact]
    public async Task Condicao_de_pagamento_30_60_gera_2_parcelas_nas_datas_esperadas()
    {
        var (svc, db) = Criar();
        var dto = new TituloPagarCreateDto
        {
            IdFornecedor = 1, IdEmpresa = 1, DataEmissao = Hoje, ValorTotal = 100m,
            Condicao = new CondicaoParcelasDto { IdCondicaoPagamento = 1 }
        };
        var (id, _) = await Novo(svc, db, dto);
        var ps = await db.ParcelaPagars.AsNoTracking().Where(p => p.IdTituloPagar == id).OrderBy(p => p.Numero).ToListAsync();
        Assert.Equal(new[] { Hoje.AddDays(30), Hoje.AddDays(60) }, ps.Select(p => p.Vencimento));
        Assert.Equal(new[] { 50m, 50m }, ps.Select(p => p.Valor));
    }

    [Fact]
    public async Task Cria_com_mais_de_uma_forma_ou_nenhuma_da_BadRequest()
    {
        var (svc, _) = Criar();
        var nenhuma = new TituloPagarCreateDto { IdFornecedor = 1, IdEmpresa = 1, DataEmissao = Hoje, ValorTotal = 10m };
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(nenhuma, default));
        var duas = Dto(10m, (Hoje, 10m));
        duas.Geracao = new GeracaoParcelasDto { Quantidade = 1, PrimeiroVencimento = Hoje };
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(duas, default));
    }

    [Fact]
    public async Task Valida_fornecedor_empresa_plano_tipo_e_escala()
    {
        var (svc, _) = Criar();
        var d = Dto(10m, (Hoje, 10m)); d.IdFornecedor = 99;
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(d, default));
        d = Dto(10m, (Hoje, 10m)); d.IdEmpresa = 99;
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(d, default));
        d = Dto(10m, (Hoje, 10m)); d.IdPlanoConta = 99;
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(d, default));
        d = Dto(10m, (Hoje, 10m)); d.IdPlanoConta = 2;   // inativo
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(d, default));
        d = Dto(10m, (Hoje, 10m)); d.IdTipoPagamento = 99;
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(d, default));
        d = Dto(10.005m, (Hoje, 10.005m));
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(d, default));
        d = Dto(0m, (Hoje, 0m));
        await Assert.ThrowsAsync<BadRequestException>(() => svc.CreateAsync(d, default));
    }

    // ---------------- edicao ----------------

    [Fact]
    public async Task Editar_parcela_paga_da_Conflict_e_aberta_atualiza_vencimento()
    {
        var (svc, db) = Criar();
        var (id, ids) = await NovoValores(svc, db, Hoje.AddDays(5), 50m, 50m);
        await svc.BaixarAsync(ids[0], Baixa(50m));

        var novo = Hoje.AddDays(20);
        var upd = new TituloPagarUpdateDto { NumeroDocumento = "D2", Parcelas = new() { new() { IdParcelaPagar = ids[1], Vencimento = novo } } };
        await svc.UpdateAsync(id, upd, default);
        Assert.Equal(novo, (await db.ParcelaPagars.AsNoTracking().SingleAsync(p => p.IdParcelaPagar == ids[1])).Vencimento);
        Assert.Equal("D2", (await db.TituloPagars.AsNoTracking().SingleAsync()).NumeroDocumento);

        var bloq = new TituloPagarUpdateDto { Parcelas = new() { new() { IdParcelaPagar = ids[0], Vencimento = novo } } };
        await Assert.ThrowsAsync<ConflictException>(() => svc.UpdateAsync(id, bloq, default));
    }

    [Fact]
    public async Task Editar_parcela_com_pagamento_parcial_da_Conflict()
    {
        var (svc, db) = Criar();
        var (id, ids) = await NovoValores(svc, db, Hoje.AddDays(5), 100m);
        await svc.BaixarAsync(ids[0], Baixa(10m));
        var upd = new TituloPagarUpdateDto { Parcelas = new() { new() { IdParcelaPagar = ids[0], Vencimento = Hoje.AddDays(9) } } };
        await Assert.ThrowsAsync<ConflictException>(() => svc.UpdateAsync(id, upd, default));
    }

    // ---------------- baixa ----------------

    [Fact]
    public async Task Baixa_total_zera_saldo_e_marca_parcela_e_titulo_pagos()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoValores(svc, db, Hoje, 100m);
        await svc.BaixarAsync(ids[0], Baixa(100m));
        var p = await db.ParcelaPagars.AsNoTracking().SingleAsync();
        Assert.Equal(0m, p.Saldo);
        Assert.Equal("PAGA", p.Status);
        Assert.Equal("PAGO", (await db.TituloPagars.AsNoTracking().SingleAsync()).Status);
        var b = await db.BaixaPagars.AsNoTracking().SingleAsync();
        Assert.Equal("PAGAMENTO", b.Tipo);
        Assert.Equal("MANUAL", b.Origem);
        Assert.Equal(7, b.IdUsuario);
    }

    [Fact]
    public async Task Baixa_parcial_40_de_100_deixa_saldo_60_parcial()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoValores(svc, db, Hoje, 100m);
        await svc.BaixarAsync(ids[0], Baixa(40m));
        var p = await db.ParcelaPagars.AsNoTracking().SingleAsync();
        Assert.Equal(60m, p.Saldo);
        Assert.Equal("PARCIAL", p.Status);
        Assert.Equal("PARCIAL", (await db.TituloPagars.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task Baixa_com_tres_casas_decimais_da_BadRequest()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoValores(svc, db, Hoje, 100m);
        await Assert.ThrowsAsync<BadRequestException>(() => svc.BaixarAsync(ids[0], Baixa(50.005m)));
        await Assert.ThrowsAsync<BadRequestException>(() => svc.BaixarAsync(ids[0], Baixa(50m, 0.001m)));
        await Assert.ThrowsAsync<BadRequestException>(() => svc.BaixarAsync(ids[0], Baixa(50m, 0m, 0.001m)));
        Assert.Empty(db.BaixaPagars);
    }

    [Fact]
    public async Task Principal_maior_que_saldo_da_BadRequest()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoValores(svc, db, Hoje, 100m);
        await Assert.ThrowsAsync<BadRequestException>(() => svc.BaixarAsync(ids[0], Baixa(105m, 3m)));
        Assert.Empty(db.BaixaPagars);
    }

    [Fact]
    public async Task Baixa_com_juros_e_desconto_grava_tres_linhas_com_mesma_DataBaixa()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoValores(svc, db, Hoje, 100m);
        await svc.BaixarAsync(ids[0], Baixa(105m, 7m, 2m));
        var bs = await db.BaixaPagars.AsNoTracking().ToListAsync();
        Assert.Equal(3, bs.Count);
        Assert.Single(bs.Select(b => b.DataBaixa).Distinct());
        Assert.Equal(0m, (await db.ParcelaPagars.AsNoTracking().SingleAsync()).Saldo);
    }

    [Fact]
    public async Task Data_de_pagamento_futura_ou_vazia_da_BadRequest()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoValores(svc, db, Hoje, 100m);
        var futura = Baixa(10m); futura.DataPagamento = Hoje.AddDays(1);
        var vazia = Baixa(10m); vazia.DataPagamento = default;
        await Assert.ThrowsAsync<BadRequestException>(() => svc.BaixarAsync(ids[0], futura));
        await Assert.ThrowsAsync<BadRequestException>(() => svc.BaixarAsync(ids[0], vazia));
        await Assert.ThrowsAsync<BadRequestException>(() => svc.BaixarLoteAsync(new[] { ids[0] }, Hoje.AddDays(1), null));
    }

    // ---------------- estorno ----------------

    [Fact]
    public async Task Estorno_restaura_saldo_mantem_historico_e_segundo_estorno_da_Conflict()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoValores(svc, db, Hoje, 100m);
        await svc.BaixarAsync(ids[0], Baixa(105m, 7m, 2m));
        var pag = await db.BaixaPagars.AsNoTracking().SingleAsync(b => b.Tipo == "PAGAMENTO");

        await svc.EstornarAsync(pag.IdBaixaPagar, "erro de lancamento");

        var p = await db.ParcelaPagars.AsNoTracking().SingleAsync();
        Assert.Equal(100m, p.Saldo);
        Assert.Equal("ABERTA", p.Status);
        Assert.Equal("ABERTO", (await db.TituloPagars.AsNoTracking().SingleAsync()).Status);
        var bs = await db.BaixaPagars.AsNoTracking().ToListAsync();
        Assert.Equal(4, bs.Count);
        var est = bs.Single(b => b.Tipo == "ESTORNO");
        Assert.Equal(100m, est.Valor);
        Assert.Equal(pag.IdBaixaPagar, est.IdBaixaEstornada);
        Assert.Equal("erro de lancamento", est.Motivo);

        await Assert.ThrowsAsync<ConflictException>(() => svc.EstornarAsync(pag.IdBaixaPagar, "de novo"));
    }

    [Fact]
    public async Task Estorno_exige_motivo()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoValores(svc, db, Hoje, 100m);
        await svc.BaixarAsync(ids[0], Baixa(40m));
        var b = await db.BaixaPagars.AsNoTracking().SingleAsync();
        await Assert.ThrowsAsync<BadRequestException>(() => svc.EstornarAsync(b.IdBaixaPagar, " "));
    }

    [Fact]
    public async Task Estorno_com_saldo_inconsistente_da_Conflict_e_nao_persiste()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoValores(svc, db, Hoje, 100m);
        await svc.BaixarAsync(ids[0], Baixa(40m));
        db.BaixaPagars.Add(new BaixaPagar { IdParcelaPagar = ids[0], Tipo = "PAGAMENTO", Valor = 500m, DataPagamento = Hoje,
            DataBaixa = DateTime.Now.AddMinutes(1), IdUsuario = 7, Origem = "MANUAL" });
        await db.SaveChangesAsync();
        var forjada = await db.BaixaPagars.AsNoTracking().SingleAsync(b => b.Valor == 500m);

        await Assert.ThrowsAsync<ConflictException>(() => svc.EstornarAsync(forjada.IdBaixaPagar, "x"));

        Assert.DoesNotContain(db.BaixaPagars.AsNoTracking(), b => b.Tipo == "ESTORNO");
        Assert.Equal(60m, (await db.ParcelaPagars.AsNoTracking().SingleAsync()).Saldo);
    }

    [Fact]
    public async Task Estorno_parcial_de_duas_baixas_deixa_parcela_parcial()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoValores(svc, db, Hoje, 100m);
        await svc.BaixarAsync(ids[0], Baixa(40m));
        await svc.BaixarAsync(ids[0], Baixa(10m));
        var primeira = await db.BaixaPagars.AsNoTracking().OrderBy(b => b.IdBaixaPagar).FirstAsync();
        await svc.EstornarAsync(primeira.IdBaixaPagar, "x");
        var p = await db.ParcelaPagars.AsNoTracking().SingleAsync();
        Assert.Equal(90m, p.Saldo);
        Assert.Equal("PARCIAL", p.Status);
    }

    // ---------------- lote ----------------

    [Fact]
    public async Task Lote_baixa_apenas_ids_informados_e_grava_conta()
    {
        var (svc, db) = Criar();
        var (_, a) = await NovoValores(svc, db, Hoje, 100m);
        var (_, b) = await NovoValores(svc, db, Hoje, 50m);
        db.ContaBancaria.Add(new ContaBancarium { IdContaBancaria = 5, IdEmpresa = 1, Descricao = "c", CodigoBanco = "341", Agencia = "1", Conta = "1", Provedor = "CNAB400_ITAU", EstrategiaNossoNumero = "NF_PARCELA", Ativo = true });
        await db.SaveChangesAsync();

        await svc.BaixarLoteAsync(new[] { a[0] }, Hoje, 5);

        var ps = await db.ParcelaPagars.AsNoTracking().ToListAsync();
        var pa = ps.Single(p => p.IdParcelaPagar == a[0]);
        Assert.Equal("PAGA", pa.Status);
        Assert.Equal(5, pa.IdContaBancaria);
        Assert.Equal("ABERTA", ps.Single(p => p.IdParcelaPagar == b[0]).Status);
        var bx = await db.BaixaPagars.AsNoTracking().SingleAsync();
        Assert.Equal("LOTE", bx.Origem);
        Assert.Equal(100m, bx.Valor);
    }

    [Fact]
    public async Task Lote_com_id_ja_pago_da_Conflict_sem_persistir()
    {
        var (svc, db) = Criar();
        var (_, a) = await NovoValores(svc, db, Hoje, 100m);
        var (_, b) = await NovoValores(svc, db, Hoje, 50m);
        await svc.BaixarAsync(b[0], Baixa(50m));
        var antes = await db.BaixaPagars.CountAsync();
        await Assert.ThrowsAsync<ConflictException>(() => svc.BaixarLoteAsync(new[] { a[0], b[0] }, Hoje, null));
        Assert.Equal(antes, await db.BaixaPagars.CountAsync());
        Assert.Equal(100m, (await db.ParcelaPagars.AsNoTracking().SingleAsync(p => p.IdParcelaPagar == a[0])).Saldo);
    }

    [Fact]
    public async Task Lote_e_atomico_quando_commit_falha()
    {
        var (svc, db) = Criar();
        var (_, a) = await NovoValores(svc, db, Hoje, 100m);
        var (_, b) = await NovoValores(svc, db, Hoje, 50m);
        db.Throw = true;
        await Assert.ThrowsAsync<ConflictException>(() => svc.BaixarLoteAsync(new[] { a[0], b[0] }, Hoje, null));
        Assert.Equal(0, await db.BaixaPagars.AsNoTracking().CountAsync());
        Assert.All(await db.ParcelaPagars.AsNoTracking().ToListAsync(), p => { Assert.Equal(p.Valor, p.Saldo); Assert.Equal("ABERTA", p.Status); });
    }

    [Fact]
    public async Task Lote_acima_de_500_da_BadRequest()
    {
        var (svc, _) = Criar();
        await Assert.ThrowsAsync<BadRequestException>(() => svc.BaixarLoteAsync(Enumerable.Range(1, 501), Hoje, null));
    }

    [Fact]
    public async Task Concorrencia_vira_Conflict()
    {
        var (svc, db) = Criar();
        var (_, ids) = await NovoValores(svc, db, Hoje, 100m);
        db.Throw = true;
        var ex = await Assert.ThrowsAsync<ConflictException>(() => svc.BaixarAsync(ids[0], Baixa(100m)));
        Assert.Contains("outro usuário", ex.Message);
    }

    // ---------------- cancelamento ----------------

    [Fact]
    public async Task Cancelar_sem_baixa_cancela_titulo_e_parcelas()
    {
        var (svc, db) = Criar();
        var (id, _) = await NovoValores(svc, db, Hoje, 60m, 40m);
        await svc.CancelAsync(id, default);
        Assert.Equal("CANCELADO", (await db.TituloPagars.AsNoTracking().SingleAsync()).Status);
        Assert.All(await db.ParcelaPagars.AsNoTracking().ToListAsync(), p => Assert.Equal("CANCELADA", p.Status));
    }

    [Fact]
    public async Task Cancelar_com_baixa_nao_estornada_da_Conflict_e_apos_estorno_funciona()
    {
        var (svc, db) = Criar();
        var (id, ids) = await NovoValores(svc, db, Hoje, 100m);
        await svc.BaixarAsync(ids[0], Baixa(100m));
        await Assert.ThrowsAsync<ConflictException>(() => svc.CancelAsync(id, default));
        var pag = await db.BaixaPagars.AsNoTracking().SingleAsync();
        await svc.EstornarAsync(pag.IdBaixaPagar, "x");
        await svc.CancelAsync(id, default);
        Assert.Equal("CANCELADO", (await db.TituloPagars.AsNoTracking().SingleAsync()).Status);
    }

    // ---------------- filtros ----------------

    [Fact]
    public async Task Filtros_vencidas_aVencer_e_foraDoFluxo()
    {
        var (svc, db) = Criar();
        // T1: vencida (ontem) e nao paga
        var (t1, _) = await NovoValores(svc, db, Hoje.AddDays(-1), 100m);
        // T2: vence em 5 dias
        var (t2, _) = await NovoValores(svc, db, Hoje.AddDays(5), 100m);
        // T3: vencida mas paga -> nao entra em vencidas
        var (t3, p3) = await NovoValores(svc, db, Hoje.AddDays(-2), 100m);
        await svc.BaixarAsync(p3[0], Baixa(100m));
        // T4: vence em 30 dias, fora do fluxo
        var d4 = Dto(100m, (Hoje.AddDays(30), 100m)); d4.ForaDoFluxo = true;
        var (t4, _) = await Novo(svc, db, d4);

        var vencidas = await svc.GetPagedAsync(1, 50, new TituloPagarFiltro { Vencidas = true }, default);
        Assert.Equal(new[] { t1 }, vencidas.Items.Select(i => i.IdTituloPagar));

        var aVencer = await svc.GetPagedAsync(1, 50, new TituloPagarFiltro { AVencerDias = 7 }, default);
        Assert.Equal(new[] { t2 }, aVencer.Items.Select(i => i.IdTituloPagar));

        var fora = await svc.GetPagedAsync(1, 50, new TituloPagarFiltro { ForaDoFluxo = true }, default);
        Assert.Equal(new[] { t4 }, fora.Items.Select(i => i.IdTituloPagar));

        var pv = await svc.GetParcelasPagedAsync(1, 50, new TituloPagarFiltro { Vencidas = true }, default);
        Assert.Single(pv.Items);
        Assert.Equal(t1, pv.Items[0].IdTituloPagar);
        Assert.Equal("Forn Um", pv.Items[0].FornecedorNome);

        var porForn = await svc.GetPagedAsync(1, 50, new TituloPagarFiltro { IdFornecedor = 2 }, default);
        Assert.Empty(porForn.Items);
        var busca = await svc.GetPagedAsync(1, 50, new TituloPagarFiltro { Search = "Forn" }, default);
        Assert.Equal(4, busca.TotalItems);
        _ = t3;
    }

    [Fact]
    public async Task GetById_retorna_parcelas_e_saldo()
    {
        var (svc, db) = Criar();
        var (id, ids) = await NovoValores(svc, db, Hoje, 60m, 40m);
        await svc.BaixarAsync(ids[0], Baixa(10m));
        var d = await svc.GetByIdAsync(id, default);
        Assert.Equal(2, d.Parcelas.Count);
        Assert.Equal(90m, d.Saldo);
        Assert.Equal("Forn Um", d.FornecedorNome);
    }

    // ---- retry da estrategia de execucao (Task 9b) ----
    private sealed class TransienteTeste : Exception { }

    // Simula o ExecutionStrategy: se o delegate falha de forma transitoria, reexecuta-o no mesmo contexto (com o estado rastreado remanescente).
    private sealed class RetryRepo : TitulosPagarRepository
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
    public async Task Retry_da_estrategia_na_baixa_aplica_uma_vez_saldo_e_status_corretos()
    {
        var (_, db) = Criar();
        var mapper = new MapperConfiguration(c => c.AddProfile<TitulosPagarProfile>(),
            Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();
        var repo = new RetryRepo(db);
        var svc = new TitulosPagarService(repo, new FakeUser(), mapper);
        var (_, ids) = await NovoValores(svc, db, new DateOnly(2026, 12, 10), 100m);
        db.TransienteNoPrimeiroSave = true;   // 1a tentativa: muta parcela + adiciona baixas e falha no SaveChanges

        await svc.BaixarAsync(ids[0], Baixa(105m, 7m, 2m));

        Assert.Equal(2, repo.Execucoes);
        Assert.Equal(3, await db.BaixaPagars.AsNoTracking().CountAsync());   // PAGAMENTO + JUROS + DESCONTO, uma unica vez
        var p = await db.ParcelaPagars.AsNoTracking().SingleAsync();
        Assert.Equal(0m, p.Saldo);
        Assert.Equal("PAGA", p.Status);
        Assert.Equal("PAGO", (await db.TituloPagars.AsNoTracking().SingleAsync()).Status);
    }

    private static (TitulosPagarService svc, RetryRepo repo) CriarRetry(PagarDb db)
    {
        var mapper = new MapperConfiguration(c => c.AddProfile<TitulosPagarProfile>(),
            Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance).CreateMapper();
        var repo = new RetryRepo(db);
        return (new TitulosPagarService(repo, new FakeUser(), mapper), repo);
    }

    [Fact]
    public async Task Retry_da_estrategia_na_baixa_em_lote_aplica_cada_parcela_uma_vez()
    {
        var (_, db) = Criar();
        var (svc, repo) = CriarRetry(db);
        var (_, a) = await NovoValores(svc, db, new DateOnly(2026, 12, 10), 100m);
        var (_, b) = await NovoValores(svc, db, new DateOnly(2026, 12, 10), 50m);
        db.TransienteNoPrimeiroSave = true;

        await svc.BaixarLoteAsync(new[] { a[0], b[0] }, Hoje, null);

        Assert.Equal(2, repo.Execucoes);
        Assert.Equal(2, await db.BaixaPagars.AsNoTracking().CountAsync());
        Assert.All(await db.ParcelaPagars.AsNoTracking().ToListAsync(), p => { Assert.Equal(0m, p.Saldo); Assert.Equal("PAGA", p.Status); });
    }

    [Fact]
    public async Task Retry_da_estrategia_no_estorno_gera_um_estorno_e_restaura_saldo_uma_vez()
    {
        var (_, db) = Criar();
        var (svc, repo) = CriarRetry(db);
        var (_, ids) = await NovoValores(svc, db, new DateOnly(2026, 12, 10), 100m);
        await svc.BaixarAsync(ids[0], Baixa(40m));
        var pag = await db.BaixaPagars.AsNoTracking().SingleAsync(b => b.Tipo == "PAGAMENTO");
        var antes = repo.Execucoes;
        db.TransienteNoPrimeiroSave = true;

        await svc.EstornarAsync(pag.IdBaixaPagar, "erro");

        Assert.Equal(antes + 2, repo.Execucoes);
        Assert.Equal(1, await db.BaixaPagars.AsNoTracking().CountAsync(b => b.Tipo == "ESTORNO"));
        var p = await db.ParcelaPagars.AsNoTracking().SingleAsync();
        Assert.Equal(100m, p.Saldo);
        Assert.Equal("ABERTA", p.Status);
    }
}
