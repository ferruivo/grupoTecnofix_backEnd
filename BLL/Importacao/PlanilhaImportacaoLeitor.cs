using System.Globalization;
using ClosedXML.Excel;
using GrupoTecnofix_Api.Dtos.NotaFiscal;

namespace GrupoTecnofix_Api.BLL.Importacao
{
    /// <summary>Linha da planilha do despachante já convertida (percentuais em %).</summary>
    public sealed record LinhaImportacao(
        int Linha, string CodigoProduto, string Descricao, string Ncm, decimal Quantidade, NotaFiscalItemImportacaoDto Valores);

    /// <summary>
    /// Leitor da planilha de importação do despachante — mesmo layout do utilitário legado "Leitor planilha importacao"
    /// (Form1.LoadData): 1ª aba, cabeçalho na linha 1, dados a partir da linha 2 até a primeira linha vazia, 28 colunas:
    /// NR DI | ADICAO | ITEM | CODIGO | DESCRIÇÃO | PESO BRUTO | PESO LIQUIDO | NCM | QTD | VMLE | FRETE | SEGURO |
    /// VL ADUANEIRO | % II | VLR. II | BASE IPI | % IPI | VLR. IPI | Base PIS/COFINS | % PIS | VLR. PIS | % COFINS |
    /// VLR. COFINS | TAXA SISCOMEX | MARINHA MERCANTE | BASE ICMS | % ICMS | VLR. ICMS.
    /// Os percentuais (% II, % IPI, % PIS, % COFINS, % ICMS) vêm em fração e são multiplicados por 100, como no legado.
    /// Nada é recalculado: os valores do despachante vão para a NF-e; só se confere base x % = valor (tolerância 0,05).
    /// </summary>
    public static class PlanilhaImportacaoLeitor
    {
        public const int TotalColunas = 28;
        private const decimal Tolerancia = 0.05m;

        public static (List<LinhaImportacao> Linhas, List<NotaFiscalImportacaoErroDto> Erros) Ler(Stream arquivo)
        {
            var linhas = new List<LinhaImportacao>();
            var erros = new List<NotaFiscalImportacaoErroDto>();

            XLWorkbook wb;
            try { wb = new XLWorkbook(arquivo); }
            catch (Exception)
            {
                erros.Add(new NotaFiscalImportacaoErroDto { Linha = 0, Mensagem = "Arquivo inválido: envie a planilha .xlsx do despachante." });
                return (linhas, erros);
            }

            using (wb)
            {
                var ws = wb.Worksheets.First();
                var ultimaColuna = ws.LastColumnUsed()?.ColumnNumber() ?? 0;
                if (ultimaColuna < TotalColunas)
                {
                    erros.Add(new NotaFiscalImportacaoErroDto
                    {
                        Linha = 1,
                        Mensagem = $"A planilha deve ter as {TotalColunas} colunas do layout de importação (NR DI ... VLR. ICMS); encontradas {ultimaColuna}."
                    });
                    return (linhas, erros);
                }

                for (var r = 2; ; r++)
                {
                    var row = ws.Row(r);
                    if (Enumerable.Range(1, TotalColunas).All(c => row.Cell(c).IsEmpty())) break; // como o legado: para na 1ª linha vazia

                    try
                    {
                        linhas.Add(LerLinha(r, c => row.Cell(c)));
                    }
                    catch (FormatException ex)
                    {
                        erros.Add(new NotaFiscalImportacaoErroDto { Linha = r, Mensagem = ex.Message });
                    }
                }
            }

            if (linhas.Count == 0 && erros.Count == 0)
                erros.Add(new NotaFiscalImportacaoErroDto { Linha = 2, Mensagem = "Planilha sem itens." });
            return (linhas, erros);
        }

