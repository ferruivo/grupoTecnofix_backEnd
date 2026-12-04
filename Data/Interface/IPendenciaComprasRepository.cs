using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IPendenciaComprasRepository
    {
        Task<List<PendenciaComprasItemDto>> GetItensAsync(PendenciaComprasFiltroDto filtro, CancellationToken ct);
    }
}
