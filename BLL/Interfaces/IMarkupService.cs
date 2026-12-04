using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IMarkupService
    {
        Task<MarkupDto> GetPeriodoAsync(MarkupFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportPeriodoAsync(MarkupFiltroDto filtro, CancellationToken ct);
        Task<MarkupAnualDto> GetAnualAsync(MarkupAnualFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportAnualAsync(MarkupAnualFiltroDto filtro, CancellationToken ct);
    }
}
