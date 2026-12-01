using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Helpers;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class RelatoriosService : IRelatoriosService
    {
        private readonly IRelatoriosRepository _repo;

        public RelatoriosService(IRelatoriosRepository repo) => _repo = repo;

        private static void Validar(PedidosPorCidadeFiltroDto f)
        {
            if (f.DataInicio.HasValue && f.DataFim.HasValue && f.DataInicio.Value.Date > f.DataFim.Value.Date)
                throw new BadRequestException("Data inicial não pode ser maior que a data final.");
            if (!string.IsNullOrWhiteSpace(f.Uf))
                f.Uf = f.Uf.Trim().ToUpper();
        }

        public async Task<PedidosPorCidadeDto> GetPedidosPorCidadeAsync(PedidosPorCidadeFiltroDto filtro, CancellationToken ct)
        {
            Validar(filtro);

            var cidades = await _repo.GetPedidosPorCidadeAsync(filtro, ct);
            var totalClientes = await _repo.GetTotalClientesDistintosAsync(filtro, ct);

            var valorTotal = cidades.Sum(c => c.TotalPedido);
            foreach (var c in cidades)
            {
                c.TicketMedio = c.QtdPedidos > 0 ? Math.Round(c.TotalPedido / c.QtdPedidos, 2) : 0;
                c.Percentual = valorTotal > 0 ? Math.Round(c.TotalPedido / valorTotal * 100m, 2) : 0;
            }

            return new PedidosPorCidadeDto
            {
                TotalPedidos = cidades.Sum(c => c.QtdPedidos),
                TotalClientes = totalClientes,
                ValorTotal = valorTotal,
                Cidades = cidades
            };
        }

        public Task<List<PedidoDaCidadeDto>> GetPedidosDaCidadeAsync(int idMunicipio, PedidosPorCidadeFiltroDto filtro, CancellationToken ct)
        {
            Validar(filtro);
            return _repo.GetPedidosDaCidadeAsync(idMunicipio, filtro, ct);
        }

        public async Task<byte[]> ExportPedidosPorCidadeAsync(PedidosPorCidadeFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetPedidosPorCidadeAsync(filtro, ct);
            var rows = r.Cidades.Select(c => new PedidosPorCidadeExportDto
            {
                Cidade = c.Cidade,
                UF = c.Uf,
                QtdPedidos = c.QtdPedidos,
                QtdClientes = c.QtdClientes,
                TotalProdutos = c.TotalProdutos,
                TotalPedido = c.TotalPedido,
                TicketMedio = c.TicketMedio,
                Percentual = c.Percentual
            }).ToList();
            return ExcelExporter.ExportToExcel(rows, "Pedidos por Cidade");
        }
    }
}
