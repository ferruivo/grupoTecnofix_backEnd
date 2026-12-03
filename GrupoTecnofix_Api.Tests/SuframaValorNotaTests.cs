using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.Dtos.NotaFiscal;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Xunit;

namespace GrupoTecnofix_Api.Tests;

/// <summary>
/// SUFRAMA (opcao A): vNF = formula normal - vICMSDeson. Nao-SUFRAMA permanece inalterado.
/// </summary>
public class SuframaValorNotaTests
{
    [Theory]
    [InlineData(1000.00, 70.00, 930.00)]
    [InlineData(352.00, 24.64, 327.36)]
    [InlineData(100.00, 0.00, 100.00)]
    public void DeduzirDesoneracao_subtrai_vICMSDeson_do_total(double total, double deson, double esperado)
        => Assert.Equal((decimal)esperado, ReformaTributaria.DeduzirDesoneracaoIcms((decimal)total, (decimal)deson));

    [Fact]
    public void AplicarTotaisIcmsDoMotor_suframa_produtos_1000_resulta_vNF_930()
    {
        // CalcularAsync deixa ValorNota = produtos (sem frete/ST/IPI) = 1000; o motor informa vICMSDeson 70.
        var nota = new NotaFiscal { ValorNota = 1000m };
        var preview = new NotaFiscalPreviewResponseDto { BaseIcms = 0m, ValorIcms = 0m, ValorDesoneracaoIcms = 70m };

        NotaFiscalService.AplicarTotaisIcmsDoMotor(nota, preview);

        Assert.Equal(930.00m, nota.ValorNota);
    }

    [Fact]
    public void AplicarTotaisIcmsDoMotor_sem_desoneracao_nao_altera_ValorNota()
    {
        var nota = new NotaFiscal { ValorNota = 369.60m };
        var preview = new NotaFiscalPreviewResponseDto { BaseIcms = 10m, ValorIcms = 1m, ValorDesoneracaoIcms = 0m };

        NotaFiscalService.AplicarTotaisIcmsDoMotor(nota, preview);

        Assert.Equal(369.60m, nota.ValorNota);
        Assert.Equal(10m, nota.BaseIcms);
        Assert.Equal(1m, nota.ValorIcms);
    }

    [Fact]
    public void AplicarTotaisIcmsDoMotor_sem_preview_nao_altera_nada()
    {
        var nota = new NotaFiscal { ValorNota = 500m };
        NotaFiscalService.AplicarTotaisIcmsDoMotor(nota, null);
        Assert.Equal(500m, nota.ValorNota);
    }

    // ---- I1: total autoritativo (vNF transmitido == ValorNota) ----

    private static NotaFiscal NotaTotais(decimal valorNota, decimal prod = 1000m, decimal ipi = 0m, decimal frete = 0m, decimal desc = 0m)
        => new() { ValorProdutos = prod, ValorIpi = ipi, ValorFrete = frete, ValorDesconto = desc, ValorNota = valorNota };

    [Fact]
    public void CalcularVNfTransmitida_normal_e_suframa()
    {
        var n = NotaTotais(1060m, ipi: 50m, frete: 20m, desc: 10m);
        Assert.Equal(1060m, NotaFiscalService.CalcularVNfTransmitida(n, 0m));
        Assert.Equal(930m, NotaFiscalService.CalcularVNfTransmitida(NotaTotais(930m), 70m));
    }

    [Fact]
    public void ValidarTotalTransmitido_nota_sem_ST_passa()
    {
        var n = NotaTotais(1060m, ipi: 50m, frete: 20m, desc: 10m);
        NotaFiscalService.ValidarTotalTransmitido(n, NotaFiscalService.CalcularVNfTransmitida(n, 0m));
    }

    [Fact]
    public void ValidarTotalTransmitido_suframa_passa_quando_ValorNota_ja_deduzido()
    {
        var n = NotaTotais(930m);
        NotaFiscalService.ValidarTotalTransmitido(n, NotaFiscalService.CalcularVNfTransmitida(n, 70m));
    }

    [Fact]
    public void ValidarTotalTransmitido_valor_da_nota_divergente_lanca_BadRequest_antes_da_SEFAZ()
    {
        var n = NotaTotais(1100m); // ValorNota com 100 a mais (ex.: II) que o vNF transmitido nao inclui
        var ex = Assert.Throws<BadRequestException>(() =>
            NotaFiscalService.ValidarTotalTransmitido(n, NotaFiscalService.CalcularVNfTransmitida(n, 0m)));
        Assert.Contains("difere do que será transmitido", ex.Message);
        Assert.Contains("1.000,00", ex.Message);
        Assert.Contains("1.100,00", ex.Message);
    }

