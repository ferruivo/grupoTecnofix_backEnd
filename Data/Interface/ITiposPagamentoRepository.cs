using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.TipoPagamento;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface ITiposPagamentoRepository
    {
        Task<PagedResult<TipoPagamentoListDto>> GetListPagedAsync(int page, int pageSize, string? search, CancellationToken ct);
        Task<List<TipoPagamentoListDto>> GetListAsync(string? search, CancellationToken ct);
        Task<List<TipoPagamentoExcelDto>> GetListExcelAsync(string? search, CancellationToken ct);
        Task<TipoPagamento?> GetByIdAsync(int id, CancellationToken ct);
        Task<bool> DescricaoExisteAsync(string descricao, int? exceptId, CancellationToken ct);
        Task AddAsync(TipoPagamento tipo, CancellationToken ct);
        Task SaveAsync(CancellationToken ct);
    }
}
