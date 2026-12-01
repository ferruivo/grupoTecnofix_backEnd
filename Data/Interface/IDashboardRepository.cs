using GrupoTecnofix_Api.Dtos.Dashboard;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IDashboardRepository
    {
        Task<DashboardResumoDto> GetResumoAsync(CancellationToken ct);
    }
}
