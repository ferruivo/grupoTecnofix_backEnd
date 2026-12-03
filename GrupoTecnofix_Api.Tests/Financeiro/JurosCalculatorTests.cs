using GrupoTecnofix_Api.BLL.Financeiro;
using Xunit;

namespace GrupoTecnofix_Api.Tests.Financeiro;

public class JurosCalculatorTests
{
    private static readonly DateOnly Venc = new(2026, 12, 10);

    [Fact]
    public void Dentro_da_carencia_zera_juros_e_multa()
    {
        var (j, m) = JurosCalculator.Calcular(100m, Venc, new DateOnly(2026, 12, 13), 3, 3m, 2m);
        Assert.Equal(0m, j);
        Assert.Equal(0m, m);
    }

    [Fact]
    public void Um_dia_apos_carencia_cobra_um_dia_de_juros_e_multa()
    {
        var (j, m) = JurosCalculator.Calcular(300m, Venc, new DateOnly(2026, 12, 14), 3, 3m, 2m);
        Assert.Equal(0.30m, j);   // 300 * 3/100/30 * 1
        Assert.Equal(6.00m, m);
    }

    [Fact]
    public void Pagamento_antecipado_zera()
    {
        var (j, m) = JurosCalculator.Calcular(100m, Venc, new DateOnly(2026, 12, 1), 0, 3m, 2m);
        Assert.Equal((0m, 0m), (j, m));
    }

    [Fact]
    public void Arredonda_duas_casas_away_from_zero()
    {
        // 100.10 * 1/100/30 * 15 = 0.5005 -> 0.50 ; multa 100.10*0.5% = 0.5005 -> 0.50
        var (j, m) = JurosCalculator.Calcular(100.10m, Venc, new DateOnly(2026, 12, 25), 0, 1m, 0.5m);
        Assert.Equal(0.50m, j);
        Assert.Equal(0.50m, m);
    }
}
