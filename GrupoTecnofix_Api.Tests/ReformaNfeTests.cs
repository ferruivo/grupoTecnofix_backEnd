using System.Text.Json;
using GrupoTecnofix_Api.BLL.Financeiro;
using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.BLL.Tributacao;
using GrupoTecnofix_Api.Dtos.Acbr;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Xunit;

namespace GrupoTecnofix_Api.Tests;

/// <summary>Reforma tributaria na emissao: vNFTot = vNF + IBS/CBS; vPag/fat/dup usam vNFTot; guard permite so a reforma como diferenca.</summary>
public class ReformaNfeTests
{
    private static readonly DateOnly D2027 = new(2027, 1, 15);
    private static readonly DateOnly D2026 = new(2026, 12, 15);

    private static NotaFiscal Nota(DateOnly data, decimal prod = 1000m, decimal cbs = 9m, decimal ibsUf = 0.5m, decimal ibsMun = 0.5m,
        decimal st = 0m, decimal @is = 0m)
    {
        var n = new NotaFiscal
        {
            NumeroNota = 77, DataEmissao = data, ValorProdutos = prod, ValorCbs = cbs, ValorIbsUf = ibsUf, ValorIbsMunicipio = ibsMun,
            BaseCbs = prod, ValorIcmsSt = st, ValorIs = @is
        };
        n.ValorNota = ReformaTributaria.CalcularValorTotalNota(data, prod, 0, 0, 0, 0, 0, st, 0, cbs, ibsUf, ibsMun, @is);
        return n;
    }

    private static CobrancaNfeSaida Cobranca(NotaFiscal n, decimal total, decimal deson = 0m, bool suframa = false, params string[] vencs)
    {
        var parcelas = ParcelaCalculator.Calcular(new ParcelaInput(total, n.DataEmissao, vencs.Length == 0 ? new[] { "30", "60", "90" } : vencs, false, null));
        return CobrancaNfeBuilder.Montar(new CobrancaNfeEntrada(n.NumeroNota, n.DataEmissao, total, deson, suframa, parcelas, "5102", "S", "S"));
    }

    [Fact]
    public void Funcao_unica_ValorNota_e_reforma_2027_CBS9_IBS1_resulta_1010()
    {
        var n = Nota(D2027);
        Assert.Equal(1010.00m, n.ValorNota);
        Assert.Equal(10.00m, NotaFiscalService.CalcularValorReforma(n));
        Assert.Equal(1000.00m, NotaFiscalService.CalcularVNfTransmitida(n, 0m));
    }

    [Fact]
    public void NF_2027_com_CBS_e_IBS_passa_no_guard_e_vNFTot_vPag_fat_dup_usam_1010()
    {
        var n = Nota(D2027);
        var vNF = NotaFiscalService.CalcularVNfTransmitida(n, 0m);
        NotaFiscalService.ValidarTotalTransmitido(n, vNF); // nao lanca

        var vNFTot = vNF + NotaFiscalService.CalcularValorReforma(n);
        Assert.Equal(1010.00m, vNFTot);
        var r = Cobranca(n, vNFTot);

        Assert.Equal(1010.00m, r.Pag.detPag[0].vPag);
        Assert.Equal(1010.00m, r.Cobr!.fat.vOrig);
        Assert.Equal(1010.00m, r.Cobr.fat.vLiq);
        // regra do resto na ultima parcela: 336.66 / 336.66 / 336.68
        Assert.Equal(new[] { 336.66m, 336.66m, 336.68m }, r.Cobr.dup.Select(d => d.vDup));
        Assert.Equal(1010.00m, r.Cobr.dup.Sum(d => d.vDup));
    }

