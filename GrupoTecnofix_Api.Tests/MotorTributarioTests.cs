using GrupoTecnofix_Api.BLL.Tributacao;
using GrupoTecnofix_Api.Dtos.NotaFiscal;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using GrupoTecnofix_Api.Utils.Tributacao;
using Xunit;

namespace GrupoTecnofix_Api.Tests;

/// <summary>
/// Casos de validação do motor de tributação (item: 4 un x R$ 88 = 352,00; CFOP 5101; ICMS 18%; IPI 5%; SP; venda).
/// </summary>
public class MotorTributarioTests
{
    private const string Cnpj = "12.345.678/0001-99";
    private const string Cpf = "123.456.789-09";
    private static readonly DateOnly Emissao2026 = new(2026, 11, 30);

    private static ParametrosTributarios Params(
        RegimeTributario regime, bool exclui = true, decimal credSn = 0m, IEnumerable<ExcecaoProdutoInfo>? exc = null)
    {
        var codigoRegime = regime switch { RegimeTributario.Simples => "S", RegimeTributario.Real => "R", _ => "P" };
        var p = ParametrosTributarios.Resolver(codigoRegime, credSn, exc, new List<string>(), 2026);
        if (exclui) return p;
        // A exclusão do ICMS é regra fixa no código; o teste força false só para cobrir o ramo alternativo do motor.
        return new ParametrosTributarios
        {
            Regime = p.Regime, AliquotaPis = p.AliquotaPis, AliquotaCofins = p.AliquotaCofins, PisCofinsExcluiIcmsBase = false,
            AliquotaCreditoSn = p.AliquotaCreditoSn, AliquotaIbsUf = p.AliquotaIbsUf, AliquotaIbsMun = p.AliquotaIbsMun,
            AliquotaCbs = p.AliquotaCbs, AnoReferencia = p.AnoReferencia, Excecoes = p.Excecoes
        };
    }

    private static ItemTributacaoEntrada Item(string cfop = "5101", string codigo = "00.000.000.00.00", string ncm = "73181500") => new()
    {
        OrigemItem = "MANUAL", IdProduto = 1, CodigoProduto = codigo, DescricaoProduto = "Parafuso", Ncm = ncm,
        CstIcms = "00", CstIpi = "50", Cfop = cfop,
        Quantidade = 4m, PrecoUnitario = 88m, PercentualIcms = 18m, PercentualIpi = 5m
    };

    private static NotaFiscalPreviewResponseDto Calc(
        ParametrosTributarios p,
        bool ipiBc = false, bool suframa = false, bool st = false, string? doc = Cnpj, bool venda = true,
        string cfop = "5101", int natureza = 10, IReadOnlyList<MvaInfo>? mvas = null,
        decimal frete = 0m, Action<List<ItemTributacaoEntrada>>? itensExtra = null, DateOnly? data = null)
    {
        var itens = new List<ItemTributacaoEntrada> { Item(cfop) };
        itensExtra?.Invoke(itens);
        return MotorTributario.Calcular(new EntradaTributacao
        {
            Parametros = p,
            DataEmissao = data ?? Emissao2026,
            IdNaturezaOperacao = natureza,
            NaturezaVenda = venda,
            Destinatario = new DestinatarioTributario { Documento = doc, Uf = "SP", IpiBaseIcms = ipiBc, Suframa = suframa, CalculaSt = st },
            Mvas = mvas ?? Array.Empty<MvaInfo>(),
            ValorFrete = frete,
            Itens = itens
        });
    }

    private static NotaFiscalPreviewTributoDto T(NotaFiscalPreviewResponseDto r, string tipo, int item = 0)
        => r.Itens[item].Tributos.Single(t => t.TipoTributo == tipo);

    [Fact]
    public void CasoA_Presumido_IpiBcNao()
    {
        var r = Calc(Params(RegimeTributario.Presumido));

        Assert.Equal(352.00m, r.ValorProdutos);
        Assert.Equal(352.00m, T(r, "ICMS").BaseCalculo);
        Assert.Equal(63.36m, T(r, "ICMS").Valor);
        Assert.Equal(17.60m, T(r, "IPI").Valor);
        Assert.Equal(288.64m, T(r, "PIS").BaseCalculo);
        Assert.Equal(1.88m, T(r, "PIS").Valor);
        Assert.Equal(288.64m, T(r, "COFINS").BaseCalculo);
        Assert.Equal(8.66m, T(r, "COFINS").Valor);
        Assert.Equal("01", T(r, "PIS").Cst);
        // Base IBS/CBS (NT 2025.002 UB16-10) = 352 - ICMS 63,36 - PIS 1,88 - COFINS 8,66 = 278,10 (IPI fora).
        Assert.Equal(278.10m, T(r, "CBS").BaseCalculo);
        Assert.Equal(0.28m, T(r, "IBS_UF").Valor);
        Assert.Equal(2.50m, T(r, "CBS").Valor);
        Assert.Equal("000001", T(r, "CBS").CClassTrib);
        Assert.Equal(369.60m, r.ValorNota);
        Assert.Equal(63.36m, r.ValorIcms);
        Assert.Equal("PRESUMIDO", r.RegimeTributario);
    }

