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
/// Etapa 2: ICMS-ST (CST 10 / ICMS10) e DIFAL (ICMSUFDest). Os casos "Real" reproduzem itens de NF-e 5401/6401
/// AUTORIZADAS em 2026 pelo sistema legado (Xmls/).
/// </summary>
public class NfeStDifalTests
{
    private const string Cnpj = "12.345.678/0001-99";
    private const string Cpf = "123.456.789-09";

    private static NotaFiscalPreviewResponseDto Motor(
        string cfop, decimal preco, decimal pIcms, decimal pIpi,
        string ufDest = "SP", MvaInfo? mva = null, int indIeDest = 1, string doc = Cnpj,
        DifalUfInfo? difal = null, string regime = "P", bool suframa = false, decimal frete = 0m)
    {
        var p = ParametrosTributarios.Resolver(regime, 3.8m, null, new List<string>(), 2026);
        return MotorTributario.Calcular(new EntradaTributacao
        {
            Parametros = p,
            DataEmissao = new DateOnly(2026, 11, 30),
            IdNaturezaOperacao = 10,
            NaturezaVenda = true,
            UfEmitente = "SP",
            Difal = difal,
            Destinatario = new DestinatarioTributario
            {
                Documento = doc, Uf = ufDest, CalculaSt = mva != null, IndIeDest = indIeDest, Suframa = suframa
            },
            Mvas = mva == null ? Array.Empty<MvaInfo>() : new[] { mva },
            ValorFrete = frete,
            Itens = new List<ItemTributacaoEntrada>
            {
                new()
                {
                    OrigemItem = "MANUAL", IdProduto = 1, CodigoProduto = "00.501.011.03.00", Ncm = "73182900",
                    CstIcms = "00", CstIpi = "50", Cfop = cfop, Quantidade = 1m, PrecoUnitario = preco,
                    PercentualIcms = pIcms, PercentualIpi = pIpi
                }
            }
        });
    }

    private static List<NotaFiscalItemTributo> Gravados(NotaFiscalPreviewResponseDto r)
        => r.Itens[0].Tributos.Select(t => new NotaFiscalItemTributo
        {
            TipoTributo = t.TipoTributo, Cst = t.Cst, Csosn = t.Csosn, CodigoBeneficioFiscal = t.CodigoBeneficioFiscal,
            Observacao = t.Observacao, BaseCalculo = t.BaseCalculo, Aliquota = t.Aliquota, Valor = t.Valor
        }).ToList();

    private static Imposto Mapear(NotaFiscalPreviewResponseDto r, bool simples = false)
        => NfeImpostoMapper.Mapear(1, Gravados(r), simples).Imposto;

    private static ICMSTot Totais(Imposto imp)
    {
        var tot = new ICMSTot();
        NfeImpostoMapper.PreencherTotais(tot, new[] { new Det { nItem = 1, imposto = imp } });
        return tot;
    }

    // ---------------------------------------------------------------- ICMS-ST: casos reais

    [Fact]
    public void Real_5401_SP_BateComNfAutorizada()
    {
        // NFe35260613185652000190550010000178831000179827: vProd 5400; IPI 526,50; ICMS 18% = 972,00;
        // vBCST 10202,47; pICMSST 18; vICMSST 864,44; vNF 6790,94.
        var r = Motor("5401", 5400m, 18m, 9.75m, mva: new MvaInfo("SP", "73182900", 72.15m, 18m, 18m));
        var imp = Mapear(r);

        var g = imp.ICMS.ICMS10!;
        Assert.Null(imp.ICMS.ICMS00);
        Assert.Equal("10", g.CST);
        Assert.Equal(5400.00m, g.vBC);
        Assert.Equal(972.00m, g.vICMS);
        Assert.Equal(4, g.modBCST);
        Assert.Equal(72.15m, g.pMVAST);
        Assert.Equal(10202.47m, g.vBCST);
        Assert.Equal(18m, g.pICMSST);
        Assert.Equal(864.44m, g.vICMSST);

        var tot = Totais(imp);
        Assert.Equal(10202.47m, tot.vBCST);
        Assert.Equal(864.44m, tot.vST);
        Assert.Equal(6790.94m, r.ValorNota); // produtos + IPI + ST
    }

    [Fact]
    public void Real_6401_RS_BateComNfAutorizada()
    {
        // NFe35260613185652000190550010000178701000179691, item 1: vProd 108; ICMS 12% = 12,96; IPI 7,02;
        // vBCST 206,09; vICMSST 22,08 (interna RS 17%; o legado informava pICMSST 12 por engano).
        var r = Motor("6401", 108m, 12m, 6.5m, ufDest: "RS", mva: new MvaInfo("RS", "73182900", 79.18m, 17m, 12m));
        var g = Mapear(r).ICMS.ICMS10!;

        Assert.Equal(12.96m, g.vICMS);
        Assert.Equal(206.09m, g.vBCST);
        Assert.Equal(17m, g.pICMSST);
        Assert.Equal(22.08m, g.vICMSST);
    }

