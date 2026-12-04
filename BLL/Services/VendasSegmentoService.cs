using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class VendasSegmentoService : IVendasSegmentoService
    {
        private readonly IVendasSegmentoRepository _repo;

        public VendasSegmentoService(IVendasSegmentoRepository repo) => _repo = repo;

        public async Task<VendasSegmentoDto> GetAsync(VendasSegmentoFiltroDto filtro, CancellationToken ct)
        {
            if (filtro.DataInicio.HasValue && filtro.DataFim.HasValue && filtro.DataInicio.Value.Date > filtro.DataFim.Value.Date)
                throw new BadRequestException("Data inicial não pode ser maior que a data final.");

            var itens = await _repo.GetItensAsync(filtro, ct);
            var segmentos = itens
                .GroupBy(i => new { i.IdSegmento, i.Segmento })
                .Select(g => new VendasSegmentoResumoDto
                {
                    IdSegmento = g.Key.IdSegmento,
                    Segmento = g.Key.Segmento,
                    QtdNotas = g.Select(x => x.IdNotaFiscal).Distinct().Count(),
                    QtdClientes = g.Where(x => x.IdCliente.HasValue).Select(x => x.IdCliente).Distinct().Count(),
                    Quantidade = g.Sum(x => x.Quantidade),
                    Total = g.Sum(x => x.Total)
                })
                .OrderBy(s => s.Segmento)
                .ToList();

            return new VendasSegmentoDto
            {
                Itens = itens,
                Segmentos = segmentos,
                Totais = new VendasSegmentoTotaisDto
                {
                    QtdNotas = itens.Select(i => i.IdNotaFiscal).Distinct().Count(),
                    QtdClientes = itens.Where(i => i.IdCliente.HasValue).Select(i => i.IdCliente).Distinct().Count(),
                    QtdItens = itens.Count,
                    Quantidade = itens.Sum(i => i.Quantidade),
                    Total = itens.Sum(i => i.Total)
                }
            };
        }

        public async Task<byte[]> ExportAsync(VendasSegmentoFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetAsync(filtro, ct);
            var colunas = new List<Coluna<VendasSegmentoItemDto>>
            {
                Coluna<VendasSegmentoItemDto>.Texto("Segmento", x => x.Segmento),
                Coluna<VendasSegmentoItemDto>.Inteiro("NF", x => x.NumeroNota),
                Coluna<VendasSegmentoItemDto>.Data("Emissão", x => x.DataEmissao),
                Coluna<VendasSegmentoItemDto>.Inteiro("Cód. Cliente", x => x.IdCliente),
                Coluna<VendasSegmentoItemDto>.Texto("Cliente", x => x.Cliente),
                Coluna<VendasSegmentoItemDto>.Inteiro("Item", x => x.Item),
                Coluna<VendasSegmentoItemDto>.Texto("Código", x => x.Codigo),
                Coluna<VendasSegmentoItemDto>.Texto("Descrição", x => x.Descricao),
                Coluna<VendasSegmentoItemDto>.Decimal("Quantidade", x => x.Quantidade),
                Coluna<VendasSegmentoItemDto>.Decimal("Preço", x => x.PrecoUnitario),
                Coluna<VendasSegmentoItemDto>.Decimal("Total", x => x.Total)
            };
            var t = r.Totais;
            var totais = new object?[] { "TOTAL", t.QtdNotas, null, null, null, t.QtdItens, null, null, t.Quantidade, null, t.Total };
            return RelatorioExcel.Gerar("Vendas por Segmento", colunas, r.Itens, totais);
        }
    }
}
