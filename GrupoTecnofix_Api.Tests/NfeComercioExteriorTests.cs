using System.Text.Json;
using ClosedXML.Excel;
using GrupoTecnofix_Api.BLL.Financeiro;
using GrupoTecnofix_Api.BLL.Importacao;
using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.BLL.Tributacao;
using GrupoTecnofix_Api.Dtos.Acbr;
using GrupoTecnofix_Api.Dtos.NotaFiscal;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Xunit;

namespace GrupoTecnofix_Api.Tests;

/// <summary>
/// Etapa 5: importação pela planilha do despachante (layout do leitor legado) e exportação.
/// A planilha de teste reproduz os 2 primeiros itens da NF 3102 AUTORIZADA (DI 2600111408, jan/2026) e os testes
/// conferem os valores do XML autorizado.
/// </summary>
public class NfeComercioExteriorTests
{
    private static readonly string[] Cabecalho =
    {
        "NR DI", "ADICAO", "ITEM", "CODIGO", "DESCRIÇÃO", "PESO BRUTO", "PESO LIQUIDO", "NCM", "QTD", "VMLE", "FRETE", "SEGURO",
        "VL ADUANEIRO", "% II", "VLR. II", "BASE IPI", "% IPI", "VLR. IPI", "Base PIS/COFINS", "% PIS", "VLR. PIS", "% COFINS",
        "VLR. COFINS", "TAXA SISCOMEX", "MARINHA MERCANTE", "BASE ICMS", "% ICMS", "VLR. ICMS"
    };

    // Itens 1 e 2 da NF 3102 autorizada (percentuais em fração, como vêm do despachante).
    private static readonly object[][] LinhasReais =
    {
        new object[] { "2600111408", 1, 1, "006022240100", "ARRUELA LISA 28x40x0,3 DIN988", 25.1, 23.4, "73182200", 10000, 540.1, 0.08, 0.97,
                       544.76, 0.16, 87.16, 631.92, 0.065, 41.07, 544.76, 0.021, 11.44, 0.0965, 52.57, 0.75, 0.14, 899.87, 0.18, 161.98 },
        new object[] { "2600111408", 1, 2, "006210530300", "ARRUELA AD1I 5,3 DIN6797", 52.3, 50.2, "73182200", 200000, 1190.2, 0.31, 2.15,
                       1198.65, 0.16, 191.78, 1390.43, 0.065, 90.38, 1198.65, 0.021, 25.17, 0.0965, 115.67, 1.66, 0.54, 1980.31, 0.18, 356.46 }
    };

