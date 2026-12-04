using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IDevolucaoVendasService
    {
        Task<DevolucaoVendasDto> GetAsync(DevolucaoVendasFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportAsync(DevolucaoVendasFiltroDto filtro, CancellationToken ct);
    }
}
