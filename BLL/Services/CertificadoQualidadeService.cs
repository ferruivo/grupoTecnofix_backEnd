using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.BLL.Templates;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Services
{
    /// <summary>
    /// Certificado de Qualidade por NF (legado UCertificado + Certificado.rav). Um certificado por item da NF x lote consumido,
    /// somente para lotes com inspecao. Itens sem lote ou lotes sem inspecao (ex.: oriundos de transferencia) vao em SemCertificado
    /// (o legado so os listava num ShowMessage).
    /// </summary>
    public class CertificadoQualidadeService : ICertificadoQualidadeService
    {
        private readonly ICertificadoQualidadeRepository _repo;

        public CertificadoQualidadeService(ICertificadoQualidadeRepository repo) => _repo = repo;

        public async Task<CertificadoQualidadeDto> GetAsync(CertificadoQualidadeFiltroDto f, CancellationToken ct)
        {
            if (f.IdNotaFiscal is null && f.NumeroNota is null)
                throw new BadRequestException("Informe a nota fiscal (idNotaFiscal ou numeroNota).");

            var bruto = await _repo.GetAsync(f, ct) ?? throw new BadRequestException("Nota fiscal não encontrada.");

            var dto = new CertificadoQualidadeDto { Nota = bruto.Nota, Empresa = bruto.Empresa, Cliente = bruto.Cliente };

            foreach (var it in bruto.Itens)
            {
                if (it.Lotes.Count == 0)
                {
                    dto.SemCertificado.Add(new CertificadoSemCertificadoDto
                    {
                        ItemNota = it.ItemNota, CodigoProduto = it.CodigoProduto, DescricaoProduto = it.DescricaoProduto,
                        Motivo = "Item sem consumo de lote vinculado."
                    });
                    continue;
                }

                foreach (var l in it.Lotes)
                {
                    if (!l.Inspecoes.Any(x => x.Inspecionada))
                    {
                        dto.SemCertificado.Add(new CertificadoSemCertificadoDto
                        {
                            ItemNota = it.ItemNota, CodigoProduto = it.CodigoProduto, DescricaoProduto = it.DescricaoProduto,
                            IdLote = l.IdLote, Motivo = "Lote sem inspeção (ex.: oriundo de transferência)."
                        });
                        continue;
                    }

                    var cert = new CertificadoLoteDto
                    {
                        ItemNota = it.ItemNota, IdProduto = it.IdProduto, CodigoProduto = it.CodigoProduto,
                        DescricaoProduto = it.DescricaoProduto, PedidoCliente = it.PedidoCliente,
                        Quantidade = l.Quantidade, Unidade = it.Unidade, IdLote = l.IdLote,
                        Fornecedor = l.Fornecedor, DataEntradaLote = l.DataEntrada, CertificadoFornecedor = l.Certificado,
                        DataInspecao = l.Inspecoes.Max(x => x.DataCadastro),
                        Observacao = string.Join(" | ", l.Inspecoes.Where(x => !string.IsNullOrWhiteSpace(x.Observacao))
                            .Select(x => $"{x.Descricao}: {x.Observacao}").Distinct())
                    };
                    if (cert.Observacao == "") cert.Observacao = null;

                    foreach (var x in l.Inspecoes) cert.Especificacoes.Add(Avaliar(x));

                    cert.Laudo = cert.Especificacoes.Any(e => e.Conforme == false) ? "REPROVADO"
                        : cert.Especificacoes.Any(e => e.SemResultado) ? "PENDENTE" : "APROVADO";
                    dto.Certificados.Add(cert);
                }
            }

            return dto;
        }

        public async Task<byte[]> GetPdfAsync(CertificadoQualidadeFiltroDto f, CancellationToken ct)
        {
            var dto = await GetAsync(f, ct);
            if (dto.Certificados.Count == 0)
            {
                var motivo = dto.SemCertificado.Count > 0
                    ? " " + string.Join("; ", dto.SemCertificado.Select(s => $"item {s.ItemNota}" + (s.IdLote.HasValue ? $" lote {s.IdLote}" : "") + ": " + s.Motivo))
                    : "";
                throw new BadRequestException("Nota fiscal sem lote com inspeção disponível." + motivo);
            }
            return CertificadoQualidadePdfBuilder.Build(dto, ResolveLogoPath());
        }

        /// <summary>
        /// Conforme: minimo medido &gt;= minimo da especificacao e maximo medido &lt;= maximo da especificacao;
        /// se so houver valor aproximado medido, ele deve cair dentro da faixa; aproximado da especificacao exige igualdade.
        /// Sem resultado medido -> SemResultado (Conforme nulo). Sem faixa especificada a comparar -> conforme.
        /// </summary>
        internal static CertificadoEspecificacaoDto Avaliar(CertificadoBrutoInspecaoDto x)
        {
            var e = new CertificadoEspecificacaoDto
            {
                IdEspecificacao = x.IdEspecificacao, Descricao = x.Descricao, Observacao = x.Observacao,
                EspecMinimo = DecimalTexto.Parse(x.EspecMinimo), EspecMaximo = DecimalTexto.Parse(x.EspecMaximo),
                EspecAproximado = DecimalTexto.Parse(x.EspecAproximado),
                MedidoMinimo = DecimalTexto.Parse(x.Minimo), MedidoMaximo = DecimalTexto.Parse(x.Maximo),
                MedidoAproximado = DecimalTexto.Parse(x.Aproximado)
            };

            var temMedido = e.MedidoMinimo.HasValue || e.MedidoMaximo.HasValue || e.MedidoAproximado.HasValue;
            if (!x.Inspecionada || !temMedido)
            {
                e.SemResultado = true;
                e.Verificado = "";
                return e;
            }

            e.Verificado = e.MedidoMinimo.HasValue || e.MedidoMaximo.HasValue
                ? $"{Fmt(e.MedidoMinimo)} / {Fmt(e.MedidoMaximo)}"
                : Fmt(e.MedidoAproximado);

            var ok = true;
            if (e.EspecMinimo.HasValue)
            {
                var v = e.MedidoMinimo ?? e.MedidoAproximado;
                if (v.HasValue && v.Value < e.EspecMinimo.Value) ok = false;
            }
            if (e.EspecMaximo.HasValue)
            {
                var v = e.MedidoMaximo ?? e.MedidoAproximado;
                if (v.HasValue && v.Value > e.EspecMaximo.Value) ok = false;
            }
            if (e.EspecAproximado.HasValue && e.MedidoAproximado.HasValue && e.MedidoAproximado.Value != e.EspecAproximado.Value)
                ok = false;

            e.Conforme = ok;
            return e;
        }

        private static string Fmt(decimal? v) => v.HasValue ? v.Value.ToString("0.####", new System.Globalization.CultureInfo("pt-BR")) : "-";

        private static string? ResolveLogoPath()
        {
            var baseDir = AppContext.BaseDirectory ?? Directory.GetCurrentDirectory();
            var current = Directory.GetCurrentDirectory();
            var candidates = new[]
            {
                Path.Combine(baseDir, "Utils", "Logo.png"), Path.Combine(baseDir, "Utils", "logo.png"),
                Path.Combine(baseDir, "wwwroot", "images", "logo.png"), Path.Combine(baseDir, "wwwroot", "logo.png"),
                Path.Combine(current, "Utils", "Logo.png"), Path.Combine(current, "Utils", "logo.png"),
                Path.Combine(current, "wwwroot", "images", "logo.png"), Path.Combine(current, "wwwroot", "logo.png")
            };
            foreach (var c in candidates)
            {
                try { if (File.Exists(c)) return c; } catch { }
            }
            return null;
        }
    }
}