    private static MemoryStream Planilha(IEnumerable<object[]> linhas, int colunas = 28)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("DI");
        for (var c = 0; c < colunas; c++) ws.Cell(1, c + 1).Value = Cabecalho[c];
        var r = 2;
        foreach (var l in linhas)
        {
            for (var c = 0; c < colunas; c++)
            {
                var cell = ws.Cell(r, c + 1);
                switch (l[c])
                {
                    case string s: cell.Value = s; break;
                    case int i: cell.Value = i; break;
                    case double d: cell.Value = d; break;
                }
            }
            r++;
        }
        var ms = new MemoryStream();
        wb.SaveAs(ms);
        ms.Position = 0;
        return ms;
    }

    private static List<LinhaImportacao> LerReais()
    {
        var (linhas, erros) = PlanilhaImportacaoLeitor.Ler(Planilha(LinhasReais));
        Assert.Empty(erros);
        return linhas;
    }

    private static NotaFiscalPreviewResponseDto MotorImportacao(IEnumerable<LinhaImportacao> linhas, string regime = "P")
        => MotorTributario.Calcular(new EntradaTributacao
        {
            Parametros = ParametrosTributarios.Resolver(regime, 0m, null, new List<string>(), 2026),
            DataEmissao = new DateOnly(2026, 1, 5),
            IdNaturezaOperacao = 44,
            NaturezaVenda = false,
            UfEmitente = "SP",
            Destinatario = new DestinatarioTributario { Uf = "EX", IndIeDest = 9 },
            Itens = linhas.Select(l => new ItemTributacaoEntrada
            {
                OrigemItem = "PLANILHA", IdProduto = 1, CodigoProduto = l.CodigoProduto, Ncm = l.Ncm, Cfop = "3102",
                CstIcms = "00", CstIpi = "50", Quantidade = l.Quantidade,
                PrecoUnitario = Math.Round(l.Valores.BaseIpi / l.Quantidade, 5),
                ValorFrete = l.Valores.Frete, ValorSeguro = l.Valores.Seguro, Importacao = l.Valores
            }).ToList()
        });

    private static List<NotaFiscalItemTributo> Gravados(NotaFiscalPreviewItemResponseDto i)
        => i.Tributos.Select(t => new NotaFiscalItemTributo
        {
            TipoTributo = t.TipoTributo, Cst = t.Cst, Csosn = t.Csosn, CclassTrib = t.CClassTrib, Observacao = t.Observacao,
            BaseCalculo = t.BaseCalculo, Aliquota = t.Aliquota, Valor = t.Valor
        }).ToList();

    private static NotaFiscalComercioExterior DiSantos() => new()
    {
        CodigoPais = "1600", NomePais = "China, Republica Popular", DataDi = new DateOnly(2026, 1, 6),
        LocalDesembaraco = "PORTO DE SANTOS", UfDesembaraco = "SP", DataDesembaraco = new DateOnly(2026, 1, 6),
        ViaTransporte = 1, Intermediacao = 1
    };

    // ---------------------------------------------------------------- planilha

    [Fact]
    public void Planilha_LayoutLegado_ConvertePercentuais()
    {
        var l = LerReais();
        Assert.Equal(2, l.Count);
        var v = l[0].Valores;
        Assert.Equal("2600111408", v.NumeroDi);
        Assert.Equal(1, v.Adicao);
        Assert.Equal(1, v.SequencialAdicao);
        Assert.Equal("006022240100", v.CodigoFabricante);
        Assert.Equal(10000m, l[0].Quantidade);
        Assert.Equal("73182200", l[0].Ncm);
        Assert.Equal(16m, v.PercentualIi);      // 0,16 x 100
        Assert.Equal(6.5m, v.PercentualIpi);
        Assert.Equal(2.1m, v.PercentualPis);
        Assert.Equal(9.65m, v.PercentualCofins);
        Assert.Equal(18m, v.PercentualIcms);
        Assert.Equal(899.87m, v.BaseIcms);
        Assert.Equal(0.75m, v.TaxaSiscomex);
        Assert.Equal(0.14m, v.Afrmm);
    }

    [Fact]
    public void Planilha_ParaNaPrimeiraLinhaVazia()
    {
        var linhas = LinhasReais.Concat(new[] { new object[28] }).Concat(new[] { LinhasReais[0] });
        var (l, erros) = PlanilhaImportacaoLeitor.Ler(Planilha(linhas));
        Assert.Empty(erros);
        Assert.Equal(2, l.Count);
    }

    [Fact]
    public void Planilha_PercentualJaEmPorcento_AcusaErroNaLinha()
    {
        var errada = (object[])LinhasReais[0].Clone();
        errada[26] = 18.0; // % ICMS em % em vez de fração
        var (l, erros) = PlanilhaImportacaoLeitor.Ler(Planilha(new[] { errada, LinhasReais[1] }));
        Assert.Single(l);
        var e = Assert.Single(erros);
        Assert.Equal(2, e.Linha);
        Assert.Contains("ICMS", e.Mensagem);
    }

    [Fact]
    public void Planilha_ColunasFaltando_Erro()
    {
        var (l, erros) = PlanilhaImportacaoLeitor.Ler(Planilha(LinhasReais, colunas: 20));
        Assert.Empty(l);
        Assert.Contains("28 colunas", Assert.Single(erros).Mensagem);
    }

    [Fact]
    public void Planilha_ArquivoInvalido_Erro()
    {
        var (l, erros) = PlanilhaImportacaoLeitor.Ler(new MemoryStream(new byte[] { 1, 2, 3 }));
        Assert.Empty(l);
        Assert.Contains(".xlsx", Assert.Single(erros).Mensagem);
    }

    // ---------------------------------------------------------------- motor (importação)

    [Fact]
    public void Importacao_RepassaValoresDaPlanilha_BateComNfAutorizada()
    {
        var r = MotorImportacao(LerReais());
        Assert.True(r.Importacao);
        var it = r.Itens[0];
        var icms = it.Tributos.Single(t => t.TipoTributo == "ICMS");
        Assert.Equal("00", icms.Cst);
        Assert.Equal(899.87m, icms.BaseCalculo);
        Assert.Equal(161.98m, icms.Valor);
        var ipi = it.Tributos.Single(t => t.TipoTributo == "IPI");
        Assert.Equal("00", ipi.Cst);
        Assert.Equal(631.92m, ipi.BaseCalculo);
        Assert.Equal(41.07m, ipi.Valor);
        Assert.Equal(11.44m, it.Tributos.Single(t => t.TipoTributo == "PIS").Valor);
        Assert.Equal(52.57m, it.Tributos.Single(t => t.TipoTributo == "COFINS").Valor);
        var ii = it.Tributos.Single(t => t.TipoTributo == "II");
        Assert.Equal(544.76m, ii.BaseCalculo);
        Assert.Equal(87.16m, ii.Valor);
        Assert.DoesNotContain(it.Tributos, t => t.TipoTributo is "CBS" or "IBS_UF"); // IBS/CBS na importação só em 2027

        Assert.Equal(631.92m, it.ValorProduto);                  // vProd = BASE IPI
        Assert.Equal(631.92m + 1390.43m, r.ValorProdutos);
        Assert.Equal(87.16m + 191.78m, r.ValorImportacao);
        Assert.Equal(899.87m + 1980.31m, r.ValorNota);           // vNF = Σ BASE ICMS (legado)
    }

    [Fact]
    public void Importacao_NaoMisturaComOutrosItens()
    {
        var l = LerReais();
        var e = new EntradaTributacao
        {
            Parametros = ParametrosTributarios.Resolver("P", 0m, null, new List<string>(), 2026),
            DataEmissao = new DateOnly(2026, 1, 5),
            Itens = new List<ItemTributacaoEntrada>
            {
                new() { Cfop = "3102", Quantidade = 1, Importacao = l[0].Valores },
                new() { Cfop = "3102", Quantidade = 1, PrecoUnitario = 10, CstIcms = "00", CstIpi = "50" }
            }
        };
        Assert.Throws<UnprocessableEntityException>(() => MotorTributario.Calcular(e));
    }

    [Fact]
    public void Importacao_GruposDiAdiIi_BatemComNfAutorizada()
    {
        var l = LerReais();
        var r = MotorImportacao(l);
        var imp = new NotaFiscalItemImportacao
        {
            NumeroDi = l[0].Valores.NumeroDi, Adicao = 1, SequencialAdicao = 1, CodigoFabricante = "006022240100", Afrmm = 0.14m
        };
        var di = NfeComercioExteriorRegras.MontarDi(1, imp, DiSantos());
        Assert.Equal("2600111408", di.nDI);
        Assert.Equal(new DateOnly(2026, 1, 6), di.dDI);
        Assert.Equal("PORTO DE SANTOS", di.xLocDesemb);
        Assert.Equal("SP", di.UFDesemb);
        Assert.Equal(1, di.tpViaTransp);
        Assert.Equal(0.14m, di.vAFRMM);
        Assert.Equal(1, di.tpIntermedio);
        Assert.Equal("006022240100", di.cExportador);
        var adi = Assert.Single(di.adi);
        Assert.Equal(1, adi.nAdicao);
        Assert.Equal(1, adi.nSeqAdic);

        var ii = NfeComercioExteriorRegras.MontarII(Gravados(r.Itens[0]))!;
        Assert.Equal(544.76m, ii.vBC);
        Assert.Equal(0.75m, ii.vDespAdu);
        Assert.Equal(87.16m, ii.vII);
        Assert.Equal(0m, ii.vIOF);

        var mapeado = NfeImpostoMapper.Mapear(1, Gravados(r.Itens[0]), simples: false).Imposto;
        Assert.Equal(899.87m, mapeado.ICMS.ICMS00!.vBC);
        Assert.Equal("00", mapeado.IPI!.IPITrib!.CST);
        Assert.Equal(544.76m, mapeado.PIS.PISAliq!.vBC);
    }

    [Fact]
    public void Importacao_DadosDaDiObrigatorios()
    {
        var imp = new NotaFiscalItemImportacao { NumeroDi = "1", Adicao = 1, SequencialAdicao = 1, CodigoFabricante = "X" };
        var semDatas = DiSantos(); semDatas.DataDi = null;
        Assert.Throws<BadRequestException>(() => NfeComercioExteriorRegras.MontarDi(1, imp, semDatas));
        var semVia = DiSantos(); semVia.ViaTransporte = null;
        Assert.Throws<BadRequestException>(() => NfeComercioExteriorRegras.MontarDi(1, imp, semVia));

        var encomenda = DiSantos(); encomenda.Intermediacao = 3;
        Assert.Throws<BadRequestException>(() => NfeComercioExteriorRegras.MontarDi(1, imp, encomenda));
        encomenda.CnpjAdquirente = "13.185.652/0001-90"; encomenda.UfAdquirente = "sp";
        var di = NfeComercioExteriorRegras.MontarDi(1, imp, encomenda);
        Assert.Equal("13185652000190", di.CNPJ);
        Assert.Equal("SP", di.UFTerceiro);

        var aereo = DiSantos(); aereo.ViaTransporte = 4;
        Assert.Null(NfeComercioExteriorRegras.MontarDi(1, imp, aereo).vAFRMM); // AFRMM só na via marítima
    }

    [Fact]
    public void Importacao_Json_DataDaDiNoFormatoDaNt()
    {
        var imp = new NotaFiscalItemImportacao { NumeroDi = "2600111408", Adicao = 1, SequencialAdicao = 2, CodigoFabricante = "X", Afrmm = 0.54m };
        var det = new Det { prod = new Prod { DI = new List<DI> { NfeComercioExteriorRegras.MontarDi(2, imp, DiSantos()) } } };
        var j = JsonDocument.Parse(JsonSerializer.Serialize(det, NotaFiscalService.JsonEnvioAcbr)).RootElement;
        var di = j.GetProperty("prod").GetProperty("DI")[0];
        Assert.Equal("2026-01-06", di.GetProperty("dDI").GetString());
        Assert.Equal(2, di.GetProperty("adi")[0].GetProperty("nSeqAdic").GetInt32());
        Assert.False(di.TryGetProperty("CNPJ", out _));
    }

    // ---------------------------------------------------------------- destinatário estrangeiro / exportação

    [Fact]
    public void DestinatarioExterior_ComoNfAutorizada()
    {
        var dest = new Dest { CNPJ = "123", IE = "456", indIEDest = 1, xNome = "SHANGHAI NAHUAN", enderDest = new Endereco { xLgr = "NO 2500 ZHENBEI ROAD", UF = "SP", cMun = "3550308", CEP = "01000000" } };
        NfeComercioExteriorRegras.AplicarDestinatarioExterior(dest, DiSantos());
        Assert.Null(dest.CNPJ);
        Assert.Null(dest.IE);
        Assert.Equal(9, dest.indIEDest);
        Assert.Equal("", dest.idEstrangeiro);
        Assert.Equal("9999999", dest.enderDest.cMun);
        Assert.Equal("EXTERIOR", dest.enderDest.xMun);
        Assert.Equal("EX", dest.enderDest.UF);
        Assert.Equal("1600", dest.enderDest.cPais);
        Assert.Equal("CHINA, REPUBLICA POPULAR", dest.enderDest.xPais);
        Assert.Null(dest.enderDest.CEP);
    }

    [Theory]
    [InlineData(null, "China")]
    [InlineData("1600", null)]
    [InlineData("1058", "Brasil")]
    public void DestinatarioExterior_PaisInvalido_Bloqueia(string? codigo, string? nome)
        => Assert.Throws<BadRequestException>(() =>
            NfeComercioExteriorRegras.AplicarDestinatarioExterior(new Dest(), new NotaFiscalComercioExterior { CodigoPais = codigo, NomePais = nome }));

    [Fact]
    public void Exporta_ComoNfAutorizada()
    {
        var e = NfeComercioExteriorRegras.MontarExporta(new NotaFiscalComercioExterior
        {
            UfEmbarque = "sp", LocalEmbarque = "Sao Paulo - Brazil", LocalDespacho = "Alexandria - Egito"
        });
        Assert.Equal("SP", e.UFSaidaPais);
        Assert.Equal("Sao Paulo - Brazil", e.xLocExporta);
        Assert.Equal("Alexandria - Egito", e.xLocDespacho);
        Assert.Throws<BadRequestException>(() => NfeComercioExteriorRegras.MontarExporta(new NotaFiscalComercioExterior { UfEmbarque = "SP" }));
    }

    [Fact]
    public void Exportacao_7101_RegraComoNfAutorizada()
    {
        // NFe ...180491... item 1: vProd 179,19; ICMS40 CST 41; IPINT 53; PIS/COFINS 99; IBS/CBS 410004 (corrigido).
        var r = MotorTributario.Calcular(new EntradaTributacao
        {
            Parametros = ParametrosTributarios.Resolver("P", 0m, null, new List<string>(), 2026),
            DataEmissao = new DateOnly(2026, 7, 3),
            NaturezaVenda = true,
            UfEmitente = "SP",
            Destinatario = new DestinatarioTributario { Uf = "EX", IndIeDest = 9 },
            Itens = new List<ItemTributacaoEntrada>
            {
                new() { Cfop = "7101", Quantidade = 150, PrecoUnitario = 1.1946m, CstIcms = "00", CstIpi = "50", PercentualIcms = 18, PercentualIpi = 6.5m }
            }
        });
        Assert.Equal(179.19m, r.Itens[0].ValorProduto);
        Assert.Equal(179.19m, r.ValorNota);
        var imp = NfeImpostoMapper.Mapear(1, Gravados(r.Itens[0]), simples: false).Imposto;
        Assert.Equal("41", imp.ICMS.ICMS40!.CST);
        Assert.Equal("53", imp.IPI!.IPINT!.CST);
        Assert.Equal("99", imp.PIS.PISOutr!.CST);
        Assert.Equal(0m, imp.PIS.PISOutr.vPIS);
        var ib = IbsCbsNfeMapper.MapearItem(Gravados(r.Itens[0]))!;
        Assert.Equal("410004", ib.cClassTrib);
        Assert.Null(ib.gIBSCBS);
    }

    [Fact]
    public void Exportacao_Simples_Csosn300()
    {
        var r = MotorTributario.Calcular(new EntradaTributacao
        {
            Parametros = ParametrosTributarios.Resolver("S", 3.8m, null, new List<string>(), 2026),
            DataEmissao = new DateOnly(2026, 7, 3),
            NaturezaVenda = true,
            Destinatario = new DestinatarioTributario { Uf = "EX", IndIeDest = 9 },
            Itens = new List<ItemTributacaoEntrada> { new() { Cfop = "7102", Quantidade = 1, PrecoUnitario = 100, CstIpi = "50" } }
        });
        var imp = NfeImpostoMapper.Mapear(1, Gravados(r.Itens[0]), simples: true).Imposto;
        Assert.Equal("300", imp.ICMS.ICMSSN102!.CSOSN);
    }

    // ---------------------------------------------------------------- cabeçalho / entrada / pagamento

    [Theory]
    [InlineData("7101", 1, 3)]
    [InlineData("3102", 0, 3)]
    public void TipoEDestino_Exterior(string cfop, int tpNF, int idDest)
        => Assert.Equal((tpNF, idDest), NfeCabecalhoRegras.TipoEDestino(new[] { cfop }, "SP", "SP"));

    [Theory]
    [InlineData("50", "00")]
    [InlineData("53", "03")]
    [InlineData("55", "05")]
    [InlineData("99", "49")]
    [InlineData("00", "00")]
    [InlineData("49", "49")]
    public void CstIpiEntrada(string saida, string entrada)
        => Assert.Equal(entrada, NfeComercioExteriorRegras.CstIpiEntrada(saida));

    [Theory]
    [InlineData("3102")]
    [InlineData("2101")]
    [InlineData("1949")]
    public void Entrada_SemPagamento_tPag90(string cfop)
    {
        var r = CobrancaNfeBuilder.Montar(new CobrancaNfeEntrada(1, new DateOnly(2026, 1, 5), 2880.18m, 0m, false, null, cfop, "E", "N", 1));
        Assert.Equal("90", Assert.Single(r.Pag.detPag).tPag);
        Assert.Null(r.Cobr);
    }
}
