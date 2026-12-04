using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class FaturamentoEstadoService : IFaturamentoEstadoService
    {
        private readonly IFaturamentoEstadoRepository _repo;

        public FaturamentoEstadoService(IFaturamentoEstadoRepository repo) => _repo = repo;

        public async Task<FaturamentoEstadoDto> GetAsync(FaturamentoEstadoFiltroDto filtro, CancellationToken ct)
        {
            if (filtro.DataInicio.HasValue && filtro.DataFim.HasValue && filtro.DataInicio.Value.Date > filtro.DataFim.Value.Date)
                throw new BadRequestException("Data inicial não pode ser maior que a data final.");

            var notas = await _repo.GetNotasAsync(filtro, ct);
            var totalNota = notas.Sum(n => n.ValorNota);
            var itens = notas
                .GroupBy(n => n.Uf)
                .Select(g =>
                {
                    var valor = g.Sum(x => x.ValorNota);
                    return new FaturamentoEstadoItemDto
                    {
                        Uf = g.Key,
                        QtdNotas = g.Count(),
                        QtdClientes = g.Select(x => x.IdCliente).Distinct().Count(),
                        ValorProdutos = g.Sum(x => x.ValorProdutos),
                        ValorNota = valor,
                        Percentual = totalNota == 0 ? 0 : Math.Round(valor / totalNota * 100, 2)
                    };
                })
                .OrderByDescending(i => i.ValorNota).ThenBy(i => i.Uf)
                .ToList();

            return new FaturamentoEstadoDto
            {
                Itens = itens,
                Totais = new FaturamentoEstadoTotaisDto
                {
                    QtdUfs = itens.Count,
                    QtdNotas = notas.Count,
                    QtdClientes = notas.Select(n => n.IdCliente).Distinct().Count(),
                    ValorProdutos = notas.Sum(n => n.ValorProdutos),
                    ValorNota = totalNota
                }
            };
        }

        public async Task<byte[]> ExportAsync(FaturamentoEstadoFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetAsync(filtro, ct);
            var t = r.Totais;
            var colunas = new List<Coluna<FaturamentoEstadoItemDto>>
            {
                Coluna<FaturamentoEstadoItemDto>.Texto("UF", x => x.Uf),
                Coluna<FaturamentoEstadoItemDto>.Inteiro("Notas", x => x.QtdNotas),
                Coluna<FaturamentoEstadoItemDto>.Inteiro("Clientes", x => x.QtdClientes),
                Coluna<FaturamentoEstadoItemDto>.Decimal("Produtos", x => x.ValorProdutos),
                Coluna<FaturamentoEstadoItemDto>.Decimal("Valor NF", x => x.ValorNota),
                Coluna<FaturamentoEstadoItemDto>.Decimal("%", x => x.Percentual)
            };
            var totais = new object?[] { "TOTAL", t.QtdNotas, t.QtdClientes, t.ValorProdutos, t.ValorNota, t.ValorNota == 0 ? 0m : 100m };
            return RelatorioExcel.Gerar("Faturamento por Estado", colunas, r.Itens, totais);
        }
    }
}
