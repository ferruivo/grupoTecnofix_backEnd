using System.Globalization;
using GrupoTecnofix_Api.Dtos.Relatorios;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GrupoTecnofix_Api.BLL.Templates
{
    /// <summary>Layout do Certificado.rav: um certificado (pagina) por item/lote, com cabecalho, tabela ITEM/ESPECIFICACAO/VERIFICADO/DISPOSICAO e laudo.</summary>
    public static class CertificadoQualidadePdfBuilder
    {
        public static byte[] Build(CertificadoQualidadeDto dto, string? logoPath = null)
        {
            var pt = new CultureInfo("pt-BR");
            var emp = dto.Empresa;

            var doc = Document.Create(container =>
            {
                foreach (var c in dto.Certificados)
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(24);
                        page.PageColor(Colors.White);
                        page.DefaultTextStyle(t => t.FontSize(9).FontColor(Colors.Black));

                        page.Header().Column(h =>
                        {
                            h.Item().Row(row =>
                            {
                                row.RelativeColumn().Column(col =>
                                {
                                    col.Item().Text(emp.RazaoSocial).SemiBold().FontSize(10);
                                    if (!string.IsNullOrWhiteSpace(emp.Endereco)) col.Item().Text(emp.Endereco);
                                    col.Item().Text($"CNPJ: {emp.Cnpj}   I.E.: {emp.InscricaoEstadual}   Fone: {emp.Telefone}");
                                    col.Item().Text("Site : www.grupotecnofix.com.br");
                                });
                                row.ConstantColumn(150).AlignRight().Column(col =>
                                {
                                    if (!string.IsNullOrWhiteSpace(logoPath) && File.Exists(logoPath))
                                        col.Item().AlignRight().Height(34).Element(e => e.Image(logoPath, ImageScaling.FitArea));
                                });
                            });
                            h.Item().PaddingTop(8).AlignCenter().Text("CERTIFICADO DE QUALIDADE").FontSize(14).SemiBold();
                            h.Item().PaddingTop(2).LineHorizontal(1).LineColor(Colors.Black);
                        });

                        page.Content().PaddingTop(8).Column(col =>
                        {
                            col.Item().Border(1).Padding(6).Column(b =>
                            {
                                b.Item().Row(r =>
                                {
                                    r.RelativeColumn(2).Text(t => { t.Span("Cliente: ").SemiBold(); t.Span(dto.Cliente.Nome); });
                                    r.RelativeColumn().Text(t => { t.Span("CNPJ/CPF: ").SemiBold(); t.Span(dto.Cliente.CpfCnpj ?? ""); });
                                });
                                b.Item().Row(r =>
                                {
                                    r.RelativeColumn().Text(t => { t.Span("Procedência / NF: ").SemiBold(); t.Span($"{dto.Nota.NumeroNota}/{dto.Nota.Serie}"); });
                                    r.RelativeColumn().Text(t => { t.Span("Emissão: ").SemiBold(); t.Span(dto.Nota.DataEmissao.ToString("dd/MM/yyyy", pt)); });
                                    r.RelativeColumn().Text(t => { t.Span("Lote: ").SemiBold(); t.Span(c.IdLote.ToString()); });
                                });
                                b.Item().Row(r =>
                                {
                                    r.RelativeColumn().Text(t => { t.Span("Código: ").SemiBold(); t.Span(c.CodigoProduto ?? ""); });
                                    r.RelativeColumn(2).Text(t => { t.Span("Produto: ").SemiBold(); t.Span(c.DescricaoProduto ?? ""); });
                                });
                                b.Item().Row(r =>
                                {
                                    r.RelativeColumn().Text(t => { t.Span("Quantidade: ").SemiBold(); t.Span($"{c.Quantidade.ToString("0.####", pt)} {c.Unidade}"); });
                                    r.RelativeColumn().Text(t => { t.Span("Ped. cliente: ").SemiBold(); t.Span(c.PedidoCliente ?? ""); });
                                    r.RelativeColumn().Text(t => { t.Span("Fornecedor: ").SemiBold(); t.Span(c.Fornecedor ?? ""); });
                                });
                            });

                            col.Item().PaddingTop(8).Table(t =>
                            {
                                t.ColumnsDefinition(cd =>
                                {
                                    cd.ConstantColumn(35);
                                    cd.RelativeColumn(3);
                                    cd.RelativeColumn(2);
                                    cd.RelativeColumn(2);
                                    cd.ConstantColumn(80);
                                });
                                t.Header(h =>
                                {
                                    foreach (var s in new[] { "ITEM", "ESPECIFICAÇÃO", "ESPECIFICADO", "VERIFICADO", "DISPOSIÇÃO" })
                                        h.Cell().Border(1).Background(Colors.Grey.Lighten3).Padding(3).Text(s).SemiBold();
                                });
                                var i = 0;
                                foreach (var e in c.Especificacoes)
                                {
                                    i++;
                                    var espec = e.EspecMinimo.HasValue || e.EspecMaximo.HasValue
                                        ? $"{Fmt(e.EspecMinimo)} / {Fmt(e.EspecMaximo)}"
                                        : (e.EspecAproximado.HasValue ? Fmt(e.EspecAproximado) : "");
                                    var disp = e.Conforme == true ? "APROVADO" : e.Conforme == false ? "REPROVADO" : "SEM RESULTADO";
                                    t.Cell().Border(1).Padding(3).Text(i.ToString());
                                    t.Cell().Border(1).Padding(3).Text(e.Descricao);
                                    t.Cell().Border(1).Padding(3).Text(espec);
                                    t.Cell().Border(1).Padding(3).Text(e.Verificado);
                                    t.Cell().Border(1).Padding(3).Text(disp);
                                }
                            });

                            col.Item().PaddingTop(8).Border(1).Padding(6).Column(o =>
                            {
                                o.Item().Text("OBSERVAÇÃO").SemiBold();
                                o.Item().MinHeight(30).Text(c.Observacao ?? "");
                            });

                            col.Item().PaddingTop(8).Border(1).Padding(6).Row(r =>
                            {
                                r.RelativeColumn().Text(t => { t.Span("LAUDO FINAL: ").SemiBold(); t.Span(c.Laudo).SemiBold().FontSize(11); });
                                r.RelativeColumn().Text(t => { t.Span("Data da inspeção: ").SemiBold(); t.Span(c.DataInspecao?.ToString("dd/MM/yyyy", pt) ?? ""); });
                            });

                            col.Item().PaddingTop(30).Row(r =>
                            {
                                r.RelativeColumn().Column(s => { s.Item().LineHorizontal(0.5f); s.Item().AlignCenter().Text("Inspetor"); });
                                r.ConstantColumn(30);
                                r.RelativeColumn().Column(s => { s.Item().LineHorizontal(0.5f); s.Item().AlignCenter().Text("Aprovado por"); });
                            });
                        });

                        page.Footer().AlignCenter().Text(t =>
                        {
                            t.DefaultTextStyle(x => x.FontSize(8));
                            t.Span($"Emitido em {DateTime.Now:dd/MM/yyyy HH:mm}");
                        });
                    });
                }
            });

            using var ms = new MemoryStream();
            doc.GeneratePdf(ms);
            return ms.ToArray();
        }

        private static string Fmt(decimal? v) => v.HasValue ? v.Value.ToString("0.####", new CultureInfo("pt-BR")) : "-";
    }
}