        internal static LinhaImportacao LerLinha(int r, Func<int, IXLCell> cel)
        {
            string Txt(int c) => (cel(c).GetFormattedString() ?? string.Empty).Trim();
            decimal Num(int c, string nome)
            {
                var cell = cel(c);
                if (cell.IsEmpty()) return 0m;
                if (cell.DataType == XLDataType.Number) return Convert.ToDecimal(cell.GetDouble());
                var t = Txt(c);
                if (decimal.TryParse(t, NumberStyles.Number, CultureInfo.GetCultureInfo("pt-BR"), out var v)) return v;
                if (decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out v)) return v;
                throw new FormatException($"Coluna {nome}: valor '{t}' não é numérico.");
            }
            decimal Pct(int c, string nome) => Math.Round(Num(c, nome) * 100m, 4);
            int Int(int c, string nome)
            {
                var v = Num(c, nome);
                if (v != Math.Truncate(v)) throw new FormatException($"Coluna {nome}: '{v}' deve ser inteiro.");
                return (int)v;
            }

            var di = new string(Txt(1).Where(char.IsLetterOrDigit).ToArray());
            if (di.Length == 0) throw new FormatException("Coluna NR DI vazia.");
            if (di.Length > 15) throw new FormatException($"Coluna NR DI: '{di}' maior que 15 posições.");
            var codigo = Txt(4);
            if (codigo.Length == 0) throw new FormatException("Coluna CODIGO vazia.");
            var qtd = Num(9, "QTD");
            if (qtd <= 0) throw new FormatException("Coluna QTD deve ser maior que zero.");

            var v = new NotaFiscalItemImportacaoDto
            {
                NumeroDi = di,
                Adicao = Int(2, "ADICAO"),
                SequencialAdicao = Int(3, "ITEM"),
                CodigoFabricante = codigo.Length > 60 ? codigo[..60] : codigo,
                PesoBruto = Num(6, "PESO BRUTO"),
                PesoLiquido = Num(7, "PESO LIQUIDO"),
                Vmle = R2(Num(10, "VMLE")),
                Frete = R2(Num(11, "FRETE")),
                Seguro = R2(Num(12, "SEGURO")),
                ValorAduaneiro = R2(Num(13, "VL ADUANEIRO")),
                PercentualIi = Pct(14, "% II"),
                ValorIi = R2(Num(15, "VLR. II")),
                BaseIpi = R2(Num(16, "BASE IPI")),
                PercentualIpi = Pct(17, "% IPI"),
                ValorIpi = R2(Num(18, "VLR. IPI")),
                BasePisCofins = R2(Num(19, "Base PIS/COFINS")),
                PercentualPis = Pct(20, "% PIS"),
                ValorPis = R2(Num(21, "VLR. PIS")),
                PercentualCofins = Pct(22, "% COFINS"),
                ValorCofins = R2(Num(23, "VLR. COFINS")),
                TaxaSiscomex = R2(Num(24, "TAXA SISCOMEX")),
                Afrmm = R2(Num(25, "MARINHA MERCANTE")),
                BaseIcms = R2(Num(26, "BASE ICMS")),
                PercentualIcms = Pct(27, "% ICMS"),
                ValorIcms = R2(Num(28, "VLR. ICMS"))
            };
            if (v.Adicao <= 0 || v.SequencialAdicao <= 0) throw new FormatException("Colunas ADICAO e ITEM devem ser maiores que zero.");
            if (v.BaseIpi <= 0) throw new FormatException("Coluna BASE IPI (valor do produto) deve ser maior que zero.");

            Conferir("II", v.ValorAduaneiro, v.PercentualIi, v.ValorIi);
            Conferir("IPI", v.BaseIpi, v.PercentualIpi, v.ValorIpi);
            Conferir("PIS", v.BasePisCofins, v.PercentualPis, v.ValorPis);
            Conferir("COFINS", v.BasePisCofins, v.PercentualCofins, v.ValorCofins);
            Conferir("ICMS", v.BaseIcms, v.PercentualIcms, v.ValorIcms);

            var ncm = new string(Txt(8).Where(char.IsDigit).ToArray());
            return new LinhaImportacao(r, codigo, Txt(5), ncm, qtd, v);
        }

        private static void Conferir(string tributo, decimal bc, decimal pct, decimal valor)
        {
            if (Math.Abs(R2(bc * pct / 100m) - valor) > Tolerancia)
                throw new FormatException(
                    $"{tributo}: base {bc:N2} x {pct:0.####}% não confere com o valor {valor:N2} (o percentual deve vir em fração, como 0,18).");
        }

        private static decimal R2(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
    }
}
