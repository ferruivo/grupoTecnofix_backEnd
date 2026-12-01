using GrupoTecnofix_Api.Dtos.Dashboard;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IDashboardService
    {
        Task<DashboardResumoDto> GetResumoAsync(CancellationToken ct);
    }
}
