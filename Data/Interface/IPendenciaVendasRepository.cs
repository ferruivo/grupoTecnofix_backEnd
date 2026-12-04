using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IPendenciaVendasRepository
    {
        Task<List<PendenciaVendasItemDto>> GetItensAsync(PendenciaVendasFiltroDto filtro, CancellationToken ct);
    }
}
