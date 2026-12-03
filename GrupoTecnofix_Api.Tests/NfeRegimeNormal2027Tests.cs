using System.Text.Json;
using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.BLL.Tributacao;
using GrupoTecnofix_Api.Dtos.Acbr;
using GrupoTecnofix_Api.Dtos.NotaFiscal;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using GrupoTecnofix_Api.Utils.Tributacao;
using Xunit;

namespace GrupoTecnofix_Api.Tests;

/// <summary>
/// Etapa 6: regime normal a partir de 2027 — CBS plena (alíquota do ano cadastrada), IBS de transição 0,05% + 0,05%
/// (LC 214 art. 344), PIS/COFINS extintos (grupo com CST 08 sem valores) e venda a cliente SUFRAMA em ZFM/ALC
/// (CST 200, cClassTrib 200022/200024, alíquotas zero + gTribRegular).
/// A CBS de 8,70% abaixo é FICTÍCIA (só para o teste): a alíquota de referência de 2027 vem do cadastro.
/// </summary>
public class NfeRegimeNormal2027Tests
{
    private const string Cnpj = "12.345.678/0001-99";
    private static readonly DateOnly D2026 = new(2026, 11, 30);
    private static readonly DateOnly D2027 = new(2027, 1, 15);
    private static readonly TributacaoDefaults.AliquotasIbsCbs Aliq2027 = new(0.05m, 0.05m, 8.70m);

    private const int Manaus = 1302603;
    private const int BoaVista = 1400100;
    private const int RioBranco = 1200401;

