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
/// Etapa 3: devolução (finNFe 4 + NFref), remessas, conserto e amostra. Casos "Real" reproduzem NF-e AUTORIZADAS
/// em 2026 pelo sistema legado (Xmls/).
/// </summary>
public class NfeRegrasCfopTests
{
    private const string Cnpj = "12.345.678/0001-99";
    // Chaves reais referenciadas por NF 5202 autorizadas (DV conferido).
    private const string ChaveFornecedor1 = "35260804024914000143550030004008931305786221";
    private const string ChaveFornecedor2 = "35260959108837000100550040003423321332934227";

    private static NotaFiscalPreviewResponseDto Motor(
        string regime, string cfop, decimal preco, decimal pIcms, decimal pIpi, bool venda, int natureza = 10)
    {
        var p = ParametrosTributarios.Resolver(regime, 3.8m, null, new List<string>(), 2026);
        return MotorTributario.Calcular(new EntradaTributacao
        {
            Parametros = p,
            DataEmissao = new DateOnly(2026, 11, 30),
            IdNaturezaOperacao = natureza,
            NaturezaVenda = venda,
            UfEmitente = "SP",
            Destinatario = new DestinatarioTributario { Documento = Cnpj, Uf = "SP" },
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

    private static Imposto Mapear(NotaFiscalPreviewResponseDto r, bool simples)
        => NfeImpostoMapper.Mapear(1, r.Itens[0].Tributos.Select(t => new NotaFiscalItemTributo
        {
            TipoTributo = t.TipoTributo, Cst = t.Cst, Csosn = t.Csosn, Observacao = t.Observacao,
            BaseCalculo = t.BaseCalculo, Aliquota = t.Aliquota, Valor = t.Valor
        }), simples).Imposto;

    // ---------------------------------------------------------------- devolução (casos reais)

    [Fact]
    public void Real_5202_Normal_DestacaIcmsEIpi()
    {
        // NFe35260813185652000190550010000182041000183030: vProd 1675; ICMS 18% = 301,50; IPI 6,5% = 108,88;
        // PIS/COFINS 99; vNF 1783,88; finNFe 4 + refNFe.
        var r = Motor("P", "5202", 1675m, 18m, 6.5m, venda: false, natureza: 1);
        var imp = Mapear(r, simples: false);

        Assert.Equal(1675.00m, imp.ICMS.ICMS00!.vBC);
        Assert.Equal(301.50m, imp.ICMS.ICMS00.vICMS);
        Assert.Equal(108.88m, imp.IPI!.IPITrib!.vIPI);
        Assert.Equal("99", imp.PIS.PISOutr!.CST);
        Assert.Equal("99", imp.COFINS.COFINSOutr!.CST);
        Assert.Equal(1783.88m, r.ValorNota);
    }

    [Fact]
    public void Real_5202_Simples_Csosn900ComDestaque()
    {
        // NFe35260905803613000180550010000135011000136003: vProd 2644,40; CSOSN 900; ICMS 18% = 475,99; IPI 171,89.
        var r = Motor("S", "5202", 2644.40m, 18m, 6.5m, venda: false, natureza: 1);
        var imp = Mapear(r, simples: true);

        Assert.Equal("900", imp.ICMS.ICMSSN900!.CSOSN);
        Assert.Equal(2644.40m, imp.ICMS.ICMSSN900.vBC);
        Assert.Equal(475.99m, imp.ICMS.ICMSSN900.vICMS);
        Assert.Equal(171.89m, imp.IPI!.IPITrib!.vIPI);
        Assert.Equal(2816.29m, r.ValorNota);
    }

    // ---------------------------------------------------------------- remessas / conserto / amostra

    [Theory]
    [InlineData("5915")]
    [InlineData("6915")]
    [InlineData("5916")]
    [InlineData("6916")]
    public void Conserto_Normal_Icms41_IpiZerado_PisCofins99(string cfop)
    {
        // Como a NF 5915 autorizada NFe35260313185652000190550010000175461000176452 (ICMS40 CST 41, IPI 50 zerado).
        var imp = Mapear(Motor("P", cfop, 9299.38m, 18m, 6.5m, venda: false), simples: false);
        Assert.Equal("41", imp.ICMS.ICMS40!.CST);
        Assert.Equal("50", imp.IPI!.IPITrib!.CST);
        Assert.Equal(0m, imp.IPI.IPITrib.vIPI);
        Assert.Equal("999", imp.IPI.cEnq);
        Assert.Equal("99", imp.PIS.PISOutr!.CST);
    }

    [Theory]
    [InlineData("5901")]
    [InlineData("6901")]
    public void RemessaIndustrializacao_Normal_Icms50_IpiZerado(string cfop)
    {
        var imp = Mapear(Motor("P", cfop, 5877.39m, 18m, 6.5m, venda: false), simples: false);
        Assert.Equal("50", imp.ICMS.ICMS40!.CST);
        Assert.Equal(0m, imp.IPI!.IPITrib!.vIPI);
    }

    [Theory]
    [InlineData("5901")]
    [InlineData("5915")]
    [InlineData("5911")]
    public void Simples_SaidaQueNaoEVenda_Csosn400SemCredito(string cfop)
    {
        // O legado emitia 5901/5915 com CSOSN 101 e crédito (ex.: NFe35260205803613000180550010000129801000130795).
        var r = Motor("S", cfop, 1623.56m, 0m, 0m, venda: false);
        Assert.DoesNotContain(r.Itens[0].Tributos, t => t.TipoTributo == "ICMS_CRED_SN");
        var imp = Mapear(r, simples: true);
        Assert.Equal("400", imp.ICMS.ICMSSN102!.CSOSN);
        Assert.Null(imp.ICMS.ICMSSN101);
    }

    [Fact]
    public void Real_5911_AmostraGratis_Normal_TributadaComoLegado()
    {
        // NFe35260213185652000190550010000173571000174564: vProd 9; ICMS 18% = 1,62; IPI 6,5% = 0,59 (o XML do item
        // arredondou 0,58); PIS/COFINS 99.
        var imp = Mapear(Motor("P", "5911", 9m, 18m, 6.5m, venda: false), simples: false);
        Assert.Equal(1.62m, imp.ICMS.ICMS00!.vICMS);
        Assert.Equal(0.59m, imp.IPI!.IPITrib!.vIPI);
        Assert.Equal("99", imp.PIS.PISOutr!.CST);
    }

    // ---------------------------------------------------------------- finalidade

    [Theory]
    [InlineData("5202")]
    [InlineData("6202")]
    [InlineData("5201")]
    [InlineData("5411")]
    [InlineData("5556")]
    [InlineData("1202")]
    public void Finalidade_CfopDevolucao_ViraQuatro(string cfop)
        => Assert.Equal(4, NfeCabecalhoRegras.Finalidade(1, new[] { cfop }, 1));

    [Theory]
    [InlineData(0, "5101", 0, 1)]
    [InlineData(1, "5101", 0, 1)]
    [InlineData(1, "5916", 1, 1)] // retorno: referência opcional
    [InlineData(2, "5101", 1, 2)]
    [InlineData(3, "5101", 1, 3)]
    public void Finalidade_Normal_Complementar_Ajuste(int fin, string cfop, int refs, int esperado)
        => Assert.Equal(esperado, NfeCabecalhoRegras.Finalidade(fin, new[] { cfop }, refs));

    [Theory]
    [InlineData(1, new[] { "5202" }, 0)]           // devolução sem chave
    [InlineData(2, new[] { "5101" }, 0)]           // complementar sem chave
    [InlineData(4, new[] { "5101" }, 1)]           // devolução com CFOP de venda
    [InlineData(2, new[] { "5202" }, 1)]           // devolução marcada como complementar
    [InlineData(1, new[] { "5202", "5101" }, 1)]   // itens misturados
    public void Finalidade_Incoerente_Bloqueia(int fin, string[] cfops, int refs)
        => Assert.Throws<BadRequestException>(() => NfeCabecalhoRegras.Finalidade(fin, cfops, refs));

    // ---------------------------------------------------------------- chaves referenciadas

    [Fact]
    public void Chaves_NormalizaRemoveMascaraERepetidas()
    {
        var r = NfeCabecalhoRegras.NormalizarChaves(new[]
        {
            "3526 0804 0249 1400 0143 5500 3000 4008 9313 0578 6221", ChaveFornecedor1, " ", null, ChaveFornecedor2
        });
        Assert.Equal(new[] { ChaveFornecedor1, ChaveFornecedor2 }, r);
    }

    [Theory]
    [InlineData("3526080402491400014355003000400893130578622")]   // 43 posições
    [InlineData("35260804024914000143550030004008931305786222")]  // DV errado
    public void Chaves_Invalidas_Bloqueiam(string chave)
        => Assert.Throws<BadRequestException>(() => NfeCabecalhoRegras.NormalizarChaves(new[] { chave }));

    [Fact]
    public void Chaves_CnpjAlfanumerico_AceitaSemConferirDv()
    {
        // NT 2026.004: CNPJ alfanumérico na chave. Só formato é validado (DV alfanumérico pela especificação vigente).
        var c = "3526081A2B3C4D000143550030004008931305786221";
        Assert.Equal(44, c.Length);
        Assert.Equal(new[] { c }, NfeCabecalhoRegras.NormalizarChaves(new[] { c.ToLowerInvariant() }));
    }

    [Fact]
    public void AplicarReferencias_SubstituiERejeitaAPropriaChave()
    {
        var nota = new NotaFiscal { ChaveAcesso = ChaveFornecedor2 };
        nota.NotaFiscalReferencias.Add(new NotaFiscalReferencia { ChaveAcesso = "X" });

        NotaFiscalService.AplicarReferencias(nota, new[] { ChaveFornecedor1 });
        Assert.Equal(new[] { ChaveFornecedor1 }, nota.NotaFiscalReferencias.Select(r => r.ChaveAcesso));

        NotaFiscalService.AplicarReferencias(nota, Array.Empty<string>());
        Assert.Empty(nota.NotaFiscalReferencias);

        Assert.Throws<BadRequestException>(() => NotaFiscalService.AplicarReferencias(nota, new[] { ChaveFornecedor2 }));
    }

    [Fact]
    public void Json_NFrefComNomeDaTag()
    {
        var req = new EmitirNfeRequestLocal();
        req.InfNFe.Ide.finNFe = 4;
        req.InfNFe.Ide.NFref = new List<NFref> { new() { refNFe = ChaveFornecedor1 } };
        var ide = JsonDocument.Parse(JsonSerializer.Serialize(req, NotaFiscalService.JsonEnvioAcbr))
            .RootElement.GetProperty("infNFe").GetProperty("ide");
        Assert.Equal(ChaveFornecedor1, ide.GetProperty("NFref")[0].GetProperty("refNFe").GetString());

        var semRef = JsonDocument.Parse(JsonSerializer.Serialize(new EmitirNfeRequestLocal(), NotaFiscalService.JsonEnvioAcbr))
            .RootElement.GetProperty("infNFe").GetProperty("ide");
        Assert.False(semRef.TryGetProperty("NFref", out _));
    }
}
