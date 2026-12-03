using GrupoTecnofix_Api.BLL.Financeiro;
using GrupoTecnofix_Api.Utils;
using Xunit;

namespace GrupoTecnofix_Api.Tests.Financeiro;

public class CobrancaNfeBuilderTests
{
    private static readonly DateOnly Emissao = new(2026, 12, 2);

    private static IReadOnlyList<ParcelaCalculada> Parcelas(decimal total, params string[] vencs)
        => ParcelaCalculator.Calcular(new ParcelaInput(total, Emissao, vencs, false, null));

    private static CobrancaNfeEntrada Entrada(
        decimal vnf, IReadOnlyList<ParcelaCalculada>? parcelas, decimal deson = 0m, bool suframa = false,
        string cfop = "5102", string tipoOp = "S", string venda = "S")
        => new(4321, Emissao, vnf, deson, suframa, parcelas, cfop, tipoOp, venda);

    [Fact]
    public void Venda_normal_100_em_3_parcelas_gera_fat_dup_e_tPag_15()
    {
        var r = CobrancaNfeBuilder.Montar(Entrada(100m, Parcelas(100m, "30", "60", "90")));

        Assert.NotNull(r.Cobr);
        Assert.Equal("4321", r.Cobr!.fat.nFat);
        Assert.Equal(100.00m, r.Cobr.fat.vOrig);
        Assert.Equal(0m, r.Cobr.fat.vDesc);
        Assert.Equal(100.00m, r.Cobr.fat.vLiq);
        Assert.Equal(new[] { "001", "002", "003" }, r.Cobr.dup.Select(d => d.nDup));
        Assert.Equal(new[] { 33.33m, 33.33m, 33.34m }, r.Cobr.dup.Select(d => d.vDup));
        Assert.Equal(new[] { new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31), new DateOnly(2027, 3, 2) }, r.Cobr.dup.Select(d => d.dVenc));

