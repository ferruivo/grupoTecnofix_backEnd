using ClosedXML.Excel;
using GrupoTecnofix_Api.BLL.Financeiro;
using GrupoTecnofix_Api.BLL.Templates;
using GrupoTecnofix_Api.Data;
using GrupoTecnofix_Api.Data.Repositories;
using GrupoTecnofix_Api.Dtos.Financeiro;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GrupoTecnofix_Api.Tests.Financeiro;

public class FluxoFinanceiroServiceTests
{
    static FluxoFinanceiroServiceTests() => QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

    private static readonly DateOnly Hoje = new(2026, 12, 11);
    private static DateOnly D(int dia) => new(2026, 12, dia);

    private static (FluxoFinanceiroService svc, AppDbContext db) Criar(int max = 5000)
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new AppDbContext(opts);
        db.Clientes.Add(Cli(1, "Cliente Um"));
        db.Clientes.Add(Cli(2, "Cliente Dois"));
        db.Fornecedores.Add(new Fornecedore { IdFornecedor = 1, Razaosocial = "Forn Um", Cpfcnpj = "1", Ie = "1", Cep = "0", Endereco = "e", Numero = "1", Bairro = "b", IdMunicipio = 1, Ipi = "N", Icms = "N" });
        db.SaveChanges();
        return (new FluxoFinanceiroService(new FluxoFinanceiroRepository(db), max, () => Hoje), db);
    }

    private static Cliente Cli(int id, string nome) => new() { IdCliente = id, Nome = nome, Fantasia = "f", Contato = "c", Email = "e", Cep = "0", Endereco = "e", Bairro = "b" };

    private static int _seq;

    private static void Receber(AppDbContext db, DateOnly venc, decimal saldo, string status = "ABERTA", decimal? original = null,
        DateOnly? acordado = null, string tituloStatus = "ABERTO", int empresa = 1, int? conta = null, int cliente = 1, string doc = "NF1")
    {
        var t = new TituloReceber { IdCliente = cliente, IdEmpresa = empresa, NumeroDocumento = doc, DataEmissao = D(1), ValorTotal = original ?? saldo, Status = tituloStatus };
        t.ParcelaRecebers.Add(new ParcelaReceber
        {
            Numero = 1, Desdobramento = "A", VencimentoOriginal = venc, VencimentoAcordado = acordado, ValorOriginal = original ?? saldo, Saldo = saldo,
            Status = status, IdContaBancaria = conta, ChaveIdempotencia = "k" + (++_seq), RowVersion = new byte[8]
        });
        db.TituloRecebers.Add(t);
        db.SaveChanges();
    }

    private static void Pagar(AppDbContext db, DateOnly venc, decimal saldo, string status = "ABERTA", decimal? valor = null,
        bool fora = false, string tituloStatus = "ABERTO", int empresa = 1, int? conta = null, string doc = "P1")
    {
        var t = new TituloPagar { IdFornecedor = 1, IdEmpresa = empresa, NumeroDocumento = doc, DataEmissao = D(1), ValorTotal = valor ?? saldo, ForaDoFluxo = fora, Status = tituloStatus };
        t.ParcelaPagars.Add(new ParcelaPagar { Numero = 1, Vencimento = venc, Valor = valor ?? saldo, Saldo = saldo, Status = status, IdContaBancaria = conta, RowVersion = new byte[8] });
        db.TituloPagars.Add(t);
        db.SaveChanges();
    }

    private static FluxoFiltro F(int de = 10, int ate = 20) => new() { De = D(de), Ate = D(ate) };

    // Exemplo trabalhado: 3 receber + 2 pagar, periodo 10..20
    private static void Exemplo(AppDbContext db)
    {
        Receber(db, D(10), 1000m);                                                // R1
        Receber(db, D(5), 500m, "PARCIAL", original: 800m, acordado: D(12));      // R2 (saldo 500, acordado dia 12)
        Receber(db, D(12), 300m);                                                 // R3
        Pagar(db, D(10), 400m);                                                   // P1
        Pagar(db, D(15), 900m);                                                   // P2
    }

    [Fact]
    public async Task Agrupa_por_data_com_saldo_acumulado()
    {
        var (svc, db) = Criar();
        Exemplo(db);
        var r = await svc.GetAsync(F());

        Assert.Equal(3, r.Dias.Count);
        Assert.Equal(D(10), r.Dias[0].Data);
        Assert.Equal((1000m, 400m, 600m, 600m), (r.Dias[0].Entradas, r.Dias[0].Saidas, r.Dias[0].SaldoDia, r.Dias[0].SaldoAcumulado));
        Assert.Equal((1, 1), (r.Dias[0].QtdParcelasReceber, r.Dias[0].QtdParcelasPagar));
        Assert.Equal(D(12), r.Dias[1].Data);
        Assert.Equal((800m, 0m, 800m, 1400m), (r.Dias[1].Entradas, r.Dias[1].Saidas, r.Dias[1].SaldoDia, r.Dias[1].SaldoAcumulado));
        Assert.Equal(2, r.Dias[1].QtdParcelasReceber);
        Assert.Equal(D(15), r.Dias[2].Data);
        Assert.Equal((0m, 900m, -900m, 500m), (r.Dias[2].Entradas, r.Dias[2].Saidas, r.Dias[2].SaldoDia, r.Dias[2].SaldoAcumulado));
        Assert.Equal((1800m, 1300m, 500m), (r.Totais.Entradas, r.Totais.Saidas, r.Totais.Saldo));
        Assert.Equal((3, 2), (r.Totais.QtdParcelasReceber, r.Totais.QtdParcelasPagar));
        Assert.Equal(0m, r.SaldoInicial);
        Assert.Equal(0m, r.EmAtraso.Saldo);
    }

    [Fact]
    public async Task Usa_saldo_da_parcela_parcial_e_vencimento_acordado()
    {
        var (svc, db) = Criar();
        Receber(db, D(5), 500m, "PARCIAL", original: 800m, acordado: D(12));
        var r = await svc.GetAsync(F());
        var dia = Assert.Single(r.Dias);
        Assert.Equal(D(12), dia.Data);
        Assert.Equal(500m, dia.Entradas);
        Assert.Equal(0m, r.EmAtraso.Entradas); // original 05 seria atraso, mas o acordado vale
    }

    [Fact]
    public async Task Exclui_titulo_cancelado_e_parcelas_nao_abertas()
    {
        var (svc, db) = Criar();
        Receber(db, D(10), 100m, tituloStatus: "CANCELADO");
        Receber(db, D(10), 0m, "PAGA");
        Receber(db, D(10), 0m, "CANCELADA");
        Pagar(db, D(10), 200m, tituloStatus: "CANCELADO");
        Pagar(db, D(10), 0m, "PAGA", valor: 300m);
        Receber(db, D(11), 50m);
        var r = await svc.GetAsync(F());
        var dia = Assert.Single(r.Dias);
        Assert.Equal(50m, dia.Entradas);
        Assert.Equal(0m, dia.Saidas);
    }

    [Fact]
    public async Task ForaDoFluxo_excluido_por_padrao_e_incluido_com_flag()
    {
        var (svc, db) = Criar();
        Pagar(db, D(10), 200m, fora: true);
        Pagar(db, D(10), 100m);
        var padrao = await svc.GetAsync(F());
        Assert.Equal(100m, padrao.Totais.Saidas);
        var f = F(); f.IncluirForaDoFluxo = true;
        var com = await svc.GetAsync(f);
        Assert.Equal(300m, com.Totais.Saidas);
    }

    [Fact]
    public async Task Em_atraso_fica_separado_e_fora_do_acumulado()
    {
        var (svc, db) = Criar();
        Receber(db, D(8), 700m);
        Pagar(db, D(9), 250m);
        Receber(db, D(10), 100m);
        Receber(db, D(25), 999m); // depois do periodo
        var r = await svc.GetAsync(F());
        Assert.Equal((700m, 250m, 450m), (r.EmAtraso.Entradas, r.EmAtraso.Saidas, r.EmAtraso.Saldo));
        Assert.Equal((1, 1), (r.EmAtraso.QtdParcelasReceber, r.EmAtraso.QtdParcelasPagar));
        var dia = Assert.Single(r.Dias);
        Assert.Equal(100m, dia.SaldoAcumulado);
        Assert.Equal(100m, r.Totais.Saldo);
    }

    [Fact]
    public async Task Filtra_por_conta_e_empresa()
    {
        var (svc, db) = Criar();
        Receber(db, D(10), 100m, conta: 5, empresa: 1);
        Receber(db, D(10), 200m, conta: 6, empresa: 2);
        Pagar(db, D(10), 50m, conta: 5, empresa: 1);
        Pagar(db, D(10), 70m, conta: 6, empresa: 2);
        var f = F(); f.IdContaBancaria = 5;
        var c = await svc.GetAsync(f);
        Assert.Equal((100m, 50m), (c.Totais.Entradas, c.Totais.Saidas));
        var g = F(); g.IdEmpresa = 2;
        var e = await svc.GetAsync(g);
        Assert.Equal((200m, 70m), (e.Totais.Entradas, e.Totais.Saidas));
    }

    [Fact]
    public async Task Periodo_invalido_ou_maior_que_366_dias_gera_BadRequest()
    {
        var (svc, _) = Criar();
        await Assert.ThrowsAsync<BadRequestException>(() => svc.GetAsync(new FluxoFiltro { De = D(20), Ate = D(10) }));
        await Assert.ThrowsAsync<BadRequestException>(() => svc.GetAsync(new FluxoFiltro { De = new(2026, 1, 1), Ate = new(2027, 1, 2) }));
        // limite: 366 dias inclusivos (01/01/2026..01/01/2027 inclusive) e aceito
        await svc.GetAsync(new FluxoFiltro { De = new(2026, 1, 1), Ate = new(2027, 1, 1) });
    }

    [Fact]
    public async Task Excel_do_fluxo_tem_cabecalho_e_linhas()
    {
        var (svc, db) = Criar();
        Exemplo(db);
        var bytes = await svc.ExportFluxoToExcelAsync(F());
        using var wb = new XLWorkbook(new MemoryStream(bytes));
        var ws = wb.Worksheet(1);
        Assert.Equal("Data", ws.Cell(1, 1).GetString());
        Assert.Equal("Entradas", ws.Cell(1, 2).GetString());
        Assert.Equal("SaldoAcumulado", ws.Cell(1, 5).GetString());
        Assert.Equal("Em atraso", ws.Cell(2, 1).GetString());
        Assert.Equal("10/12/2026", ws.Cell(3, 1).GetString());
        Assert.Equal(600m, ws.Cell(3, 5).GetValue<decimal>());
        Assert.Equal("Total", ws.Cell(6, 1).GetString());
        Assert.Equal(500m, ws.Cell(6, 4).GetValue<decimal>());
    }

    // ---------------- resumo / PDF / Excel ----------------

    private static void ExemploResumo(AppDbContext db)
    {
        Receber(db, D(5), 100m, doc: "NF-A");                          // vencido (hoje = 11)
        Receber(db, D(20), 250m, "PARCIAL", original: 400m, doc: "NF-B");
        Receber(db, new DateOnly(2027, 1, 5), 90m, doc: "NF-C");
        Receber(db, D(6), 0m, "PAGA", original: 60m, doc: "NF-D");
        Receber(db, D(6), 70m, tituloStatus: "CANCELADO", doc: "NF-X");
    }

    [Fact]
    public async Task Resumo_receber_totaliza_vencidos_e_a_vencer_e_exclui_cancelado()
    {
        var (svc, db) = Criar();
        ExemploResumo(db);
        var r = await svc.GetResumoAsync(true, new ResumoTitulosFiltro());
        Assert.Equal(4, r.Linhas.Count);
        Assert.Equal(60m + 100m + 400m + 90m, r.TotalOriginal);
        Assert.Equal(440m, r.TotalSaldo);
        Assert.Equal(100m, r.TotalVencido);
        Assert.Equal(340m, r.TotalAVencer);
        Assert.Equal("Cliente Um", r.Linhas[0].Parceiro);

        var abertos = await svc.GetResumoAsync(true, new ResumoTitulosFiltro { SomenteEmAberto = true });
        Assert.Equal(3, abertos.Linhas.Count);
    }

    [Fact]
    public async Task Resumo_pagar_filtra_por_fornecedor_e_periodo()
    {
        var (svc, db) = Criar();
        Pagar(db, D(10), 100m);
        Pagar(db, D(30), 200m);
        var r = await svc.GetResumoAsync(false, new ResumoTitulosFiltro { De = D(20), Ate = D(31), IdParceiro = 1 });
        var l = Assert.Single(r.Linhas);
        Assert.Equal("Forn Um", l.Parceiro);
        Assert.Equal(200m, r.TotalSaldo);
        Assert.Empty((await svc.GetResumoAsync(false, new ResumoTitulosFiltro { IdParceiro = 99 })).Linhas);
    }

    [Fact]
    public async Task Pdf_do_resumo_comeca_com_PDF_com_dados_e_sem_dados()
    {
        var (svc, db) = Criar();
        ExemploResumo(db);
        var com = await svc.ResumoPdfAsync(true, new ResumoTitulosFiltro());
        Assert.True(com.Length > 500);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(com, 0, 4));

        var vazio = await svc.ResumoPdfAsync(false, new ResumoTitulosFiltro());
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(vazio, 0, 4));
        var direto = ResumoTitulosPdfBuilder.Build(new ResumoTitulosDto { Receber = true, Hoje = Hoje });
        Assert.True(direto.Length > 0);
    }

    [Fact]
    public async Task Excel_do_resumo_tem_cabecalho_e_linhas()
    {
        var (svc, db) = Criar();
        ExemploResumo(db);
        var bytes = await svc.ResumoExcelAsync(true, new ResumoTitulosFiltro { SomenteEmAberto = true });
        using var wb = new XLWorkbook(new MemoryStream(bytes));
        var ws = wb.Worksheet(1);
        Assert.Equal("Documento", ws.Cell(1, 1).GetString());
        Assert.Equal("Parceiro", ws.Cell(1, 3).GetString());
        Assert.Equal("NF-A", ws.Cell(2, 1).GetString());
        Assert.Equal("Vencido", ws.Cell(2, 8).GetString());
        Assert.Equal(100m, ws.Cell(2, 6).GetValue<decimal>());
        Assert.Equal(10, ws.LastRowUsed()!.RowNumber()); // cabecalho + 3 + 3 totais + 3 contagens legado (receber)
        Assert.Equal("Total geral", ws.Cell(5, 1).GetString());
        Assert.Equal(100m + 400m + 90m, ws.Cell(5, 5).GetValue<decimal>());
        Assert.Equal(440m, ws.Cell(5, 6).GetValue<decimal>());
        Assert.Equal(100m, ws.Cell(6, 6).GetValue<decimal>());
        Assert.Equal(340m, ws.Cell(7, 6).GetValue<decimal>());
    }

    [Fact]
    public async Task Resumo_acima_do_limite_gera_BadRequest()
    {
        var (svc, db) = Criar(max: 2);
        Receber(db, D(10), 1m); Receber(db, D(11), 1m); Receber(db, D(12), 1m);
        var ex = await Assert.ThrowsAsync<BadRequestException>(() => svc.GetResumoAsync(true, new ResumoTitulosFiltro()));
        Assert.Contains("filtro", ex.Message, StringComparison.OrdinalIgnoreCase);
        await Assert.ThrowsAsync<BadRequestException>(() => svc.ResumoPdfAsync(true, new ResumoTitulosFiltro()));
        await Assert.ThrowsAsync<BadRequestException>(() => svc.ResumoExcelAsync(true, new ResumoTitulosFiltro()));
    }

    // ---------------- fix round 1 ----------------

    [Fact]
    public async Task Data_igual_a_Ate_entra_e_periodo_de_um_dia_funciona()
    {
        var (svc, db) = Criar();
        Receber(db, D(20), 10m);
        Pagar(db, D(21), 99m); // depois de Ate
        var r = await svc.GetAsync(F(10, 20));
        Assert.Equal(D(20), Assert.Single(r.Dias).Data);
        Assert.Equal(0m, r.Totais.Saidas);

        var um = await svc.GetAsync(new FluxoFiltro { De = D(20), Ate = D(20) });
        Assert.Equal(10m, Assert.Single(um.Dias).Entradas);
        Receber(db, D(19), 5m);
        var um2 = await svc.GetAsync(new FluxoFiltro { De = D(20), Ate = D(20) });
        Assert.Equal(5m, um2.EmAtraso.Entradas);
    }

    [Fact]
    public async Task Pagar_parcial_usa_saldo_menor_que_valor()
    {
        var (svc, db) = Criar();
        Pagar(db, D(12), 120m, "PARCIAL", valor: 500m);
        var r = await svc.GetAsync(F());
        Assert.Equal(120m, r.Totais.Saidas);
        Assert.Equal(-120m, r.Dias[0].SaldoAcumulado);
    }

    [Fact]
    public async Task Cap_exatamente_igual_ao_maximo_passa()
    {
        var (svc, db) = Criar(max: 3);
        Receber(db, D(10), 1m); Receber(db, D(11), 1m); Receber(db, D(12), 1m);
        Assert.Equal(3, (await svc.GetResumoAsync(true, new ResumoTitulosFiltro())).Linhas.Count);
        Receber(db, D(13), 1m);
        await Assert.ThrowsAsync<BadRequestException>(() => svc.GetResumoAsync(true, new ResumoTitulosFiltro()));
    }

    [Fact]
    public async Task Resumo_filtra_por_empresa()
    {
        var (svc, db) = Criar();
        Receber(db, D(10), 10m, empresa: 1);
        Receber(db, D(10), 20m, empresa: 2);
        Pagar(db, D(10), 30m, empresa: 1);
        Pagar(db, D(10), 40m, empresa: 2);
        Assert.Equal(20m, (await svc.GetResumoAsync(true, new ResumoTitulosFiltro { IdEmpresa = 2 })).TotalSaldo);
        Assert.Equal(30m, (await svc.GetResumoAsync(false, new ResumoTitulosFiltro { IdEmpresa = 1 })).TotalSaldo);
    }

    [Fact]
    public async Task Excel_do_fluxo_tem_coluna_de_saldo_acumulado_com_atraso()
    {
        var (svc, db) = Criar();
        Receber(db, D(8), 700m);
        Receber(db, D(10), 100m);
        var bytes = await svc.ExportFluxoToExcelAsync(F());
        using var wb = new XLWorkbook(new MemoryStream(bytes));
        var ws = wb.Worksheet(1);
        Assert.Equal("SaldoAcumuladoComAtraso", ws.Cell(1, 8).GetString());
        Assert.Equal(700m, ws.Cell(2, 8).GetValue<decimal>());
        Assert.Equal(100m, ws.Cell(3, 5).GetValue<decimal>());   // acumulado exclui atraso
        Assert.Equal(800m, ws.Cell(3, 8).GetValue<decimal>());   // com atraso
    }

    [Fact]
    public void Formatacao_ptBR_independe_da_cultura_do_host()
    {
        var antes = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
            Assert.Equal("1.234,50", GrupoTecnofix_Api.Helpers.PtBrFormat.Money(1234.5m));
            Assert.Equal("05/01/2026", GrupoTecnofix_Api.Helpers.PtBrFormat.Date(new DateOnly(2026, 1, 5)));
            Assert.Equal("01/2026", GrupoTecnofix_Api.Helpers.PtBrFormat.Month(new DateOnly(2026, 1, 5)));
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = antes; }
    }

    [Fact]
    public void Queries_do_fluxo_traduzem_para_SQL_Server()
    {
        // Provider relacional so para gerar SQL (ToQueryString nao abre conexao).
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=localhost;Database=x;Trusted_Connection=True;").Options;
        using var db = new AppDbContext(opts);
        var repo = new FluxoFinanceiroRepository(db);
        var f = new FluxoFiltro { De = D(10), Ate = D(20), IdEmpresa = 1, IdContaBancaria = 2 };
        foreach (var receber in new[] { true, false })
        {
            var dias = repo.DiasQuery(receber, f).ToQueryString();
            var atraso = repo.AtrasoQuery(receber, f).ToQueryString();
            Assert.Contains("GROUP BY", dias);
            Assert.Contains("SUM(", dias);
            Assert.Contains("COUNT(", atraso);
            if (receber) Assert.Contains("COALESCE", dias);
        }
    }

    [Fact]
    public void Controller_exige_as_policies_corretas()
    {
        var tipo = typeof(GrupoTecnofix_Api.Controllers.FinanceiroController);
        var acoes = tipo.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttributes(typeof(Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute), true).Any()).ToList();
        Assert.Equal(6, acoes.Count);

        string[] Policies(string nome) => acoes.Single(m => m.Name == nome)
            .GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true)
            .Cast<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>().Select(a => a.Policy ?? "").OrderBy(p => p).ToArray();

        var ambas = new[] { "financeiro.pagar.read", "financeiro.receber.read" };
        Assert.Equal(ambas, Policies("GetFluxo"));
        Assert.Equal(ambas, Policies("ExportFluxo"));
        Assert.Equal(new[] { "financeiro.receber.read" }, Policies("ResumoReceberPdf"));
        Assert.Equal(new[] { "financeiro.receber.read" }, Policies("ResumoReceberExport"));
        Assert.Equal(new[] { "financeiro.pagar.read" }, Policies("ResumoPagarPdf"));
        Assert.Equal(new[] { "financeiro.pagar.read" }, Policies("ResumoPagarExport"));
        foreach (var m in acoes) Assert.All(Policies(m.Name), p => Assert.False(string.IsNullOrEmpty(p)));
    }

    // ---------------- fix round 2: regra legada dos 5 dias (UContasReceber.pas:505) ----------------

    private static void Paga(AppDbContext db, DateOnly vencOriginal, DateOnly pagamento, string doc, DateOnly? acordado = null)
    {
        Receber(db, vencOriginal, 0m, "PAGA", original: 100m, acordado: acordado, doc: doc);
        var p = db.ParcelaRecebers.OrderBy(x => x.IdParcelaReceber).Last();
        db.BaixaRecebers.Add(new BaixaReceber { IdParcelaReceber = p.IdParcelaReceber, Tipo = "PAGAMENTO", Valor = 100m, DataPagamento = pagamento, DataBaixa = DateTime.Now, IdUsuario = 1, Origem = "MANUAL" });
        db.SaveChanges();
    }

    [Fact]
    public async Task Legado_5_dias_paga_com_5_dias_de_atraso_e_em_dia_e_6_e_atraso()
    {
        var (svc, db) = Criar();
        Paga(db, Hoje.AddDays(-5), Hoje, "EM5");
        Paga(db, Hoje.AddDays(-6), Hoje, "AT6");
        var r = await svc.GetResumoAsync(true, new ResumoTitulosFiltro());
        var em = r.Linhas.Single(l => l.Documento == "EM5");
        var at = r.Linhas.Single(l => l.Documento == "AT6");
        Assert.Equal(("EM_DIA", 5), (em.ClasseLegado, em.DiasAtraso));
        Assert.Equal(("ATRASO", 6), (at.ClasseLegado, at.DiasAtraso));
        Assert.Equal((1, 1, 0), (r.QtdPagasEmDia, r.QtdPagasEmAtraso, r.QtdEmAberto));
        Assert.Equal(5, FluxoFinanceiroService.ToleranciaDiasEmDia);
    }

    [Fact]
    public async Task Legado_usa_vencimento_original_e_nao_o_acordado()
    {
        var (svc, db) = Criar();
        // original 10 dias antes, acordado = hoje: legado usa vencimento_inicial -> atraso
        Paga(db, Hoje.AddDays(-10), Hoje, "ORIG", acordado: Hoje);
        var r = await svc.GetResumoAsync(true, new ResumoTitulosFiltro());
        Assert.Equal(("ATRASO", 10), (r.Linhas[0].ClasseLegado, r.Linhas[0].DiasAtraso));
    }

    [Fact]
    public async Task Legado_abertas_contam_como_aberto_e_vencido_continua_estrito()
    {
        var (svc, db) = Criar();
        Receber(db, Hoje.AddDays(-5), 10m, doc: "A5");   // vencida ha 5 dias: aberta
        Receber(db, Hoje.AddDays(-6), 20m, doc: "A6");
        Receber(db, Hoje.AddDays(1), 30m, doc: "F1");    // a vencer
        var r = await svc.GetResumoAsync(true, new ResumoTitulosFiltro());
        Assert.Equal((0, 0, 3), (r.QtdPagasEmDia, r.QtdPagasEmAtraso, r.QtdEmAberto));
        Assert.True(r.Linhas.Single(l => l.Documento == "A5").Vencido);   // sem tolerancia para abertas
        Assert.True(r.Linhas.Single(l => l.Documento == "A6").Vencido);
        Assert.False(r.Linhas.Single(l => l.Documento == "F1").Vencido);
        Assert.Equal(30m, r.TotalVencido);
        Assert.Equal(30m, r.TotalAVencer);
    }

    [Fact]
    public async Task Legado_nao_se_aplica_ao_pagar_e_nao_afeta_o_fluxo()
    {
        var (svc, db) = Criar();
        Pagar(db, Hoje.AddDays(-5), 10m);
        var r = await svc.GetResumoAsync(false, new ResumoTitulosFiltro());
        Assert.Equal("", r.Linhas[0].ClasseLegado);
        Assert.Equal(0, r.QtdEmAberto);
        // fluxo: vencimento real, sem tolerancia (atraso quando < De)
        var f = await svc.GetAsync(new FluxoFiltro { De = Hoje, Ate = Hoje.AddDays(5) });
        Assert.Equal(10m, f.EmAtraso.Saidas);
    }

    [Fact]
    public async Task Pdf_e_excel_do_resumo_receber_com_contagens_legado()
    {
        var (svc, db) = Criar();
        Paga(db, Hoje.AddDays(-5), Hoje, "EM5");
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(await svc.ResumoPdfAsync(true, new ResumoTitulosFiltro()), 0, 4));
        using var wb = new XLWorkbook(new MemoryStream(await svc.ResumoExcelAsync(true, new ResumoTitulosFiltro())));
        var ws = wb.Worksheet(1);
        Assert.Equal("ClasseLegado", ws.Cell(1, 10).GetString());
        Assert.Equal("EM_DIA", ws.Cell(2, 10).GetString());
        Assert.Equal("1", ws.Cell(6, 2).GetString()); // Pagas em dia
    }
}
