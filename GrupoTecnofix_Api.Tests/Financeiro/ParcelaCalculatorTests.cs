using GrupoTecnofix_Api.BLL.Financeiro;
using Xunit;

namespace GrupoTecnofix_Api.Tests.Financeiro;

public class ParcelaCalculatorTests
{
    private static readonly DateOnly Emissao = new(2026, 12, 2);

    private static string?[] V(params string?[] v)
    {
        var r = new string?[6];
        for (var i = 0; i < v.Length; i++) r[i] = v[i];
        return r;
    }

    private static ParcelaInput In(decimal total, string?[] venc, bool diaMes = false, int? dia = null)
        => new(total, Emissao, venc, diaMes, dia);

    [Fact]
    public void Divide_em_centavos_resto_na_ultima()
    {
        var r = ParcelaCalculator.Calcular(In(100.01m, V("30", "60")));

        Assert.Equal(2, r.Count);
        Assert.Equal(50.00m, r[0].Valor);
        Assert.Equal(50.01m, r[1].Valor);
    }

    [Fact]
    public void Divide_100_em_3_trunca_e_resto_na_ultima()
    {
        var r = ParcelaCalculator.Calcular(In(100.00m, V("30", "60", "90")));

        Assert.Equal(new[] { 33.33m, 33.33m, 33.34m }, r.Select(p => p.Valor).ToArray());
    }

    [Fact]
    public void Venc_nao_numerico_lanca_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => ParcelaCalculator.Calcular(In(100m, V("abc"))));
    }

    [Fact]
    public void Venc_vazio_no_meio_conta_apenas_preenchidos()
    {
        var r = ParcelaCalculator.Calcular(In(100m, V("30", "", "60")));

        Assert.Equal(2, r.Count);
        Assert.Equal(1, r[0].Numero);
        Assert.Equal('A', r[0].Desdobramento);
        Assert.Equal(2, r[1].Numero);
        Assert.Equal('B', r[1].Desdobramento);
    }

    [Fact]
    public void Prazo_em_dias_sem_dia_de_pagamento()
    {
        var r = ParcelaCalculator.Calcular(In(100m, V("30")));

        Assert.Equal(new DateOnly(2027, 1, 1), r[0].Vencimento);
    }

    [Theory]
    [InlineData(2, 2027, 1, 4)]
    [InlineData(7, 2027, 1, 2)]
    [InlineData(6, 2027, 1, 1)]
    public void Prazo_em_dias_avanca_para_dia_da_semana(int dia, int ano, int mes, int d)
    {
        var r = ParcelaCalculator.Calcular(In(100m, V("30"), dia: dia));

        Assert.Equal(new DateOnly(ano, mes, d), r[0].Vencimento);
    }

    [Fact]
    public void Dia_do_mes_vira_o_ano_e_limita_ultimo_dia()
    {
        var r = ParcelaCalculator.Calcular(In(100m, V("31", "31"), diaMes: true));

        Assert.Equal(new DateOnly(2027, 1, 31), r[0].Vencimento);
        Assert.Equal(new DateOnly(2027, 2, 28), r[1].Vencimento);
    }

    [Fact]
    public void Sem_vencimento_ou_total_invalido_lanca()
    {
        Assert.Throws<ArgumentException>(() => ParcelaCalculator.Calcular(In(0m, V("30"))));
        Assert.Throws<ArgumentException>(() => ParcelaCalculator.Calcular(In(100m, V())));
    }
}
