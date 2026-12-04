using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IDevolucaoVendasRepository
    {
        Task<List<DevolucaoVendasItemDto>> GetItensAsync(DevolucaoVendasFiltroDto filtro, CancellationToken ct);
    }
}
