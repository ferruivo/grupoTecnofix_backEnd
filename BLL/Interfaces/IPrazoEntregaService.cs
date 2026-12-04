using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IPrazoEntregaService
    {
        Task<PrazoEntregaDto> GetAsync(PrazoEntregaFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportAsync(PrazoEntregaFiltroDto filtro, CancellationToken ct);
    }
}