    [Fact]
    public void St_BaseIncluiFrete()
    {
        // Frete de 100 no item: base ST = (1000 + 100) x 1,5 = 1650; ICMS próprio = 1100 x 18% = 198; ST = 297 - 198 = 99.
        var r = Motor("5401", 1000m, 18m, 0m, mva: new MvaInfo("SP", "73182900", 50m, 18m, 18m), frete: 100m);
        var g = Mapear(r).ICMS.ICMS10!;
        Assert.Equal(1650.00m, g.vBCST);
        Assert.Equal(198.00m, g.vICMS);
        Assert.Equal(99.00m, g.vICMSST);
    }

    [Fact]
    public void St_Json_GrupoIcms10()
    {
        var r = Motor("5401", 5400m, 18m, 9.75m, mva: new MvaInfo("SP", "73182900", 72.15m, 18m, 18m));
        var j = JsonDocument.Parse(JsonSerializer.Serialize(Mapear(r), NotaFiscalService.JsonEnvioAcbr)).RootElement;
        var icms = j.GetProperty("ICMS");
        Assert.Single(icms.EnumerateObject());
        var g = icms.GetProperty("ICMS10");
        Assert.Equal(4, g.GetProperty("modBCST").GetInt32());
        Assert.Equal(864.44m, g.GetProperty("vICMSST").GetDecimal());
        Assert.False(j.TryGetProperty("ICMSUFDest", out _));
    }

    [Fact]
    public void St_ComCstDiferenteDe10_Bloqueia()
    {
        var ts = new List<NotaFiscalItemTributo>
        {
            new() { TipoTributo = "ICMS", Cst = "00" },
            new() { TipoTributo = "ICMS_ST", BaseCalculo = 10, Aliquota = 18, Valor = 1 },
            new() { TipoTributo = "PIS", Cst = "01" }, new() { TipoTributo = "COFINS", Cst = "01" }
        };
        Assert.Throws<BadRequestException>(() => NfeImpostoMapper.Mapear(1, ts, simples: false));
    }

    // ---------------------------------------------------------------- CFOP x ST

    [Theory]
    [InlineData("5401", true)]
    [InlineData("6401", true)]
    [InlineData("5403", true)]
    [InlineData("6403", true)]
    [InlineData("5101", false)]
    [InlineData("6102", false)]
    public void CfopSt_Coerente_Passa(string cfop, bool temSt)
        => NfeCabecalhoRegras.ValidarCfopSt(1, cfop, temSt);

    [Theory]
    [InlineData("6101", true)]  // legado: 6101 com ICMS10 -> deveria ser 6401
    [InlineData("5102", true)]
    [InlineData("5401", false)] // legado: 5401 com ICMS00 -> ST não calculado
    [InlineData("6401", false)]
    public void CfopSt_Incoerente_Bloqueia(string cfop, bool temSt)
    {
        var ex = Assert.Throws<BadRequestException>(() => NfeCabecalhoRegras.ValidarCfopSt(2, cfop, temSt));
        Assert.StartsWith("Item 2:", ex.Message);
    }

    // ---------------------------------------------------------------- DIFAL

    private static readonly DifalUfInfo MgUnica = new("MG", 18m, 2m, false);
    private static readonly DifalUfInfo MgDupla = new("MG", 18m, 2m, true);

    [Fact]
    public void Difal_BaseUnica()
    {
        // 1000 a CPF em MG, interestadual 12%: DIFAL = 1000 x (18 - 12)% = 60; FCP = 1000 x 2% = 20.
        var r = Motor("6102", 1000m, 12m, 0m, ufDest: "MG", indIeDest: 9, doc: Cpf, difal: MgUnica);
        var imp = Mapear(r);
        var d = imp.ICMSUFDest!;
        Assert.Equal(1000.00m, d.vBCUFDest);
        Assert.Equal(18m, d.pICMSUFDest);
        Assert.Equal(12m, d.pICMSInter);
        Assert.Equal(100m, d.pICMSInterPart);
        Assert.Equal(60.00m, d.vICMSUFDest);
        Assert.Equal(2m, d.pFCPUFDest);
        Assert.Equal(20.00m, d.vFCPUFDest);
        Assert.Equal(0m, d.vICMSUFRemet);

        var tot = Totais(imp);
        Assert.Equal(60.00m, tot.vICMSUFDest);
        Assert.Equal(20.00m, tot.vFCPUFDest);
        Assert.Equal(0m, tot.vICMSUFRemet);
        Assert.Equal(1000.00m, r.ValorNota); // DIFAL não compõe o vNF
    }

    [Fact]
    public void Difal_BaseDupla()
    {
        // base = (1000 - 120) / (1 - 0,20) = 1100; DIFAL = 1100 x 18% - 120 = 78; FCP = 1100 x 2% = 22.
        var r = Motor("6102", 1000m, 12m, 0m, ufDest: "MG", indIeDest: 9, doc: Cpf, difal: MgDupla);
        var d = Mapear(r).ICMSUFDest!;
        Assert.Equal(1100.00m, d.vBCUFDest);
        Assert.Equal(78.00m, d.vICMSUFDest);
        Assert.Equal(22.00m, d.vFCPUFDest);
    }

