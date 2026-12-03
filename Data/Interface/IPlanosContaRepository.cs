using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.PlanoConta;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IPlanosContaRepository
    {
        Task<PagedResult<PlanoContaListDto>> GetListPagedAsync(int page, int pageSize, string? search, CancellationToken ct);
        Task<List<PlanoContaListDto>> GetListAsync(string? search, CancellationToken ct);
        Task<List<PlanoContaExcelDto>> GetListExcelAsync(string? search, CancellationToken ct);
        Task<PlanoContum?> GetByIdAsync(int id, CancellationToken ct);
        Task<bool> CodigoExisteAsync(string codigo, int? exceptId, CancellationToken ct);
        Task AddAsync(PlanoContum plano, CancellationToken ct);
        Task SaveAsync(CancellationToken ct);
    }
}
