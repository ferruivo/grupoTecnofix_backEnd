namespace GrupoTecnofix_Api.BLL.Financeiro
{
    /// <summary>Calculo puro de juros (pro rata dia, simples) e multa (unica) para parcelas em atraso.</summary>
    public static class JurosCalculator
    {
        public static (decimal Juros, decimal Multa) Calcular(
            decimal saldo, DateOnly vencimento, DateOnly dataPagamento,
            int diasCarencia, decimal jurosMesPercentual, decimal multaPercentual)
        {
            var diasAtraso = dataPagamento.DayNumber - vencimento.DayNumber - diasCarencia;
            if (diasAtraso <= 0 || saldo <= 0) return (0m, 0m);

            var juros = saldo * (jurosMesPercentual / 100m / 30m) * diasAtraso;
            var multa = saldo * multaPercentual / 100m;
            return (Math.Round(juros, 2, MidpointRounding.AwayFromZero),
                    Math.Round(multa, 2, MidpointRounding.AwayFromZero));
        }
    }
}
