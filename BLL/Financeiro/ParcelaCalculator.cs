using System.Globalization;

namespace GrupoTecnofix_Api.BLL.Financeiro;

public static class ParcelaCalculator
{
    public static IReadOnlyList<ParcelaCalculada> Calcular(ParcelaInput input)
    {
        if (input.Total <= 0)
            throw new ArgumentException("Total deve ser maior que zero.", nameof(input));

        var vencs = (input.Venc ?? Array.Empty<string?>())
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v => int.TryParse(v!.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var x)
                ? x
                : throw new ArgumentException($"Vencimento inválido: '{v}'.", nameof(input)))
            .Take(6)
            .ToList();

        if (vencs.Count == 0)
            throw new ArgumentException("Nenhum vencimento informado.", nameof(input));

        var n = vencs.Count;
        var valorBase = Math.Floor(input.Total / n * 100) / 100;
        var resultado = new List<ParcelaCalculada>(n);
        decimal acumulado = 0;

        for (var i = 0; i < n; i++)
        {
            var valor = i == n - 1 ? input.Total - acumulado : valorBase;
            acumulado += valor;

            DateOnly venc;
            if (input.VencimentoPorDiaDoMes)
            {
                var mes = new DateOnly(input.Emissao.Year, input.Emissao.Month, 1).AddMonths(i + 1);
                var dia = Math.Min(vencs[i], DateTime.DaysInMonth(mes.Year, mes.Month));
                venc = new DateOnly(mes.Year, mes.Month, Math.Max(dia, 1));
            }
            else
            {
                venc = input.Emissao.AddDays(vencs[i]);
                if (input.DiaSemanaPagamento is int ds)
                {
                    for (var p = 0; p < 7 && (int)venc.DayOfWeek + 1 != ds; p++)
                        venc = venc.AddDays(1);
                }
            }

            resultado.Add(new ParcelaCalculada(i + 1, (char)('A' + i), valor, venc));
        }

        return resultado;
    }
}
