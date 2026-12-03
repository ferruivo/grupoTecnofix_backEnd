using System.Text.Json;
using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.BLL.Tributacao;
using GrupoTecnofix_Api.Dtos.Acbr;
using GrupoTecnofix_Api.Dtos.NotaFiscal;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Xunit;

namespace GrupoTecnofix_Api.Tests;

/// <summary>
/// Envio para a ACBr API: motor (cálculo) -> NfeImpostoMapper (grupos ACBr) -> JSON.
/// Os casos "Real" reproduzem itens de NF-e AUTORIZADAS em 2026 pelo sistema legado (Xmls/), e o resultado
/// tem de bater com o que a SEFAZ aceitou.
/// </summary>
public class NfeEnvioAcbrTests
{
    private const string Cnpj = "55.979.736/0001-45";

    // ---------------------------------------------------------------- helpers

    private static NotaFiscalPreviewResponseDto Motor(
        string regime, string cfop, decimal qtd, decimal preco, decimal pIcms, decimal pIpi,
        decimal credSn = 0m, string cstIpi = "50", string? doc = Cnpj, bool suframa = false, bool venda = true, int natureza = 10)
    {
        var p = ParametrosTributarios.Resolver(regime, credSn, null, new List<string>(), 2026);
        return MotorTributario.Calcular(new EntradaTributacao
        {
            Parametros = p,
            DataEmissao = new DateOnly(2026, 11, 30),
            IdNaturezaOperacao = natureza,
            NaturezaVenda = venda,
            Destinatario = new DestinatarioTributario { Documento = doc, Uf = "SP", Suframa = suframa },
            Itens = new List<ItemTributacaoEntrada>
            {
                new()
                {
                    OrigemItem = "MANUAL", IdProduto = 1, CodigoProduto = "00.501.015.03.00", Ncm = "73182900",
                    CstIcms = "00", CstIpi = cstIpi, Cfop = cfop, Quantidade = qtd, PrecoUnitario = preco,
                    PercentualIcms = pIcms, PercentualIpi = pIpi
                }
            }
        });
    }

    /// <summary>Mesma conversão de NotaFiscalService.AplicarTributosDoPreviewAsync (preview -> NotaFiscalItemTributo).</summary>
    private static List<NotaFiscalItemTributo> Gravados(NotaFiscalPreviewResponseDto r, int item = 0)
        => r.Itens[item].Tributos.Select(t => new NotaFiscalItemTributo
        {
            TipoTributo = t.TipoTributo, Cst = t.Cst, Csosn = t.Csosn, CclassTrib = t.CClassTrib,
            CodigoBeneficioFiscal = t.CodigoBeneficioFiscal, Observacao = t.Observacao,
            BaseCalculo = t.BaseCalculo, Aliquota = t.Aliquota, Valor = t.Valor
        }).ToList();

    private static JsonElement Json(object o)
        => JsonDocument.Parse(JsonSerializer.Serialize(o, NotaFiscalService.JsonEnvioAcbr)).RootElement;

    private static NotaFiscalItemTributo Trib(string tipo, string? cst = null, string? csosn = null,
        decimal bc = 0, decimal aliq = 0, decimal valor = 0, string? obs = null)
        => new() { TipoTributo = tipo, Cst = cst, Csosn = csosn, BaseCalculo = bc, Aliquota = aliq, Valor = valor, Observacao = obs };

    // ---------------------------------------------------------------- casos reais (legado autorizado)

    [Fact]
    public void Real_Fixadores_5101_Presumido_BateComNfAutorizada()
    {
        // NFe35260413185652000190550010000175681000176674, item 1: 3000 x 0,074 = 222,00; ICMS 18%; IPI 6,5%.
        var r = Motor("P", "5101", 3000m, 0.074m, 18m, 6.5m);
        var imp = NfeImpostoMapper.Mapear(1, Gravados(r), simples: false).Imposto;

        Assert.NotNull(imp.ICMS.ICMS00);
        Assert.Null(imp.ICMS.ICMSSN102);
        Assert.Equal("00", imp.ICMS.ICMS00!.CST);
        Assert.Equal(222.00m, imp.ICMS.ICMS00.vBC);
        Assert.Equal(18m, imp.ICMS.ICMS00.pICMS);
        Assert.Equal(39.96m, imp.ICMS.ICMS00.vICMS);

        Assert.Equal("50", imp.IPI!.IPITrib!.CST);
        Assert.Equal("999", imp.IPI.cEnq);
        Assert.Equal(222.00m, imp.IPI.IPITrib.vBC);
        Assert.Equal(14.43m, imp.IPI.IPITrib.vIPI);

        Assert.Equal("01", imp.PIS.PISAliq!.CST);
        Assert.Equal(182.04m, imp.PIS.PISAliq.vBC);
        Assert.Equal(1.18m, imp.PIS.PISAliq.vPIS);
        Assert.Equal(182.04m, imp.COFINS.COFINSAliq!.vBC);
        Assert.Equal(5.46m, imp.COFINS.COFINSAliq.vCOFINS);

        var tot = new ICMSTot();
        NfeImpostoMapper.PreencherTotais(tot, new[] { new Det { imposto = imp } });
        Assert.Equal(222.00m, tot.vBC);
        Assert.Equal(39.96m, tot.vICMS);
        Assert.Equal(1.18m, tot.vPIS);
        Assert.Equal(5.46m, tot.vCOFINS);
    }

