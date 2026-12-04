using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IPendenciaComprasService
    {
        Task<PendenciaComprasDto> GetAsync(PendenciaComprasFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportAsync(PendenciaComprasFiltroDto filtro, CancellationToken ct);
    }
}
