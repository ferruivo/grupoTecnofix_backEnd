using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IRelatoriosService
    {
        Task<PedidosPorCidadeDto> GetPedidosPorCidadeAsync(PedidosPorCidadeFiltroDto filtro, CancellationToken ct);
        Task<List<PedidoDaCidadeDto>> GetPedidosDaCidadeAsync(int idMunicipio, PedidosPorCidadeFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportPedidosPorCidadeAsync(PedidosPorCidadeFiltroDto filtro, CancellationToken ct);
    }
}
