using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    /// <summary>
    /// Faturamento por Fornecedor (legado UFaturamentoFornecedor / rav FaturaFornecedor).
    /// Regra: soma (ValorProduto - ValorDesconto) dos itens de NF de venda no periodo, agrupada pelo fornecedor do pedido de compra
    /// do lote consumido; ordenado por total desc. Itens sem rastreio de lote formam o grupo "(Sem fornecedor / sem lote)".
    /// Divergencia do legado: legado exige periodo; aqui tambem (BadRequest). Percentual e QtdNotas/QtdItens sao acrescimos.
    /// </summary>
    public class FaturamentoFornecedorService : IFaturamentoFornecedorService
    {
        private const string SemFornecedor = "(Sem fornecedor / sem lote)";
        private readonly IFaturamentoFornecedorRepository _repo;

        public FaturamentoFornecedorService(IFaturamentoFornecedorRepository repo) => _repo = repo;

        public async Task<FaturamentoFornecedorDto> GetAsync(FaturamentoFornecedorFiltroDto filtro, CancellationToken ct)
        {
            if (!filtro.DataInicio.HasValue || !filtro.DataFim.HasValue)
                throw new BadRequestException("Informe o período.");
            if (filtro.DataInicio.Value.Date > filtro.DataFim.Value.Date)
                throw new BadRequestException("Data inicial não pode ser maior que a data final.");

            var linhas = await _repo.GetLinhasAsync(filtro, ct);
            var nomes = await _repo.GetNomesFornecedoresAsync(linhas.Where(l => l.IdFornecedor.HasValue).Select(l => l.IdFornecedor!.Value), ct);
            var totalGeral = linhas.Sum(l => l.Valor);

            var itens = linhas.GroupBy(l => l.IdFornecedor)
                .Select(g => new FaturamentoFornecedorItemDto
                {
                    IdFornecedor = g.Key,
                    Fornecedor = g.Key.HasValue ? (nomes.TryGetValue(g.Key.Value, out var nm) ? nm : $"Fornecedor {g.Key}") : SemFornecedor,
                    QtdNotas = g.Select(x => x.IdNotaFiscal).Distinct().Count(),
                    QtdItens = g.Count(),
                    Total = g.Sum(x => x.Valor),
                    Percentual = totalGeral == 0 ? 0 : Math.Round(g.Sum(x => x.Valor) / totalGeral * 100m, 2)
                })
                .OrderByDescending(x => x.Total).ThenBy(x => x.Fornecedor)
                .ToList();

            return new FaturamentoFornecedorDto
            {
                Itens = itens,
                Totais = new FaturamentoFornecedorTotaisDto
                {
                    QtdFornecedores = itens.Count(i => i.IdFornecedor.HasValue),
                    QtdNotas = linhas.Select(l => l.IdNotaFiscal).Distinct().Count(),
                    QtdItens = linhas.Count,
                    Total = totalGeral
                }
            };
        }

        public async Task<byte[]> ExportAsync(FaturamentoFornecedorFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetAsync(filtro, ct);
            var t = r.Totais;
            var colunas = new List<Coluna<FaturamentoFornecedorItemDto>>
            {
                Coluna<FaturamentoFornecedorItemDto>.Inteiro("Cód. Fornecedor", x => x.IdFornecedor),
                Coluna<FaturamentoFornecedorItemDto>.Texto("Fornecedor", x => x.Fornecedor),
                Coluna<FaturamentoFornecedorItemDto>.Inteiro("Notas", x => x.QtdNotas),
                Coluna<FaturamentoFornecedorItemDto>.Inteiro("Itens", x => x.QtdItens),
                Coluna<FaturamentoFornecedorItemDto>.Decimal("Total", x => x.Total),
                Coluna<FaturamentoFornecedorItemDto>.Decimal("%", x => x.Percentual)
            };
            var totais = new object?[] { null, "TOTAL", t.QtdNotas, t.QtdItens, t.Total, null };
            return RelatorioExcel.Gerar("Faturamento por Fornecedor", colunas, r.Itens, totais);
        }
    }
}
