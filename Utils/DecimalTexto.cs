using System.Globalization;

namespace GrupoTecnofix_Api.Utils
{
    /// <summary>
    /// Conversao decimal? e texto para colunas legadas gravadas como string (minimo/maximo/aproximado).
    /// </summary>
    public static class DecimalTexto
    {
        /// <summary>
        /// Aceita "5.1" e "5,1". Com ambos os separadores, o ultimo e o decimal. Vazio/nao numerico -> null (nunca lanca).
        /// </summary>
        public static decimal? Parse(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return null;

            var s = texto.Trim().Replace(" ", "");
            var lastComma = s.LastIndexOf(',');
            var lastDot = s.LastIndexOf('.');

            if (lastComma >= 0 && lastDot >= 0)
            {
                // o ultimo separador e o decimal; o outro e milhar
                if (lastComma > lastDot) s = s.Replace(".", "").Replace(',', '.');
                else s = s.Replace(",", "");
            }
            else if (lastComma >= 0)
            {
                // so virgula: decimal se unica; varias = milhar
                s = s.IndexOf(',') == lastComma ? s.Replace(',', '.') : s.Replace(",", "");
            }
            else if (lastDot >= 0 && s.IndexOf('.') != lastDot)
            {
                // varios pontos = milhar
                s = s.Replace(".", "");
            }

            return decimal.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var v) ? v : null;
        }

        /// <summary>Texto invariante sem zeros a direita (5.10 -> "5.1"); null -> null.</summary>
        public static string? Format(decimal? valor)
            => valor.HasValue
                ? valor.Value.ToString("0.############################", CultureInfo.InvariantCulture)
                : null;
    }
}
