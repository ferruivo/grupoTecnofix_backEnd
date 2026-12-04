using GrupoTecnofix_Api.Dtos.Relatorios;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IGraficosVendasService
    {
        Task<GraficoVendasMesDto> GetPorMesAsync(GraficoVendasMesFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportPorMesAsync(GraficoVendasMesFiltroDto filtro, CancellationToken ct);
        Task<GraficoVendasClienteDto> GetPorClienteAsync(GraficoVendasClienteFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportPorClienteAsync(GraficoVendasClienteFiltroDto filtro, CancellationToken ct);
        Task<GraficoVendasClientePeriodosDto> GetClientePeriodosAsync(GraficoVendasClientePeriodosFiltroDto filtro, CancellationToken ct);
        Task<byte[]> ExportClientePeriodosAsync(GraficoVendasClientePeriodosFiltroDto filtro, CancellationToken ct);
    }
}