    [Fact]
    public void CasoB_Presumido_IpiBcSim()
    {
        var r = Calc(Params(RegimeTributario.Presumido), ipiBc: true);

        Assert.Equal(369.60m, T(r, "ICMS").BaseCalculo);
        Assert.Equal(66.53m, T(r, "ICMS").Valor);
        Assert.Equal(17.60m, T(r, "IPI").Valor);
        Assert.Equal(285.47m, T(r, "PIS").BaseCalculo);
        Assert.Equal(1.86m, T(r, "PIS").Valor);
        Assert.Equal(8.56m, T(r, "COFINS").Valor);
        Assert.Equal(369.60m, r.ValorNota);
    }

    [Fact]
    public void CasoC_Real_IpiBcNao()
    {
        var r = Calc(Params(RegimeTributario.Real));

        Assert.Equal(288.64m, T(r, "PIS").BaseCalculo);
        Assert.Equal(4.76m, T(r, "PIS").Valor);
        Assert.Equal(21.94m, T(r, "COFINS").Valor);
        Assert.Equal(63.36m, T(r, "ICMS").Valor);
        Assert.Equal(369.60m, r.ValorNota);
        Assert.Equal("REAL", r.RegimeTributario);
    }

    [Fact]
    public void CasoD_Simples_Cnpj_Csosn101()
    {
        var r = Calc(Params(RegimeTributario.Simples, credSn: 2.00m));

        var icms = T(r, "ICMS");
        Assert.Equal("101", icms.Csosn);
        Assert.Null(icms.Cst);
        Assert.Equal(0m, icms.BaseCalculo);
        Assert.Equal(0m, icms.Valor);
        Assert.Equal(7.04m, T(r, "ICMS_CRED_SN").Valor);
        Assert.Equal(2.00m, T(r, "ICMS_CRED_SN").Aliquota);
        Assert.DoesNotContain(r.Itens[0].Tributos, t => t.TipoTributo is "PIS" or "COFINS");
        Assert.Equal(17.60m, T(r, "IPI").Valor);
        Assert.Equal(0m, r.BaseIcms);
        Assert.Equal(0m, r.ValorIcms);
        Assert.Equal(369.60m, r.ValorNota);
        Assert.Contains(r.Avisos, a => a.Contains("Simples"));
    }

    [Fact]
    public void Simples_Cpf_Csosn102()
    {
        var r = Calc(Params(RegimeTributario.Simples, credSn: 2.00m), doc: Cpf);

        Assert.Equal("102", T(r, "ICMS").Csosn);
        Assert.DoesNotContain(r.Itens[0].Tributos, t => t.TipoTributo == "ICMS_CRED_SN");
        Assert.Equal(369.60m, r.ValorNota);
    }

    [Fact]
    public void Simples_Cfop5202_Csosn900_ComBaseEValor()
    {
        var r = Calc(Params(RegimeTributario.Simples), cfop: "5202", natureza: 1);

        var icms = T(r, "ICMS");
        Assert.Equal("900", icms.Csosn);
        Assert.Equal(352.00m, icms.BaseCalculo);
        Assert.Equal(63.36m, icms.Valor);
        // natureza 1 mantém vBC/vICMS no total
        Assert.Equal(63.36m, r.ValorIcms);
    }

    [Fact]
    public void CasoE_Cfop6923_TudoZerado()
    {
        var r = Calc(Params(RegimeTributario.Presumido), cfop: "6923");

        var icms = T(r, "ICMS");
        Assert.Equal("90", icms.Cst);
        Assert.Equal(0m, icms.BaseCalculo);
        Assert.Equal(0m, icms.Valor);
        var ipi = T(r, "IPI");
        Assert.Equal("99", ipi.Cst);
        Assert.Equal(0m, ipi.Valor);
        Assert.Equal("99", T(r, "PIS").Cst);
        Assert.Equal(0m, T(r, "PIS").Valor);
        Assert.Equal("99", T(r, "COFINS").Cst);
        Assert.Equal(0m, T(r, "COFINS").Valor);
        Assert.Equal(352.00m, r.ValorNota);
    }

