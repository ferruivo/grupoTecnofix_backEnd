using ClosedXML.Excel;

namespace GrupoTecnofix_Api.Utils
{
    /// <summary>
    /// Export Excel generico para relatorios: colunas tipadas (texto/inteiro/decimal/data) com formato pt-BR
    /// (dd/MM/yyyy, #.##0,00 conforme a cultura do Excel), cabecalho em negrito, linha de totais opcional.
    /// Uso: RelatorioExcel.Gerar("Aba", colunas, linhas, totais).
    /// </summary>
    public static class RelatorioExcel
    {
        public const string FormatoMoeda = "#,##0.00";
        public const string FormatoInteiro = "0";
        public const string FormatoData = "dd/MM/yyyy";

        public sealed record Coluna<T>(string Titulo, Func<T, object?> Valor, string? Formato = null)
        {
            public static Coluna<T> Texto(string titulo, Func<T, string?> v) => new(titulo, x => v(x));
            public static Coluna<T> Inteiro(string titulo, Func<T, long?> v) => new(titulo, x => v(x), FormatoInteiro);
            public static Coluna<T> Decimal(string titulo, Func<T, decimal?> v) => new(titulo, x => v(x), FormatoMoeda);
            public static Coluna<T> Data(string titulo, Func<T, DateOnly?> v) => new(titulo, x => v(x), FormatoData);
        }

        /// <param name="totais">Valores da linha de totais, na ordem das colunas (null = celula vazia); omitir = sem linha.</param>
        public static byte[] Gerar<T>(string aba, IReadOnlyList<Coluna<T>> colunas, IEnumerable<T> linhas, IReadOnlyList<object?>? totais = null)
        {
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add(aba.Length > 31 ? aba[..31] : aba);

            for (var c = 0; c < colunas.Count; c++)
            {
                var h = ws.Cell(1, c + 1);
                h.Value = colunas[c].Titulo;
                h.Style.Font.Bold = true;
                h.Style.Fill.BackgroundColor = XLColor.LightGray;
            }

            var row = 2;
            foreach (var item in linhas)
            {
                for (var c = 0; c < colunas.Count; c++)
                    Escrever(ws.Cell(row, c + 1), colunas[c].Valor(item), colunas[c].Formato);
                row++;
            }

            if (totais is not null)
            {
                for (var c = 0; c < colunas.Count && c < totais.Count; c++)
                {
                    var cell = ws.Cell(row, c + 1);
                    Escrever(cell, totais[c], colunas[c].Formato);
                    cell.Style.Font.Bold = true;
                }
            }

            ws.SheetView.FreezeRows(1);
            ws.Columns().AdjustToContents();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

        private static void Escrever(IXLCell cell, object? v, string? formato)
        {
            switch (v)
            {
                case null: break;
                case DateOnly d: cell.Value = d.ToDateTime(TimeOnly.MinValue); break;
                case DateTime dt: cell.Value = dt; break;
                case decimal m: cell.Value = m; break;
                case int i: cell.Value = i; break;
                case long l: cell.Value = l; break;
                case bool b: cell.Value = b; break;
                default: cell.Value = v.ToString(); break;
            }
            if (v is not null && formato is not null) cell.Style.NumberFormat.Format = formato;
        }
    }
}
