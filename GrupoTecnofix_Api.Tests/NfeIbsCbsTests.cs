using System.Text.Json;
using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.BLL.Tributacao;
using GrupoTecnofix_Api.Dtos.Acbr;
using GrupoTecnofix_Api.Dtos.NotaFiscal;
using GrupoTecnofix_Api.Models;
using Xunit;

namespace GrupoTecnofix_Api.Tests;

/// <summary>
/// Etapa 4: IBS/CBS por CFOP (tabela IT 2025.002 v1.71), base da regra UB16-10, envio em 2026 no regime normal e
/// Simples Nacional a partir de 2027 (NT 2026.005: cAtivSN + gTribSN).
/// </summary>
public class NfeIbsCbsTests
{
    private const string Cnpj = "12.345.678/0001-99";
    private static readonly DateOnly D2026 = new(2026, 11, 30);
    private static readonly DateOnly D2027 = new(2027, 1, 15);
    private static readonly AliquotasSimplesInfo SimplesJan27 = new(0.5m, 2.0m);

    private static NotaFiscalPreviewResponseDto Motor(
        string regime, string cfop, decimal preco, decimal pIcms, decimal pIpi, bool venda = true,
        DateOnly? data = null, AliquotasSimplesInfo? simples = null, bool suframa = false, List<string>? avisos = null)
    {
        var d = data ?? D2026;
        var p = ParametrosTributarios.Resolver(regime, 3.8m, null, avisos ?? new List<string>(), d.Year, simples);
        return MotorTributario.Calcular(new EntradaTributacao
        {
            Parametros = p,
            DataEmissao = d,
            IdNaturezaOperacao = 10,
            NaturezaVenda = venda,
            UfEmitente = "SP",
            Destinatario = new DestinatarioTributario { Documento = Cnpj, Uf = "SP", Suframa = suframa },
            Itens = new List<ItemTributacaoEntrada>
            {
                new()
                {
                    OrigemItem = "MANUAL", IdProduto = 1, CodigoProduto = "X", Ncm = "73182900",
                    CstIcms = "00", CstIpi = "50", Cfop = cfop, Quantidade = 1m, PrecoUnitario = preco,
                    PercentualIcms = pIcms, PercentualIpi = pIpi
                }
            }
        });
    }

    private static List<NotaFiscalItemTributo> Gravados(NotaFiscalPreviewResponseDto r)
        => r.Itens[0].Tributos.Select(t => new NotaFiscalItemTributo
        {
            TipoTributo = t.TipoTributo, Cst = t.Cst, Csosn = t.Csosn, CclassTrib = t.CClassTrib,
            CodigoBeneficioFiscal = t.CodigoBeneficioFiscal, Observacao = t.Observacao,
            BaseCalculo = t.BaseCalculo, Aliquota = t.Aliquota, Valor = t.Valor
        }).ToList();

    private static NotaFiscalPreviewTributoDto? T(NotaFiscalPreviewResponseDto r, string tipo)
        => r.Itens[0].Tributos.SingleOrDefault(t => t.TipoTributo == tipo);

    private static Det Det(NotaFiscalPreviewResponseDto r, bool simples)
    {
        var ts = Gravados(r);
        var d = new Det
        {
            nItem = 1,
            prod = new Prod { vProd = r.Itens[0].ValorProduto, CFOP = r.Itens[0].Cfop ?? "" },
            imposto = NfeImpostoMapper.Mapear(1, ts, simples).Imposto
        };
        d.imposto.IBSCBS = IbsCbsNfeMapper.MapearItem(ts);
        if (simples && d.imposto.IBSCBS != null) d.prod.cAtivSN = IbsCbsNfeMapper.AtividadeSimples(ts);
        return d;
    }

    // ---------------------------------------------------------------- regime normal (2026)

    [Fact]
    public void Normal2026_5101_BaseExcluiIcmsPisCofins_E_CstIntegral()
    {
        // Item da NF real 5101 (...175681...): 222,00; ICMS 39,96; PIS 1,18; COFINS 5,46.
        // Base UB16-10 = 222,00 - 39,96 - 1,18 - 5,46 = 175,40 (o legado usava 222,00 cheio).
        var r = Motor("P", "5101", 222m, 18m, 6.5m);
        var cbs = T(r, "CBS")!;
        Assert.Equal("000", cbs.Cst);
        Assert.Equal("000001", cbs.CClassTrib);
        Assert.Equal(175.40m, cbs.BaseCalculo);
        Assert.Equal(1.58m, cbs.Valor);            // 0,9%
        Assert.Equal(0.18m, T(r, "IBS_UF")!.Valor); // 0,1%
        Assert.Equal(0m, T(r, "IBS_MUN")!.Valor);
        Assert.Equal(236.43m, r.ValorNota);          // 2026: IBS/CBS fora do total (igual à NF real)

        var d = Det(r, simples: false);
        Assert.Equal(175.40m, d.imposto.IBSCBS!.gIBSCBS!.vBC);
        Assert.Null(d.imposto.IBSCBS.gTribSN);
        Assert.Null(d.prod.cAtivSN);
    }