    [Fact]
    public void Real_Fixadores_6101_Interestadual7_BateComNfAutorizada()
    {
        // NFe35260413185652000190550010000175691000176680 (DF), item 1: 50 x 0,12 = 6,00; ICMS 7%; IPI 6,5%.
        var r = Motor("P", "6101", 50m, 0.12m, 7m, 6.5m);
        var imp = NfeImpostoMapper.Mapear(1, Gravados(r), simples: false).Imposto;

        Assert.Equal(0.42m, imp.ICMS.ICMS00!.vICMS);
        Assert.Equal(0.39m, imp.IPI!.IPITrib!.vIPI);
        Assert.Equal(5.58m, imp.PIS.PISAliq!.vBC);
        Assert.Equal(0.04m, imp.PIS.PISAliq.vPIS);
        Assert.Equal(0.17m, imp.COFINS.COFINSAliq!.vCOFINS);
        Assert.Equal((1, 2), NfeCabecalhoRegras.TipoEDestino(new[] { "6101" }, "SP", "DF"));
    }

    [Fact]
    public void Real_Tecnofix_5102_Simples_Csosn101ComCredito()
    {
        // NFe35260405803613000180550010000131121000132117: 2400 x 0,31 = 744,00; pCredSN 3,80 => vCredICMSSN 28,27.
        var r = Motor("S", "5102", 2400m, 0.31m, 0m, 0m, credSn: 3.8m);
        var imp = NfeImpostoMapper.Mapear(1, Gravados(r), simples: true).Imposto;

        Assert.Null(imp.ICMS.ICMS00);
        Assert.Equal("101", imp.ICMS.ICMSSN101!.CSOSN);
        Assert.Equal(3.8m, imp.ICMS.ICMSSN101.pCredSN);
        Assert.Equal(28.27m, imp.ICMS.ICMSSN101.vCredICMSSN);

        // Simples: motor não calcula PIS/COFINS; o grupo obrigatório vai como "outras" zerado.
        Assert.Equal("99", imp.PIS.PISOutr!.CST);
        Assert.Equal(0m, imp.PIS.PISOutr.vPIS);
        Assert.Equal("99", imp.COFINS.COFINSOutr!.CST);

        var tot = new ICMSTot();
        NfeImpostoMapper.PreencherTotais(tot, new[] { new Det { imposto = imp } });
        Assert.Equal(0m, tot.vBC);   // CSOSN 101 não destaca ICMS: total tem de ser zero (rejeição se divergir)
        Assert.Equal(0m, tot.vICMS);

        var txt = NfeCabecalhoRegras.TextoSimples(true, 3.8m, 28.27m)!;
        Assert.Contains("SIMPLES NACIONAL", txt);
        Assert.Contains("R$ 28,27", txt);
        Assert.Contains("3,80%", txt);
    }

    [Fact]
    public void Simples_ConsumidorCpf_Csosn102()
    {
        var r = Motor("S", "5102", 1m, 100m, 0m, 0m, credSn: 3.8m, doc: "123.456.789-09");
        var imp = NfeImpostoMapper.Mapear(1, Gravados(r), simples: true).Imposto;
        Assert.Equal("102", imp.ICMS.ICMSSN102!.CSOSN);
        Assert.Null(imp.ICMS.ICMSSN101);
    }

    [Fact]
    public void Simples_Devolucao5202_Csosn900ComDestaque()
    {
        var r = Motor("S", "5202", 10m, 10m, 18m, 0m, natureza: 1, venda: false);
        var imp = NfeImpostoMapper.Mapear(1, Gravados(r), simples: true).Imposto;
        Assert.Equal(100m, imp.ICMS.ICMSSN900!.vBC);
        Assert.Equal(18m, imp.ICMS.ICMSSN900.vICMS);
    }

