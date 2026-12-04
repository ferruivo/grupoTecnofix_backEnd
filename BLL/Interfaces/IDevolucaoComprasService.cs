using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IDevolucaoComprasService
    {
        Task<DevolucaoComprasDto> GetAsync(DevolucaoComprasFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportAsync(DevolucaoComprasFiltroDto filtro, CancellationToken ct);
    }
}