    [Theory]
    [InlineData("5911", false, "410", "410003")] // amostra grátis
    [InlineData("6911", false, "410", "410003")]
    [InlineData("5901", false, "410", "410999")] // remessa p/ industrialização
    [InlineData("5915", false, "410", "410999")] // conserto
    [InlineData("5916", false, "410", "410999")]
    [InlineData("5949", false, "410", "410999")]
    [InlineData("5202", false, "000", "000001")] // devolução espelha a origem tributada
    [InlineData("5102", true, "000", "000001")]
    [InlineData("6401", true, "000", "000001")]
    public void Classificacao_PorCfop(string cfop, bool venda, string cst, string cls)
    {
        var c = IbsCbsClassificacao.Obter(cfop, venda);
        Assert.Equal(cst, c.Cst);
        Assert.Equal(cls, c.CClassTrib);
    }

    [Fact]
    public void Classificacao_Exportacao7101()
        => Assert.Equal("410004", IbsCbsClassificacao.Obter("7101", true).CClassTrib);

    [Fact]
    public void NaoOnerosa_SemGrupoDeValores_ETotaisZerados()
    {
        var r = Motor("P", "5915", 1000m, 18m, 6.5m, venda: false);
        Assert.Equal(0m, T(r, "CBS")!.BaseCalculo);
        Assert.Equal(0m, T(r, "CBS")!.Valor);

        var d = Det(r, simples: false);
        Assert.Equal("410", d.imposto.IBSCBS!.CST);
        Assert.Equal("410999", d.imposto.IBSCBS.cClassTrib);
        Assert.Null(d.imposto.IBSCBS.gIBSCBS); // CST 410: ind_gIBSCBS = 0

        var tot = IbsCbsNfeMapper.MapearTotais(new[] { d })!;
        Assert.Equal(0m, tot.vBCIBSCBS);
        Assert.Equal(0m, tot.gIBS!.vIBS);
        Assert.Equal(0m, tot.gCBS!.vCBS);
    }

    [Fact]
    public void Suframa_SemIbsCbs()
    {
        var r = Motor("P", "6110", 700.80m, 7m, 6.5m, suframa: true);
        Assert.Null(T(r, "CBS"));
        Assert.Null(IbsCbsNfeMapper.MapearItem(Gravados(r)));
    }

    [Fact]
    public void Normal2027_SemAliquota_NaoCalcula()
    {
        var avisos = new List<string>();
        var r = Motor("P", "5101", 100m, 18m, 0m, data: D2027, avisos: avisos);
        Assert.Null(T(r, "CBS"));
        Assert.Contains(avisos, a => a.Contains("2027"));
    }

    // ---------------------------------------------------------------- vItem / vNFTot

    [Fact]
    public void ValorItem_SomaStIpiFrete_DeduzDesoneracao_E_IbsCbsSoA_Partir_De2027()
    {
        var d = new Det
        {
            prod = new Prod { vProd = 1000m, vDesc = 10m, vFrete = 20m, vSeg = 5m, vOutro = 3m },
            imposto = new Imposto
            {
                ICMS = new ICMS { ICMS10 = new ICMS10 { vICMSST = 50m } },
                IPI = new IPI { IPITrib = new IPITrib { CST = "50", vIPI = 65m } },
                IBSCBS = new IbsCbsItem
                {
                    CST = "000",
                    gIBSCBS = new IbsCbsItemGrupo { vIBS = 1m, gCBS = new GCbsItem { vCBS = 9m } }
                }
            }
        };
        Assert.Equal(1133.00m, IbsCbsNfeMapper.ValorItem(d, somaIbsCbs: false));
        Assert.Equal(1143.00m, IbsCbsNfeMapper.ValorItem(d, somaIbsCbs: true));

        var suframa = new Det
        {
            prod = new Prod { vProd = 700.80m },
            imposto = new Imposto { ICMS = new ICMS { ICMS40 = new ICMS40 { vICMSDeson = 49.06m, indDeduzDeson = 1 } } }
        };
        Assert.Equal(651.74m, IbsCbsNfeMapper.ValorItem(suframa, somaIbsCbs: false)); // = vNF da NF real 6110
    }