    [Fact]
    public void CasoF_IcmsSt_Mva40()
    {
        var mvas = new[] { new MvaInfo("SP", "7318.15.00", 40m, 18m, 12m) };
        var r = Calc(Params(RegimeTributario.Presumido), st: true, mvas: mvas);

        // Base ST = (352 + IPI 17,60) x 1,40 = 517,44. ST = 517,44 x 18% - ICMS próprio 63,36 = 29,78
        // (Conv. ICMS 142/18). O legado deduzia 352 x 12% (coluna "interestadual" da tabela) = 50,90, o que só
        // coincide com a lei quando a alíquota própria é a da tabela, como nas NF reais 5401/6401.
        var st = T(r, "ICMS_ST");
        Assert.Equal(517.44m, st.BaseCalculo);
        Assert.Equal(29.78m, st.Valor);
        Assert.Equal("10", T(r, "ICMS").Cst);
        Assert.Equal(517.44m, r.BaseIcmsSt);
        Assert.Equal(29.78m, r.ValorIcmsSt);
        Assert.Equal(399.38m, r.ValorNota);
    }

    [Fact]
    public void St_SemMva_GeraAvisoENaoCalcula()
    {
        var r = Calc(Params(RegimeTributario.Presumido), st: true);

        Assert.Equal(0m, r.ValorIcmsSt);
        Assert.Contains(r.Avisos, a => a.Contains("MVA"));
        Assert.Equal(369.60m, r.ValorNota);
    }

    [Fact]
    public void Suframa_Cst40_Desoneracao7_PisCofins09()
    {
        var r = Calc(Params(RegimeTributario.Presumido), suframa: true);

        var icms = T(r, "ICMS");
        Assert.Equal("40", icms.Cst);
        Assert.Equal("SP010840", icms.CodigoBeneficioFiscal);
        Assert.Equal(24.64m, r.Itens[0].ValorDesoneracaoIcms);
        Assert.Contains("vICMSDeson=24.64", icms.Observacao);
        Assert.Equal(0m, T(r, "IPI").Valor);
        Assert.Equal("55", T(r, "IPI").Cst);
        Assert.Equal("09", T(r, "PIS").Cst);
        Assert.Equal(0m, T(r, "PIS").Valor);
        // vNF deduz a desoneracao (opcao A): 352,00 - 24,64.
        Assert.Equal(24.64m, r.ValorDesoneracaoIcms);
        Assert.Equal(327.36m, r.ValorNota);
        Assert.DoesNotContain(r.Avisos, a => a.Contains("não deduz"));
    }

    [Fact]
    public void ExcecaoProduto_PisCofinsCst09Zerado()
    {
        var exc = new[] { new ExcecaoProdutoInfo("00.701.022.34.20", "09", "09") };
        var r = MotorTributario.Calcular(new EntradaTributacao
        {
            Parametros = Params(RegimeTributario.Presumido, exc: exc),
            DataEmissao = Emissao2026,
            Destinatario = new DestinatarioTributario { Documento = Cnpj, Uf = "SP" },
            Itens = new[] { Item(codigo: "00.701.022.34.20") }
        });

        Assert.Equal("09", T(r, "PIS").Cst);
        Assert.Equal(0m, T(r, "PIS").BaseCalculo);
        Assert.Equal(0m, T(r, "COFINS").Valor);
    }

    [Fact]
    public void NaturezaNaoVenda_PisCofins99Zerado()
    {
        var r = Calc(Params(RegimeTributario.Presumido), venda: false);

        Assert.Equal("99", T(r, "PIS").Cst);
        Assert.Equal(0m, T(r, "COFINS").Valor);
    }

    [Fact]
    public void PisCofins_SemExclusaoDoIcms_UsaValorDoItem()
    {
        var r = Calc(Params(RegimeTributario.Presumido, exclui: false));

        Assert.Equal(352.00m, T(r, "PIS").BaseCalculo);
        Assert.Equal(2.29m, T(r, "PIS").Valor);
    }

    [Theory]
    [InlineData("5949")]
    [InlineData("6949")]
    [InlineData("5901")]
    public void CfopsSemIcms_ZeramBaseEValor(string cfop)
    {
        var r = Calc(Params(RegimeTributario.Presumido), cfop: cfop);

        Assert.Equal(0m, T(r, "ICMS").BaseCalculo);
        Assert.Equal(0m, T(r, "ICMS").Valor);
        Assert.Equal(cfop == "5901" ? "50" : "90", T(r, "ICMS").Cst);
        Assert.Equal(0m, r.ValorIcms);
    }

