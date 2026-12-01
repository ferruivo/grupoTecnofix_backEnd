using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Dashboard;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly IDashboardRepository _repo;

        public DashboardService(IDashboardRepository repo) => _repo = repo;

        public Task<DashboardResumoDto> GetResumoAsync(CancellationToken ct) => _repo.GetResumoAsync(ct);
    }
}
