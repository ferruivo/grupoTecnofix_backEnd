using System.Globalization;

namespace GrupoTecnofix_Api.Helpers
{
    /// <summary>
    /// Formatacao pt-BR fixa (1.234,56 / dd/MM/yyyy), independente da cultura do host
    /// (funciona mesmo com InvariantGlobalization ou sem dados ICU de pt-BR).
    /// </summary>
    public static class PtBrFormat
    {
        public static readonly CultureInfo Culture = Criar();

        private static CultureInfo Criar()
        {
            var c = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            c.NumberFormat.NumberDecimalSeparator = ",";
            c.NumberFormat.NumberGroupSeparator = ".";
            c.NumberFormat.NumberGroupSizes = new[] { 3 };
            c.DateTimeFormat.DateSeparator = "/";
            c.DateTimeFormat.ShortDatePattern = "dd/MM/yyyy";
            return c;
        }

        public static string Money(decimal v) => v.ToString("N2", Culture);
        public static string Date(DateOnly d) => d.ToString("dd/MM/yyyy", Culture);
        public static string Month(DateOnly d) => d.ToString("MM/yyyy", Culture);
    }
}