    [Fact]
    public void FreteDoCabecalho_RateadoProporcionalmenteEEntraNaBaseDoIcms()
    {
        var r = Calc(Params(RegimeTributario.Presumido), frete: 30m, itensExtra: itens =>
        {
            // segundo item: 2 x 88 = 176 (pesos 352 : 176 => frete 20 : 10)
            var i2 = Item();
            itens.Add(new ItemTributacaoEntrada
            {
                OrigemItem = i2.OrigemItem, IdProduto = 2, CodigoProduto = "X2", Ncm = i2.Ncm, CstIcms = "00", CstIpi = "50",
                Cfop = "5101", Quantidade = 2m, PrecoUnitario = 88m, PercentualIcms = 18m, PercentualIpi = 5m
            });
        });

        Assert.Equal(20.00m, r.Itens[0].ValorFrete);
        Assert.Equal(10.00m, r.Itens[1].ValorFrete);
        Assert.Equal(30.00m, r.ValorFrete);
        Assert.Equal(372.00m, T(r, "ICMS", 0).BaseCalculo);   // 352 + 20
        Assert.Equal(186.00m, T(r, "ICMS", 1).BaseCalculo);   // 176 + 10
        // vNF = 528 + 30 + IPI (17,60 + 8,80)
        Assert.Equal(584.40m, r.ValorNota);
    }

    [Fact]
    public void Rateio_Idempotente_QuandoItensJaSomamOCabecalho()
    {
        var itens = new[] { 20m, 10m };
        var pesos = new[] { 352m, 176m };
        Assert.Equal(itens, MotorTributario.Ratear(30m, itens, pesos));
    }

    [Fact]
    public void IbsCbs_CompoeTotalSoEm2027()
    {
        var r = Calc(Params(RegimeTributario.Presumido), data: new DateOnly(2027, 1, 1));

        Assert.True(r.IbsCbsCompoeTotal);
        Assert.Equal(369.60m + 0.28m + 2.50m, r.ValorNota);
    }

    [Fact]
    public void Simples_2026_SemIbsCbs_ComAviso()
    {
        // Simples: IBS/CBS no documento só a partir de 2027 (Ato Conjunto RFB/CGIBS 4, art. 1º §1º).
        var r = Calc(Params(RegimeTributario.Simples));

        Assert.DoesNotContain(r.Itens[0].Tributos, t => t.TipoTributo is "CBS" or "IBS_UF" or "CBS_SN" or "IBS_SN");
        Assert.Contains(r.Avisos, a => a.Contains("IBS/CBS"));
    }

    [Fact]
    public void RegimeDesconhecido_AvisoEComportamentoPresumido()
    {
        var avisos = new List<string>();
        var p = ParametrosTributarios.Resolver("X", null, null, avisos, 2026);

        Assert.Equal(RegimeTributario.Presumido, p.Regime);
        Assert.Contains(avisos, a => a.Contains("desconhecido"));
        Assert.Equal(0.65m, p.AliquotaPis);
        Assert.Equal(3.00m, p.AliquotaCofins);
    }

    [Theory]
    [InlineData("N", RegimeTributario.Presumido)]
    [InlineData("n", RegimeTributario.Presumido)]
    [InlineData("P", RegimeTributario.Presumido)]
    [InlineData("p", RegimeTributario.Presumido)]
    [InlineData("R", RegimeTributario.Real)]
    [InlineData("S", RegimeTributario.Simples)]
    [InlineData(" s ", RegimeTributario.Simples)]
    public void ResolverRegime(string regimeEmpresa, RegimeTributario esperado)
    {
        var p = ParametrosTributarios.Resolver(regimeEmpresa, 2m, null, new List<string>(), 2026);
        Assert.Equal(esperado, p.Regime);
    }

    [Fact]
    public void RegimeN_Presumido_ComAvisoInformativo()
    {
        var avisos = new List<string>();
        var p = ParametrosTributarios.Resolver("N", null, null, avisos, 2026);

        Assert.Equal(RegimeTributario.Presumido, p.Regime);
        Assert.Single(avisos);
        Assert.Equal("Regime 'N' tratado como Lucro Presumido.", avisos[0]);
    }

