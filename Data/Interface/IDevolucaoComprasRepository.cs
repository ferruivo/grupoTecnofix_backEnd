using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IDevolucaoComprasRepository
    {
        Task<List<DevolucaoComprasItemDto>> GetItensAsync(DevolucaoComprasFiltroDto filtro, CancellationToken ct);
    }
}