    [Fact]
    public void NF_2027_com_ST_180_passa_com_a_ST_no_vNF()
    {
        // Etapa 2: o vST passa a compor o vNF transmitido (1000 + 180) e o vNFTot soma IBS/CBS (+10) = ValorNota.
        var n = Nota(D2027, st: 180m);
        Assert.Equal(1190.00m, n.ValorNota);
        Assert.Equal(1180.00m, NotaFiscalService.CalcularVNfTransmitida(n, 0m));
        NotaFiscalService.ValidarTotalTransmitido(n, NotaFiscalService.CalcularVNfTransmitida(n, 0m));
    }

    [Fact]
    public void NF_antes_da_reforma_nao_tem_valor_de_reforma_e_segue_inalterada()
    {
        var n = Nota(D2026); // CBS/IBS calculados mas fora do total
        Assert.Equal(1000.00m, n.ValorNota);
        Assert.Equal(0m, NotaFiscalService.CalcularValorReforma(n));
        NotaFiscalService.ValidarTotalTransmitido(n, NotaFiscalService.CalcularVNfTransmitida(n, 0m));
    }

    [Fact]
    public void NF_2027_sem_IBS_CBS_nao_tem_reforma()
    {
        var n = Nota(D2027, cbs: 0m, ibsUf: 0m, ibsMun: 0m);
        Assert.Equal(1000.00m, n.ValorNota);
        Assert.Equal(0m, NotaFiscalService.CalcularValorReforma(n));
        NotaFiscalService.ValidarTotalTransmitido(n, 1000m);
    }

    [Fact]
    public void Suframa_mais_reforma_vNF_deduz_deson_e_vNFTot_soma_reforma()
    {
        // produtos 1000, vICMSDeson 70, CBS 9 + IBS 1: ValorNota = 1000 + 10 - 70 = 940; vNF = 930; vNFTot = 940.
        var n = Nota(D2027);
        n.ValorNota = ReformaTributaria.DeduzirDesoneracaoIcms(n.ValorNota, 70m);
        Assert.Equal(940.00m, n.ValorNota);

        var vNF = NotaFiscalService.CalcularVNfTransmitida(n, 70m);
        Assert.Equal(930.00m, vNF);
        NotaFiscalService.ValidarTotalTransmitido(n, vNF);

        var vNFTot = vNF + NotaFiscalService.CalcularValorReforma(n);
        Assert.Equal(940.00m, vNFTot);
        var r = Cobranca(n, vNFTot, deson: 70m, suframa: true, "30", "60");
        Assert.Equal(940.00m, r.Pag.detPag[0].vPag);
        Assert.Equal(1010.00m, r.Cobr!.fat.vOrig);
        Assert.Equal(70.00m, r.Cobr.fat.vDesc);
        Assert.Equal(940.00m, r.Cobr.fat.vLiq);
        Assert.Equal(new[] { 470.00m, 470.00m }, r.Cobr.dup.Select(d => d.vDup));
    }

    [Fact]
    public void Imposto_Seletivo_em_2027_bloqueia_a_emissao()
    {
        var n = Nota(D2027, @is: 5m);
        var ex = Assert.Throws<BadRequestException>(() =>
            NotaFiscalService.ValidarTotalTransmitido(n, NotaFiscalService.CalcularVNfTransmitida(n, 0m)));
        Assert.Contains("Imposto Seletivo", ex.Message);
    }

    // ---- mapeamento (sem recalcular) e serializacao ----

    private static List<NotaFiscalItemTributo> TributosItem() => new()
    {
        new() { TipoTributo = "ICMS", BaseCalculo = 1, Valor = 1 },
        new() { TipoTributo = "IBS_UF", Cst = "000", CclassTrib = "000001", BaseCalculo = 1000m, Aliquota = 0.05m, Valor = 0.5m },
        new() { TipoTributo = "IBS_MUN", Cst = "000", CclassTrib = "000001", BaseCalculo = 1000m, Aliquota = 0.05m, Valor = 0.5m },
        new() { TipoTributo = "CBS", Cst = "000", CclassTrib = "000001", BaseCalculo = 1000m, Aliquota = 0.9m, Valor = 9m },
    };