    [Fact]
    public void ValidarTotalTransmitido_diferenca_de_um_centavo_bloqueia_e_meio_centavo_arredonda()
    {
        Assert.Throws<BadRequestException>(() => NotaFiscalService.ValidarTotalTransmitido(NotaTotais(1000.01m), 1000.00m));
        NotaFiscalService.ValidarTotalTransmitido(NotaTotais(1000.004m), 1000.00m);
    }

    // ---- N1: vencimento anterior ao dhEmi transmitido bloqueia antes da SEFAZ ----

    private static GrupoTecnofix_Api.Dtos.Acbr.Cobr CobrDe(DateOnly emissaoNf, string dias)
    {
        var parcelas = GrupoTecnofix_Api.BLL.Financeiro.ParcelaCalculator.Calcular(
            new GrupoTecnofix_Api.BLL.Financeiro.ParcelaInput(100m, emissaoNf, new[] { dias }, false, null));
        return GrupoTecnofix_Api.BLL.Financeiro.CobrancaNfeBuilder.Montar(new GrupoTecnofix_Api.BLL.Financeiro.CobrancaNfeEntrada(
            1, emissaoNf, 100m, 0m, false, parcelas, "5102", "S", "S")).Cobr!;
    }

    [Fact]
    public void NF_antiga_com_vencimento_anterior_ao_dhEmi_transmitido_e_bloqueada()
    {
        var agora = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.FromHours(-3));
        var dataNf = new DateOnly(2026, 10, 1);                       // 62 dias atras -> dhEmi = agora
        var dhEmi = NotaFiscalService.ResolverDhEmi(dataNf, agora);
        var cobr = CobrDe(dataNf, "30");                              // vence 2026-10-31

        var ex = Assert.Throws<BadRequestException>(() =>
            GrupoTecnofix_Api.BLL.Financeiro.CobrancaNfeBuilder.ValidarVencimentos(cobr, DateOnly.FromDateTime(dhEmi.DateTime)));
        Assert.Contains("duplicata 001", ex.Message);
        Assert.Contains("31/10/2026", ex.Message);
        Assert.Contains("02/12/2026", ex.Message);
    }

    [Fact]
    public void NF_de_hoje_com_30_dias_passa_e_sem_cobr_nao_valida()
    {
        var agora = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.FromHours(-3));
        var dataNf = new DateOnly(2026, 12, 2);
        var dhEmi = NotaFiscalService.ResolverDhEmi(dataNf, agora);

        GrupoTecnofix_Api.BLL.Financeiro.CobrancaNfeBuilder.ValidarVencimentos(CobrDe(dataNf, "30"), DateOnly.FromDateTime(dhEmi.DateTime));
        GrupoTecnofix_Api.BLL.Financeiro.CobrancaNfeBuilder.ValidarVencimentos(null, DateOnly.FromDateTime(dhEmi.DateTime));
    }

    [Fact]
    public void NF_de_29_dias_atras_com_condicao_30_dias_usa_data_da_NF_e_passa()
    {
        var agora = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.FromHours(-3));
        var dataNf = new DateOnly(2026, 11, 3);                       // 29 dias atras -> dhEmi = data da NF; vence 2026-12-03
        var dhEmi = NotaFiscalService.ResolverDhEmi(dataNf, agora);

        Assert.Equal(dataNf, DateOnly.FromDateTime(dhEmi.DateTime));
        GrupoTecnofix_Api.BLL.Financeiro.CobrancaNfeBuilder.ValidarVencimentos(CobrDe(dataNf, "30"), DateOnly.FromDateTime(dhEmi.DateTime));
    }

    // ---- dhEmi espelha a data da NF (legado: dEmi = emissao da NF) quando valida para a SEFAZ ----

    [Theory]
    [InlineData(0, true)]
    [InlineData(5, true)]
    [InlineData(29, true)]
    [InlineData(30, false)]
    [InlineData(31, false)]
    [InlineData(-1, false)]
    public void ResolverDhEmi_usa_data_da_NF_so_se_valida(int diasAtras, bool usaDataDaNf)
    {
        var agora = new DateTimeOffset(2026, 12, 2, 14, 30, 0, TimeSpan.FromHours(-3));
        var dataNf = DateOnly.FromDateTime(agora.DateTime).AddDays(-diasAtras);

        var dh = NotaFiscalService.ResolverDhEmi(dataNf, agora);

        if (usaDataDaNf)
        {
            Assert.Equal(dataNf, DateOnly.FromDateTime(dh.DateTime));
            Assert.Equal(agora.TimeOfDay, dh.TimeOfDay);
            Assert.Equal(agora.Offset, dh.Offset);
        }
        else
            Assert.Equal(agora, dh);
    }
}
