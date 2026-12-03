using System.Globalization;
using GrupoTecnofix_Api.Dtos.Financeiro;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GrupoTecnofix_Api.BLL.Templates
{
    public static class ResumoTitulosPdfBuilder
    {
        private static readonly CultureInfo Pt = GrupoTecnofix_Api.Helpers.PtBrFormat.Culture;

        private static string M(decimal v) => v.ToString("N2", Pt);

        public static byte[] Build(ResumoTitulosDto m)
        {
            var titulo = m.Receber ? "Resumo de contas a receber" : "Resumo de contas a pagar";
            var parceiro = m.Receber ? "Cliente" : "Fornecedor";
            var grupos = m.Linhas
                .GroupBy(l => new DateOnly(l.Vencimento.Year, l.Vencimento.Month, 1))
                .OrderBy(g => g.Key).ToList();

            var doc = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(20);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(t => t.FontSize(9).FontColor(Colors.Black));

                    page.Header().Column(h =>
                    {
                        h.Item().Text(titulo).SemiBold().FontSize(14);
                        h.Item().Text(m.Filtros);
                        h.Item().Text($"Emitido em {m.Hoje.ToString("dd/MM/yyyy", Pt)}").FontColor(Colors.Grey.Darken1);
                    });

                    page.Content().PaddingVertical(8).Column(col =>
                    {
                        if (m.Linhas.Count == 0)
                        {
                            col.Item().PaddingTop(20).AlignCenter().Text("Sem registros para os filtros informados.").Italic();
                            return;
                        }

                        foreach (var g in grupos)
                        {
                            col.Item().PaddingTop(8).Text($"Vencimento em {g.Key.ToString("MM/yyyy", Pt)}").SemiBold().FontSize(10);
                            col.Item().Table(t =>
                            {
                                t.ColumnsDefinition(c =>
                                {
                                    c.ConstantColumn(40);   // parcela
                                    c.ConstantColumn(90);   // documento
                                    c.RelativeColumn();     // parceiro
                                    c.ConstantColumn(70);   // vencimento
                                    c.ConstantColumn(85);   // valor original
                                    c.ConstantColumn(85);   // saldo
                                    c.ConstantColumn(65);   // status
                                });
                                t.Header(h =>
                                {
                                    foreach (var x in new[] { "Parcela", "Documento", parceiro, "Vencimento", "Valor original", "Saldo", "Status" })
                                        h.Cell().Background(Colors.Grey.Lighten3).Padding(2).Text(x).SemiBold();
                                });
                                foreach (var l in g)
                                {
                                    var cor = l.Vencido ? Colors.Red.Darken2 : Colors.Black;
                                    t.Cell().Padding(2).Text(l.NumeroParcela.ToString()).FontColor(cor);
                                    t.Cell().Padding(2).Text(l.Documento ?? "").FontColor(cor);
                                    t.Cell().Padding(2).Text(l.Parceiro).FontColor(cor);
                                    t.Cell().Padding(2).Text(l.Vencimento.ToString("dd/MM/yyyy", Pt)).FontColor(cor);
                                    t.Cell().Padding(2).AlignRight().Text(M(l.ValorOriginal)).FontColor(cor);
                                    t.Cell().Padding(2).AlignRight().Text(M(l.Saldo)).FontColor(cor);
                                    t.Cell().Padding(2).Text(l.Status).FontColor(cor);
                                }
                            });
                            col.Item().AlignRight().PaddingTop(2).Text(
                                $"Subtotal {g.Key.ToString("MM/yyyy", Pt)}: original {M(g.Sum(x => x.ValorOriginal))}   saldo {M(g.Sum(x => x.Saldo))}").SemiBold();
                        }

                        col.Item().PaddingTop(14).LineHorizontal(1);
                        col.Item().AlignRight().Text($"Total geral: original {M(m.TotalOriginal)}   saldo {M(m.TotalSaldo)}   ({m.Linhas.Count} parcelas)").SemiBold().FontSize(10);
                        col.Item().AlignRight().Text($"Vencidos (saldo): {M(m.TotalVencido)}").FontColor(Colors.Red.Darken2);
                        col.Item().AlignRight().Text($"A vencer (saldo): {M(m.TotalAVencer)}");
                        if (m.Receber)
                            col.Item().AlignRight().Text($"Parcelas pagas em dia (até 5 dias): {m.QtdPagasEmDia}   pagas com atraso (> 5 dias): {m.QtdPagasEmAtraso}   em aberto: {m.QtdEmAberto}");
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Página ");
                        x.CurrentPageNumber();
                        x.Span(" de ");
                        x.TotalPages();
                    });
                });
            });

            using var ms = new MemoryStream();
            doc.GeneratePdf(ms);
            return ms.ToArray();
        }
    }
}
