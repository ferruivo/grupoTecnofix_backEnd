using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IRelatoriosRepository
    {
        Task<List<PedidosPorCidadeItemDto>> GetPedidosPorCidadeAsync(PedidosPorCidadeFiltroDto filtro, CancellationToken ct);
        Task<int> GetTotalClientesDistintosAsync(PedidosPorCidadeFiltroDto filtro, CancellationToken ct);
        Task<List<PedidoDaCidadeDto>> GetPedidosDaCidadeAsync(int idMunicipio, PedidosPorCidadeFiltroDto filtro, CancellationToken ct);
    }
}