    // ---------------------------------------------------------------- Simples Nacional

    [Fact]
    public void Simples2026_SemIbsCbs()
    {
        var r = Motor("S", "5102", 744m, 0m, 0m);
        Assert.Null(T(r, "CBS_SN"));
        Assert.Null(T(r, "CBS"));
        Assert.Null(IbsCbsNfeMapper.MapearItem(Gravados(r)));
    }

    [Fact]
    public void Simples2027_Venda_GTribSN_ComAliquotaEfetiva_E_CAtivSN01()
    {
        // 744,00 (como a NF 5102 real da Tecnofix), alíquotas efetivas do mês: IBS 0,5%, CBS 2,0%.
        var r = Motor("S", "5102", 744m, 0m, 0m, data: D2027, simples: SimplesJan27);
        Assert.Null(T(r, "CBS"));
        Assert.Equal(14.88m, T(r, "CBS_SN")!.Valor);
        Assert.Equal(3.72m, T(r, "IBS_SN")!.Valor);
        Assert.Equal(744.00m, r.ValorNota); // gTribSN não compõe o total da nota

        var d = Det(r, simples: true);
        var ib = d.imposto.IBSCBS!;
        Assert.Equal("000", ib.CST);
        Assert.Equal("000001", ib.cClassTrib);
        Assert.Null(ib.gIBSCBS);
        Assert.Equal(0.5m, ib.gTribSN!.gIBSSN!.pIBSSN);
        Assert.Equal(3.72m, ib.gTribSN.gIBSSN.vIBSSN);
        Assert.Equal(2.0m, ib.gTribSN.gCBSSN.pCBSSN);
        Assert.Equal(14.88m, ib.gTribSN.gCBSSN.vCBSSN);
        Assert.Equal("01", d.prod.cAtivSN);

        var tot = IbsCbsNfeMapper.MapearTotais(new[] { d })!;
        Assert.Null(tot.gIBS);
        Assert.Null(tot.gCBS);
        Assert.Equal(3.72m, tot.gTribSN!.vIBSSN);
        Assert.Equal(14.88m, tot.gTribSN.vCBSSN);
        Assert.Equal(0m, tot.vBCIBSCBS);
        Assert.Equal(744.00m, IbsCbsNfeMapper.ValorItem(d, somaIbsCbs: true)); // gTribSN não soma no vItem
    }

    [Fact]
    public void Simples2027_Remessa_410_SemGTribSN_E_CAtivSN90()
    {
        var r = Motor("S", "5915", 952m, 0m, 0m, venda: false, data: D2027, simples: SimplesJan27);
        var d = Det(r, simples: true);
        Assert.Equal("410", d.imposto.IBSCBS!.CST);
        Assert.Equal("410999", d.imposto.IBSCBS.cClassTrib);
        Assert.Null(d.imposto.IBSCBS.gTribSN);
        Assert.Equal("90", d.prod.cAtivSN);
    }

    [Fact]
    public void Simples2027_SemAliquotasDoMes_NaoCalculaEAvisa()
    {
        var avisos = new List<string>();
        var r = Motor("S", "5102", 744m, 0m, 0m, data: D2027, avisos: avisos);
        Assert.Null(T(r, "CBS_SN"));
        Assert.Contains(avisos, a => a.Contains("simples-aliquotas"));
    }

    [Fact]
    public void Json_SimplesComNomesDaNt()
    {
        var r = Motor("S", "5102", 744m, 0m, 0m, data: D2027, simples: SimplesJan27);
        var d = Det(r, simples: true);
        var j = JsonDocument.Parse(JsonSerializer.Serialize(d, NotaFiscalService.JsonEnvioAcbr)).RootElement;

        Assert.Equal("01", j.GetProperty("prod").GetProperty("cAtivSN").GetString());
        var ib = j.GetProperty("imposto").GetProperty("IBSCBS");
        Assert.False(ib.TryGetProperty("gIBSCBS", out _));
        var sn = ib.GetProperty("gTribSN");
        Assert.Equal(3.72m, sn.GetProperty("gIBSSN").GetProperty("vIBSSN").GetDecimal());
        Assert.Equal(2.0m, sn.GetProperty("gCBSSN").GetProperty("pCBSSN").GetDecimal());

        var tot = JsonDocument.Parse(JsonSerializer.Serialize(IbsCbsNfeMapper.MapearTotais(new[] { d }), NotaFiscalService.JsonEnvioAcbr)).RootElement;
        Assert.Equal(14.88m, tot.GetProperty("gTribSN").GetProperty("vCBSSN").GetDecimal());
        Assert.False(tot.TryGetProperty("gIBS", out _));
    }
}