    [Fact]
    public void MapearItem_copia_valores_gravados()
    {
        var g = IbsCbsNfeMapper.MapearItem(TributosItem())!;
        Assert.Equal("000", g.CST);
        Assert.Equal("000001", g.cClassTrib);
        Assert.Equal(1000m, g.gIBSCBS.vBC);
        Assert.Equal(0.5m, g.gIBSCBS.gIBSUF.vIBSUF);
        Assert.Equal(0.05m, g.gIBSCBS.gIBSUF.pIBSUF);
        Assert.Equal(0.5m, g.gIBSCBS.gIBSMun.vIBSMun);
        Assert.Equal(1.0m, g.gIBSCBS.vIBS);
        Assert.Equal(9m, g.gIBSCBS.gCBS.vCBS);
        Assert.Equal(0.9m, g.gIBSCBS.gCBS.pCBS);
    }

    [Fact]
    public void MapearItem_sem_tributos_de_reforma_retorna_null()
    {
        Assert.Null(IbsCbsNfeMapper.MapearItem(new List<NotaFiscalItemTributo> { new() { TipoTributo = "ICMS" } }));
        Assert.Null(IbsCbsNfeMapper.MapearItem(null));
    }

    private static List<Det> DetsReforma()
    {
        var det = new Det();
        det.imposto.IBSCBS = IbsCbsNfeMapper.MapearItem(TributosItem());
        return new List<Det> { det };
    }

    [Fact]
    public void MapearTotais_soma_os_itens_enviados()
    {
        var t = IbsCbsNfeMapper.MapearTotais(DetsReforma())!;
        Assert.Equal(1000m, t.vBCIBSCBS);
        Assert.Equal(0.5m, t.gIBS!.gIBSUF.vIBSUF);
        Assert.Equal(0.5m, t.gIBS.gIBSMun.vIBSMun);
        Assert.Equal(1.0m, t.gIBS.vIBS);
        Assert.Equal(9m, t.gCBS!.vCBS);
        Assert.Null(t.gTribSN);
        Assert.Null(IbsCbsNfeMapper.MapearTotais(new List<Det> { new() }));
    }

    [Fact]
    public void Serializacao_usa_nomes_do_swagger_e_omite_nulos()
    {
        var dets = DetsReforma();
        var total = new Total { vNFTot = 1010m, IBSCBSTot = IbsCbsNfeMapper.MapearTotais(dets) };
        var jItem = JsonSerializer.Serialize(dets[0].imposto, NotaFiscalService.JsonEnvioAcbr);
        Assert.Contains("\"IBSCBS\":{\"CST\":\"000\",\"cClassTrib\":\"000001\",\"gIBSCBS\":{\"vBC\":1000", jItem);
        Assert.DoesNotContain("gTribSN", jItem);
        var jTot = JsonSerializer.Serialize(total, NotaFiscalService.JsonEnvioAcbr);
        Assert.Contains("\"vNFTot\":1010", jTot);
        Assert.DoesNotContain("gTribSN", jTot);

        var semReforma = JsonSerializer.Serialize(new Total(), NotaFiscalService.JsonEnvioAcbr)
                         + JsonSerializer.Serialize(new Imposto(), NotaFiscalService.JsonEnvioAcbr);
        Assert.DoesNotContain("vNFTot", semReforma);
        Assert.DoesNotContain("IBSCBS", semReforma);
    }

    // ---- Etapa 4: bloqueios da reforma a partir de 2027 (pela data transmitida) ----

    private static List<NotaFiscalItem> Itens(params string[] tipos)
        => new() { new NotaFiscalItem { NotaFiscalItemTributos = tipos.Select(t => new NotaFiscalItemTributo { TipoTributo = t }).ToList() } };

    [Fact]
    public void Antes_de_2027_nao_bloqueia()
    {
        NotaFiscalService.ValidarReformaSuportada("PRESUMIDO", new DateOnly(2026, 12, 31), Itens("ICMS"));
        NotaFiscalService.ValidarReformaSuportada("SIMPLES", new DateOnly(2026, 12, 31), Itens("ICMS"));
    }

