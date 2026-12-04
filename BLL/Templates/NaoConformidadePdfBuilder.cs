using GrupoTecnofix_Api.Dtos.Empresa;
using GrupoTecnofix_Api.Dtos.NaoConformidade;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GrupoTecnofix_Api.BLL.Templates
{
    /// <summary>Ficha de Nao Conformidade (inspirada em Relatorios\NaoConformidade.rav do legado).</summary>
    public static class NaoConformidadePdfBuilder
    {
        private static string D(DateTime? d) => d?.ToString("dd/MM/yyyy") ?? "";
        private static string V(string? s) => string.IsNullOrWhiteSpace(s) ? "-" : s!;

        public static byte[] Build(EmpresaDto empresa, NaoConformidadeDto nc, string? logoPath = null)
        {
            var destTipo = nc.TipoDestinatario == "C" ? "Cliente" : "Fornecedor";

            var doc = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(20);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(t => t.FontSize(9).FontColor(Colors.Black));

                    page.Header().Column(h =>
                    {
                        h.Item().Row(row =>
                        {
                            row.RelativeItem().Column(col =>
                            {
                                col.Item().Text(empresa.RazaoSocial).SemiBold().FontSize(10);
                                col.Item().Text($"{empresa.Endereco}, {empresa.Numero} - {empresa.Bairro}");
                                col.Item().Text($"CNPJ: {empresa.Cnpj}   Fone: {empresa.Telefone}");
                            });
                            row.ConstantItem(175).AlignRight().Column(col =>
                            {
                                if (!string.IsNullOrWhiteSpace(logoPath) && File.Exists(logoPath))
                                    col.Item().AlignRight().Height(34).Element(e => e.Image(logoPath, ImageScaling.FitArea));
                                col.Item().AlignRight().Text($"Emitido em {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(8);
                            });
                        });

                        h.Item().PaddingVertical(6).LineHorizontal(1);
                        h.Item().AlignCenter().Text("RELATÓRIO DE NÃO CONFORMIDADE").SemiBold().FontSize(13);
                        h.Item().PaddingTop(4).Row(r =>
                        {
                            r.RelativeItem().Text(t => { t.Span("Número: ").SemiBold(); t.Span(nc.IdNaoConformidade.ToString()); });
                            r.RelativeItem().Text(t => { t.Span("Emissão: ").SemiBold(); t.Span(D(nc.DataCadastro)); });
                            r.RelativeItem().Text(t => { t.Span("Prazo: ").SemiBold(); t.Span(D(nc.Prazo)); });
                            r.RelativeItem().Text(t => { t.Span("Status: ").SemiBold(); t.Span(nc.Status); });
                        });
                        h.Item().PaddingBottom(4).LineHorizontal(0.5f);
                    });

                    page.Content().PaddingTop(6).Column(c =>
                    {
                        c.Spacing(6);

                        c.Item().Element(e => Secao(e, "Dados da não conformidade", s =>
                        {
                            s.Item().Row(r =>
                            {
                                Campo(r, "Origem", nc.Origem);
                                Campo(r, "Tipo de ação", V(nc.TipoAcao));
                                Campo(r, "Classe", V(nc.Classe));
                            });
                            s.Item().Row(r =>
                            {
                                Campo(r, destTipo, V(nc.DestinatarioNome), 2);
                                Campo(r, "NF", nc.Nf?.ToString() ?? "-");
                            });
                            s.Item().Row(r =>
                            {
                                Campo(r, "Lote", nc.IdLote?.ToString() ?? "-");
                                Campo(r, "Produto", nc.IdLote.HasValue ? $"{nc.LoteProdutoCodigo} - {nc.LoteProdutoDescricao}" : "-", 2);
                                Campo(r, "Qtd.", nc.Qtd?.ToString("N2") ?? "-");
                            });
                            s.Item().Row(r =>
                            {
                                Campo(r, "Recorrência", nc.Recorrencia ? "SIM" : "NÃO");
                                Campo(r, "Nº ocorrência anterior", V(nc.NumOcorrenciaAnterior));
                                Campo(r, "Setor", V(nc.SetorPreenchimento));
                            });
                        }));

                        c.Item().Element(e => Secao(e, "Descrição da não conformidade, melhoria ou desvio", s =>
                            s.Item().Text(V(nc.Descricao))));

                        c.Item().Element(e => Secao(e, "Parecer do cliente", s =>
                            s.Item().Row(r =>
                            {
                                Campo(r, "Parecer", V(nc.Parecer));
                                Campo(r, "Qtd.", nc.QtdParecer?.ToString("N2") ?? "-");
                                Campo(r, "Autorizado por", V(nc.AutorizadoPor));
                                Campo(r, "Data aut.", V(D(nc.DtAutorizacao)));
                            })));

                        c.Item().Element(e => Secao(e, "Contenção", s => s.Item().Text(V(nc.Contencao))));

                        c.Item().Element(e => Secao(e, "Análise das causas (6M)", s =>
                        {
                            s.Item().Row(r => { Campo(r, "Mão de obra", V(nc.MaoObra)); Campo(r, "Máquina", V(nc.Maquina)); });
                            s.Item().Row(r => { Campo(r, "Método", V(nc.Metodo)); Campo(r, "Meio ambiente", V(nc.MeioAmbiente)); });
                            s.Item().Row(r => { Campo(r, "Materiais", V(nc.Materiais)); Campo(r, "Medição", V(nc.Medicao)); });
                        }));

                        c.Item().Element(e => Secao(e, "Plano de ação", s =>
                        {
                            if (nc.Acoes.Count == 0) { s.Item().Text("Nenhuma ação registrada."); return; }
                            s.Item().Table(t =>
                            {
                                t.ColumnsDefinition(cd =>
                                {
                                    cd.RelativeColumn(3); cd.RelativeColumn(3); cd.RelativeColumn(2); cd.RelativeColumn(1.4f);
                                });
                                t.Header(hd =>
                                {
                                    foreach (var tx in new[] { "O QUE FAZER?", "COMO?", "QUEM?", "QUANDO?" })
                                        hd.Cell().Background(Colors.Grey.Lighten3).Border(0.5f).Padding(3).Text(tx).SemiBold().FontSize(8);
                                });
                                foreach (var a in nc.Acoes)
                                {
                                    t.Cell().Border(0.5f).Padding(3).Text(V(a.OQue));
                                    t.Cell().Border(0.5f).Padding(3).Text(V(a.Como));
                                    t.Cell().Border(0.5f).Padding(3).Text(V(a.Quem));
                                    t.Cell().Border(0.5f).Padding(3).Text(V(a.Quando));
                                }
                            });
                        }));

                        c.Item().Element(e => Secao(e, "Análise da eficácia", s =>
                        {
                            s.Item().Text(V(nc.AnaliseEficacia));
                            s.Item().PaddingTop(2).Text(t => { t.Span("Data da verificação: ").SemiBold(); t.Span(V(D(nc.DataVerificacaoEficacia))); });
                        }));
                    });

                    page.Footer().AlignCenter().Text(t =>
                    {
                        t.DefaultTextStyle(x => x.FontSize(8));
                        t.Span("Página "); t.CurrentPageNumber(); t.Span(" / "); t.TotalPages();
                    });
                });
            });

            using var ms = new MemoryStream();
            doc.GeneratePdf(ms);
            return ms.ToArray();
        }

        private static void Secao(IContainer e, string titulo, Action<ColumnDescriptor> body)
        {
            e.Border(0.5f).Column(col =>
            {
                col.Item().Background(Colors.Grey.Lighten3).Padding(3).Text(titulo).SemiBold();
                col.Item().Padding(4).Column(body);
            });
        }

        private static void Campo(RowDescriptor r, string label, string valor, float peso = 1)
        {
            r.RelativeItem(peso).PaddingBottom(2).Column(c =>
            {
                c.Item().Text(label).FontSize(7).FontColor(Colors.Grey.Darken2);
                c.Item().Text(valor);
            });
        }
    }
}
