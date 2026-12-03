using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.PlanoConta;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IPlanosContaService
    {
        Task<PagedResult<PlanoContaListDto>> GetPagedAsync(int page, int pageSize, string? search, CancellationToken ct);
        Task<List<PlanoContaListDto>> GetListAsync(string? search, CancellationToken ct);
        Task<PlanoContaUpdateDto> GetByIdAsync(int id, CancellationToken ct);
        Task<int> CreateAsync(PlanoContaCreateDto dto, CancellationToken ct);
        Task UpdateAsync(int id, PlanoContaUpdateDto dto, CancellationToken ct);
        Task<byte[]> ExportListToExcelAsync(string? search, CancellationToken ct);
    }
}
