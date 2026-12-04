using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IPendenciaVendasService
    {
        Task<PendenciaVendasDto> GetAsync(PendenciaVendasFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportAsync(PendenciaVendasFiltroDto filtro, CancellationToken ct);
    }
}