    [Fact]
    public void Real_UsaAliquotasPadraoDoRegime_SemAvisos()
    {
        var avisos = new List<string>();
        var p = ParametrosTributarios.Resolver("R", null, null, avisos, 2026);
        Assert.Equal(1.65m, p.AliquotaPis);
        Assert.Equal(7.60m, p.AliquotaCofins);
        Assert.True(p.PisCofinsExcluiIcmsBase);
        Assert.Empty(avisos);
    }

    [Fact]
    public void IbsCbs_AnoSemAliquota_NaoReaproveita2026EAvisa()
    {
        // Antes: reaproveitava 0,1%/0,9% de 2026 (rejeição 1026 em 2027/2028). Agora não calcula e a emissão bloqueia.
        var avisos = new List<string>();
        var p = ParametrosTributarios.Resolver("P", null, null, avisos, 2028);

        Assert.False(p.IbsCbsDefinido);
        Assert.Equal(0m, p.AliquotaCbs);
        Assert.Contains(avisos, a => a.Contains("não cadastradas para o ano 2028"));
    }

    [Fact]
    public void IbsCbs_Ano2026_SemAviso()
    {
        var avisos = new List<string>();
        ParametrosTributarios.Resolver("P", null, null, avisos, 2026);
        Assert.Empty(avisos);
    }

    [Theory]
    [InlineData("S", 2.0, "S")]
    [InlineData("s", 0.0, "S")]
    [InlineData(" p ", null, "P")]
    [InlineData("r", null, "R")]
    [InlineData("N", null, "N")]
    public void EmpresaRegime_Valido_Normaliza(string regime, double? aliq, string esperado)
    {
        Assert.Equal(esperado, RegimeEmpresaValidator.Validar(regime, aliq.HasValue ? (decimal)aliq.Value : null));
    }

    [Theory]
    [InlineData("X", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    [InlineData("SN", 2.0)]
    public void EmpresaRegime_Invalido_Retorna400(string? regime, double? aliq)
    {
        var ex = Assert.Throws<BadRequestException>(() =>
            RegimeEmpresaValidator.Validar(regime, aliq.HasValue ? (decimal)aliq.Value : null));
        Assert.Equal("Regime deve ser S (Simples Nacional), P (Lucro Presumido) ou R (Lucro Real).", ex.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(-1.0)]
    [InlineData(101.0)]
    public void EmpresaRegimeS_AliquotaCreditoObrigatoriaEntre0e100(double? aliq)
    {
        Assert.Throws<BadRequestException>(() =>
            RegimeEmpresaValidator.Validar("S", aliq.HasValue ? (decimal)aliq.Value : null));
    }

    [Fact]
    public void Validacao_ValoresNegativosOuZero_Retorna422()
    {
        var p = Params(RegimeTributario.Presumido);

        var ex1 = Assert.Throws<UnprocessableEntityException>(() =>
            Calc(p, itensExtra: l => l[0] = Item().with0(0m)));
        Assert.Contains("quantidade", ex1.Message);

        var ex2 = Assert.Throws<UnprocessableEntityException>(() => Calc(p, frete: -1m));
        Assert.Contains("negativo", ex2.Message);

        var ex3 = Assert.Throws<UnprocessableEntityException>(() =>
            MotorTributario.Calcular(new EntradaTributacao { Parametros = p, DataEmissao = Emissao2026 }));
        Assert.Contains("ao menos um item", ex3.Message);
    }

    [Fact]
    public void Validacao_DescontoMaiorQueProduto_Retorna422()
    {
        var p = Params(RegimeTributario.Presumido);
        Assert.Throws<UnprocessableEntityException>(() =>
            Calc(p, itensExtra: l => l[0] = new ItemTributacaoEntrada
            {
                IdProduto = 1, CodigoProduto = "A", Cfop = "5101", Quantidade = 1m, PrecoUnitario = 10m, ValorDesconto = 11m
            }));
    }
}

internal static class ItemTestExtensions
{
    // Atalho: cópia do item padrão com quantidade alterada (os campos são init-only).
    public static ItemTributacaoEntrada with0(this ItemTributacaoEntrada i, decimal qtd) => new()
    {
        OrigemItem = i.OrigemItem, IdProduto = i.IdProduto, CodigoProduto = i.CodigoProduto, Ncm = i.Ncm,
        CstIcms = i.CstIcms, CstIpi = i.CstIpi, Cfop = i.Cfop, Quantidade = qtd, PrecoUnitario = i.PrecoUnitario,
        PercentualIcms = i.PercentualIcms, PercentualIpi = i.PercentualIpi
    };
}