    [Fact]
    public void Regime_normal_em_2027_exige_IBS_CBS_do_ano()
    {
        // Etapa 6: o regime normal em 2027 é emitido quando a CBS plena do ano foi calculada (antes bloqueava sempre).
        var ex = Assert.Throws<BadRequestException>(() => NotaFiscalService.ValidarReformaSuportada("PRESUMIDO", D2027, Itens("ICMS", "PIS")));
        Assert.Contains("ibscbs-aliquotas", ex.Message);
        NotaFiscalService.ValidarReformaSuportada("PRESUMIDO", D2027, Itens("ICMS", "PIS", "COFINS", "IBS_UF", "IBS_MUN", "CBS"));
    }

    [Fact]
    public void Simples_em_2027_exige_aliquotas_do_mes()
    {
        var ex = Assert.Throws<BadRequestException>(() => NotaFiscalService.ValidarReformaSuportada("SIMPLES", D2027, Itens("ICMS")));
        Assert.Contains("simples-aliquotas", ex.Message);
        NotaFiscalService.ValidarReformaSuportada("SIMPLES", D2027, Itens("ICMS", "IBS_SN", "CBS_SN"));
    }

    [Fact]
    public void Reforma_e_decidida_pela_data_transmitida_e_nao_pela_DataEmissao()
    {
        // NF datada em 2026 mas transmitida (dhEmi) em 2027: a funcao usa a data transmitida.
        var n = Nota(D2026);                 // ValorNota calculado sem reforma = 1000
        Assert.Equal(0m, NotaFiscalService.CalcularValorReforma(n));
        Assert.Equal(10m, NotaFiscalService.CalcularValorReforma(n, D2027));
        // e o guard compara ValorNota com vNF + reforma da data transmitida
        Assert.Throws<BadRequestException>(() => NotaFiscalService.ValidarTotalTransmitido(n, 1000m, D2027));
        NotaFiscalService.ValidarTotalTransmitido(Nota(D2027), 1000m, D2027);
    }

    [Fact]
    public void Data_da_NF_e_data_transmitida_em_regimes_diferentes_bloqueia_sem_alterar_datas()
    {
        // NF de 2026-12-20 emitida em 2027-01-20 (>= 30 dias: dhEmi = agora, 2027)
        var agora = new DateTimeOffset(2027, 1, 20, 10, 0, 0, TimeSpan.FromHours(-3));
        var dhEmi = NotaFiscalService.ResolverDhEmi(new DateOnly(2026, 12, 20), agora);
        var dataTransmitida = DateOnly.FromDateTime(dhEmi.DateTime);
        Assert.Equal(new DateOnly(2027, 1, 20), dataTransmitida);

        var ex = Assert.Throws<BadRequestException>(() => NotaFiscalService.ValidarMesmoRegimeDaReforma(new DateOnly(2026, 12, 20), dataTransmitida));
        Assert.Contains("20/12/2026", ex.Message);
        Assert.Contains("20/01/2027", ex.Message);

        // mesmo regime (ambos 2027 ou ambos 2026): passa
        NotaFiscalService.ValidarMesmoRegimeDaReforma(new DateOnly(2027, 1, 5), dataTransmitida);
        NotaFiscalService.ValidarMesmoRegimeDaReforma(new DateOnly(2026, 11, 1), new DateOnly(2026, 12, 1));
    }

    [Fact]
    public void Mensagem_do_guard_nao_chama_vNFTot_de_vNF_transmitido()
    {
        var n = Nota(D2027, st: 180m);
        var ex = Assert.Throws<BadRequestException>(() => NotaFiscalService.ValidarTotalTransmitido(n, 1000m));
        Assert.Contains("o vNF mais IBS/CBS", ex.Message);
        Assert.DoesNotContain("total transmitido", ex.Message);
    }
}