    [Fact]
    public void Difal_NaoContribuinte_IpiEntraNaBaseDoIcms()
    {
        // IPI 10% = 100 integra a base (CF art. 155 §2º XI): ICMS = 1100 x 12% = 132; DIFAL = 1100 x 6% = 66.
        var r = Motor("6102", 1000m, 12m, 10m, ufDest: "MG", indIeDest: 9, doc: Cpf, difal: MgUnica);
        var imp = Mapear(r);
        Assert.Equal(1100.00m, imp.ICMS.ICMS00!.vBC);
        Assert.Equal(132.00m, imp.ICMS.ICMS00.vICMS);
        Assert.Equal(66.00m, imp.ICMSUFDest!.vICMSUFDest);
    }

    [Theory]
    [InlineData(1, "MG", "P", false)] // contribuinte
    [InlineData(2, "MG", "P", false)] // isento
    [InlineData(9, "SP", "P", false)] // operação interna
    [InlineData(9, "MG", "S", false)] // Simples (não gera)
    [InlineData(9, "MG", "P", true)]  // SUFRAMA
    public void Difal_NaoSeAplica(int indIeDest, string uf, string regime, bool suframa)
    {
        var r = Motor(uf == "SP" ? "5102" : "6102", 1000m, uf == "SP" ? 18m : 12m, 0m,
            ufDest: uf, indIeDest: indIeDest, doc: Cpf, difal: MgUnica, regime: regime, suframa: suframa);
        Assert.DoesNotContain(r.Itens[0].Tributos, t => t.TipoTributo == "ICMS_DIFAL");
    }

    [Fact]
    public void Difal_UfSemCadastro_AvisaENaoCalcula()
    {
        var r = Motor("6102", 1000m, 12m, 0m, ufDest: "MG", indIeDest: 9, doc: Cpf, difal: null);
        Assert.DoesNotContain(r.Itens[0].Tributos, t => t.TipoTributo == "ICMS_DIFAL");
        Assert.Contains(r.Avisos, a => a.Contains("DIFAL") && a.Contains("MG"));
    }

    [Fact]
    public void Difal_AliquotaInterestadualInvalida_Bloqueia()
    {
        // ICMS do item a 18% numa interestadual: SEFAZ só aceita 4/7/12 em pICMSInter.
        var r = Motor("6102", 1000m, 18m, 0m, ufDest: "MG", indIeDest: 9, doc: Cpf, difal: MgUnica);
        Assert.Throws<BadRequestException>(() => Mapear(r));
    }

    private static EmitirNfeRequestLocal RequestInterestadualConsumidor(Imposto imp)
    {
        var req = new EmitirNfeRequestLocal();
        req.InfNFe.Ide.idDest = 2;
        req.InfNFe.Ide.indFinal = 1;
        req.InfNFe.Dest.indIEDest = 9;
        req.InfNFe.Dest.enderDest.UF = "MG";
        req.InfNFe.Det.Add(new Det { nItem = 1, imposto = imp });
        return req;
    }

    [Fact]
    public void DifalObrigatorio_SemGrupo_BloqueiaAntesDaSefaz()
    {
        var r = Motor("6102", 1000m, 12m, 0m, ufDest: "MG", indIeDest: 9, doc: Cpf, difal: null);
        var req = RequestInterestadualConsumidor(Mapear(r));
        var ex = Assert.Throws<BadRequestException>(() => NotaFiscalService.ValidarDifalObrigatorio(req, simples: false));
        Assert.Contains("MG", ex.Message);
        Assert.Contains("itens 1", ex.Message);
    }

    [Fact]
    public void DifalObrigatorio_ComGrupo_OuSimples_Passa()
    {
        var com = Motor("6102", 1000m, 12m, 0m, ufDest: "MG", indIeDest: 9, doc: Cpf, difal: MgUnica);
        NotaFiscalService.ValidarDifalObrigatorio(RequestInterestadualConsumidor(Mapear(com)), simples: false);

        var sem = Motor("6102", 1000m, 12m, 0m, ufDest: "MG", indIeDest: 9, doc: Cpf, difal: null);
        NotaFiscalService.ValidarDifalObrigatorio(RequestInterestadualConsumidor(Mapear(sem)), simples: true);
    }

    // ---------------------------------------------------------------- indIEDest

    [Theory]
    [InlineData(true, "123456", 9)]
    [InlineData(false, "116.645.080.110", 1)]
    [InlineData(false, "ISENTO", 2)]
    [InlineData(false, "", 9)]
    [InlineData(false, null, 9)]
    public void IndIeDest_PeloCadastro(bool pf, string? ie, int esperado)
        => Assert.Equal(esperado, NfeCabecalhoRegras.IndIeDest(pf, ie, out _));
}
