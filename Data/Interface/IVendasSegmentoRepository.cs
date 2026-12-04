using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IVendasSegmentoRepository
    {
        Task<List<VendasSegmentoItemDto>> GetItensAsync(VendasSegmentoFiltroDto filtro, CancellationToken ct);
    }
}