        var pag = Assert.Single(r.Pag.detPag);
        Assert.Equal("15", pag.tPag);
        Assert.Equal(100.00m, pag.vPag);
        Assert.Equal(1, pag.indPag);
        Assert.Null(pag.xPag);
    }

    [Fact]
    public void Suframa_produtos_1000_vNF_930_fat_1000_70_930_e_dup_soma_930()
    {
        // vNF = 1000 - 70 (vICMSDeson); duplicatas DIVIDEM os 930 (o legado repetia o valor inteiro em cada duplicata).
        var r = CobrancaNfeBuilder.Montar(Entrada(930m, Parcelas(930m, "30", "60"), deson: 70m, suframa: true));

        Assert.Equal(1000.00m, r.Cobr!.fat.vOrig);
        Assert.Equal(70.00m, r.Cobr.fat.vDesc);
        Assert.Equal(930.00m, r.Cobr.fat.vLiq);
        Assert.Equal(new[] { 465.00m, 465.00m }, r.Cobr.dup.Select(d => d.vDup));
        Assert.Equal(930.00m, r.Cobr.dup.Sum(d => d.vDup));
        Assert.Equal(930.00m, Assert.Single(r.Pag.detPag).vPag);
    }

    [Theory]
    [InlineData("1949")]
    [InlineData("6201")]
    [InlineData("1202")]
    [InlineData("2202")]
    [InlineData("5202")]
    [InlineData("5921")]
    [InlineData("6202")]
    public void Cfop_da_lista_gera_tPag_90_sem_vPag_e_sem_xPag(string cfop)
    {
        var r = CobrancaNfeBuilder.Montar(Entrada(100m, null, cfop: cfop, venda: "N"));

        var pag = Assert.Single(r.Pag.detPag);
        Assert.Equal("90", pag.tPag);
        Assert.Null(pag.vPag);
        Assert.Null(pag.xPag);
        Assert.Null(pag.indPag);
        Assert.Null(r.Cobr);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public void FinNFe_ajuste_ou_devolucao_gera_tPag_90_mesmo_com_cfop_fora_da_lista(int fin)
    {
        var r = CobrancaNfeBuilder.Montar(new CobrancaNfeEntrada(1, Emissao, 100m, 0m, false, null, "5102", "S", "N", fin));
        var pag = Assert.Single(r.Pag.detPag);
        Assert.Equal("90", pag.tPag);
        Assert.Null(pag.vPag);
        Assert.Null(pag.indPag);
    }

    [Fact]
    public void Serializacao_omite_xPag_indPag_vPag_nulos_e_usa_nomes_do_swagger()
    {
        var r = CobrancaNfeBuilder.Montar(Entrada(100m, Parcelas(100m, "30"), cfop: "5921"));
        var inf = new GrupoTecnofix_Api.Dtos.Acbr.InfNFe { Pag = r.Pag, Cobr = r.Cobr };
        var json = System.Text.Json.JsonSerializer.Serialize(inf);
        Assert.Contains("\"cobr\":{\"fat\":{\"nFat\":\"4321\",\"vOrig\":100", json);
        Assert.Contains("\"dup\":[{\"nDup\":\"001\",\"dVenc\":\"2027-01-01\",\"vDup\":100", json);
        Assert.Contains("\"tPag\":\"90\"}", json);
        Assert.DoesNotContain("indPag", json);
        Assert.DoesNotContain("xPag", json);

        var semCobr = System.Text.Json.JsonSerializer.Serialize(new GrupoTecnofix_Api.Dtos.Acbr.InfNFe());
        Assert.DoesNotContain("cobr", semCobr);
    }

    [Fact]
    public void Cfop_da_lista_com_guard_verdadeiro_ainda_envia_cobr_mas_tPag_90()
    {
        // O legado decide cobr (tipoOperacao='S' e venda='S') e tPag (CFOP) de forma independente.
        var r = CobrancaNfeBuilder.Montar(Entrada(100m, Parcelas(100m, "30"), cfop: "5921"));

        Assert.Equal("90", Assert.Single(r.Pag.detPag).tPag);
        Assert.NotNull(r.Cobr);
    }

    [Theory]
    [InlineData("S", "N")]
    [InlineData("S", null)]
    [InlineData("E", "S")]
    [InlineData(null, "S")]
    public void Guard_falso_nao_gera_cobr_fat_dup_mas_mantem_tPag_15(string? tipoOp, string? venda)
    {
        var r = CobrancaNfeBuilder.Montar(new CobrancaNfeEntrada(1, Emissao, 100m, 0m, false, null, "5949", tipoOp, venda));

        Assert.Null(r.Cobr);
        var pag = Assert.Single(r.Pag.detPag);
        Assert.Equal("15", pag.tPag);
        Assert.Equal(100m, pag.vPag);
        Assert.Equal(0, pag.indPag);
    }

    [Theory]
    [InlineData("S", "S", true)]
    [InlineData(" s ", "s", true)]
    [InlineData("S", "N", false)]
    [InlineData("E", "S", false)]
    [InlineData(null, null, false)]
    public void ExigeCobranca_exige_saida_e_venda(string? tipoOp, string? venda, bool esperado)
        => Assert.Equal(esperado, CobrancaNfeBuilder.ExigeCobranca(tipoOp, venda));

    [Fact]
    public void Seis_parcelas_nDup_001_a_006()
    {
        var r = CobrancaNfeBuilder.Montar(Entrada(600m, Parcelas(600m, "30", "60", "90", "120", "150", "180")));

        Assert.Equal(new[] { "001", "002", "003", "004", "005", "006" }, r.Cobr!.dup.Select(d => d.nDup));
        Assert.Equal(600m, r.Cobr.dup.Sum(d => d.vDup));
    }

    [Theory]
    [InlineData(100.00, 3)]
    [InlineData(0.05, 2)]
    [InlineData(0.01, 1)]
    [InlineData(1234.56, 6)]
    [InlineData(999.99, 4)]
    [InlineData(10.01, 3)]
    [InlineData(7.00, 6)]
    [InlineData(33333.34, 5)]
    public void Soma_das_duplicatas_igual_a_vLiq_ao_centavo(double totalD, int n)
    {
        var total = (decimal)totalD;
        var vencs = Enumerable.Range(1, n).Select(i => (i * 30).ToString()).ToArray();
        // Normal e SUFRAMA (vNF informado ja deduzido; deson arbitrario 7%).
        foreach (var (vnf, deson, sf) in new[] { (total, 0m, false), (total, Math.Round(total * 0.07m / 0.93m, 2), true) })
        {
            var r = CobrancaNfeBuilder.Montar(Entrada(vnf, Parcelas(vnf, vencs), deson, sf));
            Assert.Equal(r.Cobr!.fat.vLiq, r.Cobr.dup.Sum(d => d.vDup));
            Assert.Equal(vnf, r.Cobr.fat.vLiq);
            Assert.Equal(vnf, r.Pag.detPag.Sum(p => p.vPag));
            Assert.Equal(n, r.Cobr.dup.Count);
        }
    }

    [Fact]
    public void Guard_verdadeiro_sem_parcelas_lanca_BadRequest()
    {
        var ex1 = Assert.Throws<BadRequestException>(() => CobrancaNfeBuilder.Montar(Entrada(100m, null)));
        Assert.StartsWith("Condição de pagamento inválida", ex1.Message);
        var ex2 = Assert.Throws<BadRequestException>(() => CobrancaNfeBuilder.Montar(Entrada(100m, Array.Empty<ParcelaCalculada>())));
        Assert.StartsWith("Condição de pagamento inválida", ex2.Message);
    }

    [Fact]
    public void Guard_verdadeiro_com_vNF_zero_ou_soma_divergente_lanca_BadRequest()
    {
        Assert.Throws<BadRequestException>(() => CobrancaNfeBuilder.Montar(Entrada(0m, Parcelas(100m, "30"))));
        Assert.Throws<BadRequestException>(() => CobrancaNfeBuilder.Montar(Entrada(100m, Parcelas(99m, "30", "60"))));
    }

    [Fact]
    public void IndPag_0_quando_uma_parcela_a_vista_1_quando_a_prazo()
    {
        var aVista = CobrancaNfeBuilder.Montar(Entrada(100m, Parcelas(100m, "0")));
        Assert.Equal(0, aVista.Pag.detPag[0].indPag);

        var umaAPrazo = CobrancaNfeBuilder.Montar(Entrada(100m, Parcelas(100m, "30")));
        Assert.Equal(1, umaAPrazo.Pag.detPag[0].indPag);

        var duasAVista = CobrancaNfeBuilder.Montar(Entrada(100m, Parcelas(100m, "0", "30")));
        Assert.Equal(1, duasAVista.Pag.detPag[0].indPag);
    }
}