    [Fact]
    public void Normal_5901_RemessaIndustrializacao_Icms50Suspenso_PisCofins99()
    {
        var r = Motor("P", "5901", 10m, 10m, 18m, 0m, venda: false);
        var imp = NfeImpostoMapper.Mapear(1, Gravados(r), simples: false).Imposto;
        Assert.Equal("50", imp.ICMS.ICMS40!.CST);
        Assert.Null(imp.ICMS.ICMS40.vICMSDeson);
        Assert.Equal("99", imp.PIS.PISOutr!.CST);
        Assert.Equal("99", imp.COFINS.COFINSOutr!.CST);
    }

    [Fact]
    public void Normal_5949_OutrasSaidas_Icms90Zerado()
    {
        var r = Motor("P", "5949", 10m, 10m, 18m, 0m, venda: false);
        var imp = NfeImpostoMapper.Mapear(1, Gravados(r), simples: false).Imposto;
        Assert.Equal("90", imp.ICMS.ICMS90!.CST);
        Assert.Equal(0m, imp.ICMS.ICMS90.vBC);
        Assert.Equal(0m, imp.ICMS.ICMS90.vICMS);
    }

    [Fact]
    public void Suframa_Icms40ComDesoneracao_Ipi55Nt_PisCofins09()
    {
        // NFe35260713185652000190550010000180441000181437: vProd 700,80 => vICMSDeson 49,06, motDesICMS 7, cBenef SP010840.
        var r = Motor("P", "6110", 1m, 700.80m, 7m, 6.5m, suframa: true);
        var res = NfeImpostoMapper.Mapear(1, Gravados(r), simples: false);
        var g = res.Imposto.ICMS.ICMS40!;
        Assert.Equal("40", g.CST);
        Assert.Equal(49.06m, g.vICMSDeson);
        Assert.Equal(7, g.motDesICMS);
        Assert.Equal(1, g.indDeduzDeson);
        Assert.Equal("SP010840", res.CodigoBeneficio);
        Assert.Equal("55", res.Imposto.IPI!.IPINT!.CST);
        Assert.Equal("109", res.Imposto.IPI.cEnq);
        Assert.Equal("09", res.Imposto.PIS.PISNT!.CST);

        var tot = new ICMSTot();
        NfeImpostoMapper.PreencherTotais(tot, new[] { new Det { imposto = res.Imposto } });
        Assert.Equal(49.06m, tot.vICMSDeson);
    }

    // ---------------------------------------------------------------- bloqueios antes da SEFAZ

    [Fact]
    public void CstNaoSuportado_BloqueiaComMensagemDoItem()
    {
        var ts = new List<NotaFiscalItemTributo>
        {
            Trib("ICMS", cst: "60"), Trib("PIS", cst: "01"), Trib("COFINS", cst: "01")
        };
        var ex = Assert.Throws<BadRequestException>(() => NfeImpostoMapper.Mapear(3, ts, simples: false));
        Assert.StartsWith("Item 3:", ex.Message);
        Assert.Contains("60", ex.Message);
    }

    [Fact]
    public void Cst10_SemIcmsStCalculado_Bloqueia()
    {
        var ts = new List<NotaFiscalItemTributo> { Trib("ICMS", cst: "10"), Trib("PIS", cst: "01"), Trib("COFINS", cst: "01") };
        Assert.Throws<BadRequestException>(() => NfeImpostoMapper.Mapear(1, ts, simples: false));
    }

    [Fact]
    public void RegimeNormalSemPis_Bloqueia()
    {
        var ts = new List<NotaFiscalItemTributo> { Trib("ICMS", cst: "00", bc: 10, aliq: 18, valor: 1.8m) };
        Assert.Throws<BadRequestException>(() => NfeImpostoMapper.Mapear(1, ts, simples: false));
    }

    [Fact]
    public void IpiNaoTributadoComValor_Bloqueia()
    {
        var ts = new List<NotaFiscalItemTributo>
        {
            Trib("ICMS", cst: "00"), Trib("IPI", cst: "53", valor: 1m), Trib("PIS", cst: "01"), Trib("COFINS", cst: "01")
        };
        Assert.Throws<BadRequestException>(() => NfeImpostoMapper.Mapear(1, ts, simples: false));
    }

    // ---------------------------------------------------------------- cabeçalho

    [Theory]
    [InlineData("S", 1)]
    [InlineData("P", 3)]
    [InlineData("R", 3)]
    [InlineData("N", 3)]
    [InlineData(" s ", 1)]
    public void Crt_PeloCadastroDaEmpresa(string regime, int crt)
        => Assert.Equal(crt, NfeCabecalhoRegras.Crt(regime));

    [Fact]
    public void Crt_RegimeInvalido_Bloqueia()
        => Assert.Throws<BadRequestException>(() => NfeCabecalhoRegras.Crt("1"));