    private static NotaFiscalPreviewResponseDto Motor(
        string cfop = "5101", decimal preco = 1000m, string regime = "P", DateOnly? data = null,
        TributacaoDefaults.AliquotasIbsCbs? aliq = null, bool suframa = false, int? municipio = null, string uf = "SP")
    {
        var d = data ?? D2027;
        var p = ParametrosTributarios.Resolver(regime, 3.8m, null, new List<string>(), d.Year, null, aliq ?? Aliq2027);
        return MotorTributario.Calcular(new EntradaTributacao
        {
            Parametros = p,
            DataEmissao = d,
            IdNaturezaOperacao = 10,
            NaturezaVenda = true,
            UfEmitente = "SP",
            Destinatario = new DestinatarioTributario
            {
                Documento = Cnpj, Uf = uf, Suframa = suframa, CodigoMunicipioIbge = municipio
            },
            Itens = new List<ItemTributacaoEntrada>
            {
                new()
                {
                    OrigemItem = "MANUAL", IdProduto = 1, CodigoProduto = "X", Ncm = "73182900",
                    CstIcms = "00", CstIpi = "50", Cfop = cfop, Quantidade = 1m, PrecoUnitario = preco,
                    PercentualIcms = 18m, PercentualIpi = 0m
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

    private static Imposto Imposto(NotaFiscalPreviewResponseDto r)
    {
        var ts = Gravados(r);
        var imp = NfeImpostoMapper.Mapear(1, ts, false).Imposto;
        imp.IBSCBS = IbsCbsNfeMapper.MapearItem(ts);
        return imp;
    }

    // ---------------------------------------------------------------- alíquotas do ano

    [Fact]
    public void Resolver_usa_aliquotas_cadastradas_do_ano_e_zera_PisCofins()
    {
        var avisos = new List<string>();
        var p = ParametrosTributarios.Resolver("R", null, null, avisos, 2027, null, Aliq2027);

        Assert.True(p.IbsCbsDefinido);
        Assert.Equal(0.05m, p.AliquotaIbsUf);
        Assert.Equal(0.05m, p.AliquotaIbsMun);
        Assert.Equal(8.70m, p.AliquotaCbs);
        Assert.Equal(0m, p.AliquotaPis);
        Assert.Equal(0m, p.AliquotaCofins);
        Assert.Empty(avisos);
    }

    [Fact]
    public void Resolver_2027_sem_cadastro_nao_calcula_e_avisa()
    {
        var avisos = new List<string>();
        var p = ParametrosTributarios.Resolver("P", null, null, avisos, 2027);

        Assert.False(p.IbsCbsDefinido);
        Assert.Contains(avisos, a => a.Contains("ibscbs-aliquotas"));
    }

    [Fact]
    public void Resolver_2026_mantem_padrao_do_codigo_e_PisCofins()
    {
        var p = ParametrosTributarios.Resolver("P", null, null, new List<string>(), 2026);
        Assert.Equal(0.10m, p.AliquotaIbsUf);
        Assert.Equal(0.90m, p.AliquotaCbs);
        Assert.Equal(TributacaoDefaults.PisPresumido, p.AliquotaPis);
    }

    // ---------------------------------------------------------------- venda comum 2027

    [Fact]
    public void Venda_2027_PisCofins_CST08_sem_valor_e_IBS_CBS_do_ano()
    {
        // 1000,00 com ICMS 18% (180,00). PIS/COFINS extintos: base UB16-10 = 1000 - 180 = 820,00.
        var r = Motor();

        var pis = T(r, "PIS")!; var cofins = T(r, "COFINS")!;
        Assert.Equal("08", pis.Cst); Assert.Equal(0m, pis.Valor);
        Assert.Equal("08", cofins.Cst); Assert.Equal(0m, cofins.Valor);

        var cbs = T(r, "CBS")!;
        Assert.Equal("000", cbs.Cst); Assert.Equal("000001", cbs.CClassTrib);
        Assert.Equal(820m, cbs.BaseCalculo);
        Assert.Equal(8.70m, cbs.Aliquota);
        Assert.Equal(71.34m, cbs.Valor);
        Assert.Equal(0.41m, T(r, "IBS_UF")!.Valor);
        Assert.Equal(0.41m, T(r, "IBS_MUN")!.Valor);
        Assert.Null(cbs.Observacao);

        var imp = Imposto(r);
        Assert.Equal("08", imp.PIS.PISNT!.CST);
        Assert.Equal("08", imp.COFINS.COFINSNT!.CST);
        Assert.Null(imp.IBSCBS!.gIBSCBS!.gTribRegular);
        Assert.Equal(0.05m, imp.IBSCBS.gIBSCBS.gIBSUF.pIBSUF);
        Assert.Equal(0.05m, imp.IBSCBS.gIBSCBS.gIBSMun.pIBSMun);

        // vItem (VB01-10) a partir de 2027 soma IBS/CBS: 1000 + 0,41 + 0,41 + 71,34.
        var det = new Det { nItem = 1, prod = new Prod { vProd = 1000m, CFOP = "5101" }, imposto = imp };
        Assert.Equal(1072.16m, IbsCbsNfeMapper.ValorItem(det, true));
    }

    // ---------------------------------------------------------------- SUFRAMA: ZFM / ALC

    [Fact]
    public void Suframa_ZFM_2027_CST200_200022_aliquota_zero_com_tributacao_regular()
    {
        var r = Motor("6110", suframa: true, municipio: Manaus, uf: "AM");

        foreach (var tipo in new[] { "IBS_UF", "IBS_MUN", "CBS" })
        {
            var t = T(r, tipo)!;
            Assert.Equal("200", t.Cst);
            Assert.Equal("200022", t.CClassTrib);
            Assert.Equal(0m, t.Aliquota);
            Assert.Equal(0m, t.Valor);
        }

        var imp = Imposto(r);
        var g = imp.IBSCBS!.gIBSCBS!;
        Assert.Equal(0m, g.gCBS.pCBS);
        Assert.Equal(0m, g.vIBS);
        var reg = g.gTribRegular!;
        Assert.Equal("000", reg.CSTReg);
        Assert.Equal("000001", reg.cClassTribReg);
        Assert.Equal(0.05m, reg.pAliqEfetRegIBSUF);
        Assert.Equal(0.05m, reg.pAliqEfetRegIBSMun);
        Assert.Equal(8.70m, reg.pAliqEfetRegCBS);
        // UB72-10/UB72b-10/UB72d-10: vTribReg = vBC x pAliqEfetReg (tolerância 0,01).
        Assert.Equal(Math.Round(g.vBC * 0.05m / 100m, 2, MidpointRounding.AwayFromZero), reg.vTribRegIBSUF);
        Assert.Equal(Math.Round(g.vBC * 8.70m / 100m, 2, MidpointRounding.AwayFromZero), reg.vTribRegCBS);
        Assert.True(reg.vTribRegCBS > 0m);

        // PIS/COFINS em 2027: extintos também para SUFRAMA (CST 08, não mais 09).
        Assert.Equal("08", imp.PIS.PISNT!.CST);

        var json = JsonSerializer.Serialize(imp, NotaFiscalService.JsonEnvioAcbr);
        Assert.Contains("\"gTribRegular\":{\"CSTReg\":\"000\",\"cClassTribReg\":\"000001\"", json);
        Assert.DoesNotContain("gRed", json);
    }

    [Fact]
    public void Suframa_ALC_2027_usa_200024()
    {
        var r = Motor("6110", suframa: true, municipio: BoaVista, uf: "RR");
        Assert.Equal("200024", T(r, "CBS")!.CClassTrib);
        Assert.NotNull(Imposto(r).IBSCBS!.gIBSCBS!.gTribRegular);
    }

    [Fact]
    public void Suframa_fora_de_ZFM_ALC_2027_tributa_integral_e_avisa()
    {
        var r = Motor("6110", suframa: true, municipio: RioBranco, uf: "AC");
        var cbs = T(r, "CBS")!;
        Assert.Equal("000001", cbs.CClassTrib);
        Assert.Equal(8.70m, cbs.Aliquota);
        Assert.Contains(r.Avisos, a => a.Contains("fora da ZFM"));
    }

    [Fact]
    public void Suframa_2026_continua_sem_IBS_CBS()
    {
        var r = Motor("6110", data: D2026, aliq: TributacaoDefaults.ObterIbsCbs(2026), suframa: true, municipio: Manaus, uf: "AM");
        Assert.Null(T(r, "CBS"));
        Assert.Equal(TributacaoDefaults.CstPisCofinsSuframa, T(r, "PIS")!.Cst);
    }

    [Fact]
    public void Remessa_a_cliente_Suframa_2027_nao_usa_ZFM()
    {
        var p = ParametrosTributarios.Resolver("P", null, null, new List<string>(), 2027, null, Aliq2027);
        Assert.Equal(IbsCbsClassificacao.NaoOnerosa,
            IbsCbsClassificacao.Obter("6949", false, IbsCbsClassificacao.ZonaFranca));
        Assert.Equal(IbsCbsClassificacao.ZonaFranca,
            IbsCbsClassificacao.Obter("6110", true, IbsCbsClassificacao.AreaIncentivada(Manaus)));
        Assert.Null(IbsCbsClassificacao.AreaIncentivada(null));
        Assert.True(p.IbsCbsDefinido);
    }

    // ---------------------------------------------------------------- bloqueios na emissão (2027)

    private static NotaFiscalItem Item(params (string Tipo, decimal Valor)[] ts) => new()
    {
        Item = 1,
        NotaFiscalItemTributos = ts.Select(t => new NotaFiscalItemTributo { TipoTributo = t.Tipo, Valor = t.Valor }).ToList()
    };

    [Fact]
    public void Emissao_2027_bloqueia_PisCofins_com_valor()
    {
        var ex = Assert.Throws<BadRequestException>(() => NotaFiscalService.ValidarReformaSuportada(
            "PRESUMIDO", D2027, new[] { Item(("PIS", 6.50m), ("COFINS", 30m), ("CBS", 71.34m)) }));
        Assert.Contains("PIS/COFINS", ex.Message);

        NotaFiscalService.ValidarReformaSuportada(
            "REAL", D2027, new[] { Item(("PIS", 0m), ("COFINS", 0m), ("IBS_UF", 0.41m), ("IBS_MUN", 0.41m), ("CBS", 71.34m)) });
    }

    [Fact]
    public void Emissao_2027_bloqueia_importacao_pela_planilha()
    {
        var it = Item(("ICMS", 10m), ("CBS", 1m));
        it.Importacao = new NotaFiscalItemImportacao();
        var ex = Assert.Throws<BadRequestException>(() => NotaFiscalService.ValidarReformaSuportada("PRESUMIDO", D2027, new[] { it }));
        Assert.Contains("Importação a partir de 2027", ex.Message);
    }
}