    [Theory]
    [InlineData("5101", "SP", 1, 1)]
    [InlineData("5102", "SP", 1, 1)]
    [InlineData("6102", "MG", 1, 2)]
    [InlineData("5202", "SP", 1, 1)]
    [InlineData("6911", "RJ", 1, 2)]
    [InlineData("2101", "PR", 0, 2)]
    [InlineData("1202", "SP", 0, 1)]
    public void TipoEDestino_PeloCfop(string cfop, string ufDest, int tpNF, int idDest)
        => Assert.Equal((tpNF, idDest), NfeCabecalhoRegras.TipoEDestino(new[] { cfop }, "SP", ufDest));

    [Theory]
    [InlineData("5101", "MG")] // interno para outra UF
    [InlineData("6101", "SP")] // interestadual para a mesma UF
    [InlineData("7101", "EX")] // exterior: ainda não suportado
    [InlineData("3102", "EX")]
    public void TipoEDestino_Incoerente_Bloqueia(string cfop, string ufDest)
        => Assert.Throws<BadRequestException>(() => NfeCabecalhoRegras.TipoEDestino(new[] { cfop }, "SP", ufDest));

    [Fact]
    public void TipoEDestino_CfopsDeGruposDiferentes_Bloqueia()
        => Assert.Throws<BadRequestException>(() => NfeCabecalhoRegras.TipoEDestino(new[] { "5101", "6101" }, "SP", "SP"));

    [Theory]
    [InlineData(null, 9)]
    [InlineData("", 9)]
    [InlineData("0", 0)]
    [InlineData("1", 1)]
    [InlineData("9", 9)]
    [InlineData("CIF", 0)]
    [InlineData("FOB", 1)]
    public void ModalidadeFrete(string? tipo, int esperado)
        => Assert.Equal(esperado, NfeCabecalhoRegras.ModalidadeFrete(tipo));

    [Fact]
    public void InformacoesComplementares_JuntaPartesELimita5000()
    {
        Assert.Null(NfeCabecalhoRegras.InformacoesComplementares(null, " ", ""));
        Assert.Equal("A | B", NfeCabecalhoRegras.InformacoesComplementares("A", null, " B "));
        Assert.Equal(5000, NfeCabecalhoRegras.InformacoesComplementares(new string('x', 6000))!.Length);
        Assert.Null(NfeCabecalhoRegras.TextoSimples(false, 3.8m, 10m));
    }

    // ---------------------------------------------------------------- JSON enviado

    [Fact]
    public void Json_NomesExatosDaAcbr_ESoUmGrupoPorImposto()
    {
        var r = Motor("P", "5101", 3000m, 0.074m, 18m, 6.5m);
        var det = new Det
        {
            nItem = 1,
            prod = new Prod { cProd = "00.501.015.03.00", CFOP = "5101", vFrete = null, xPed = "85282" },
            imposto = NfeImpostoMapper.Mapear(1, Gravados(r), simples: false).Imposto
        };
        var j = Json(det);
        var icms = j.GetProperty("imposto").GetProperty("ICMS");

        Assert.True(icms.TryGetProperty("ICMS00", out var g00));
        Assert.Single(icms.EnumerateObject());                       // nenhum ICMSSN102 "fantasma"
        Assert.Equal(39.96m, g00.GetProperty("vICMS").GetDecimal());
        Assert.Equal(3, g00.GetProperty("modBC").GetInt32());
        Assert.True(j.GetProperty("imposto").GetProperty("PIS").TryGetProperty("PISAliq", out _));
        Assert.Single(j.GetProperty("imposto").GetProperty("PIS").EnumerateObject());
        Assert.True(j.GetProperty("imposto").GetProperty("IPI").TryGetProperty("IPITrib", out _));
        Assert.False(j.GetProperty("imposto").GetProperty("IPI").TryGetProperty("IPINT", out _));
        Assert.False(j.GetProperty("prod").TryGetProperty("vFrete", out _)); // zero/nulo não é enviado
        Assert.Equal("85282", j.GetProperty("prod").GetProperty("xPed").GetString());
        Assert.False(j.TryGetProperty("infAdProd", out _));
    }

    [Fact]
    public void Json_EmitenteComNomesDoXml()
    {
        var j = Json(new EmitirNfeRequestLocal { InfNFe = { Emit = { CNPJ = "13185652000190", CRT = 3 } } });
        var emit = j.GetProperty("infNFe").GetProperty("emit");
        Assert.Equal("13185652000190", emit.GetProperty("CNPJ").GetString()); // sem camelCase ("cnpj")
        Assert.Equal(3, emit.GetProperty("CRT").GetInt32());
        Assert.False(j.GetProperty("infNFe").TryGetProperty("infAdic", out _));
        Assert.False(j.GetProperty("infNFe").TryGetProperty("cobr", out _));
    }
}
