using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.TipoPagamento;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface ITiposPagamentoService
    {
        Task<PagedResult<TipoPagamentoListDto>> GetPagedAsync(int page, int pageSize, string? search, CancellationToken ct);
        Task<List<TipoPagamentoListDto>> GetListAsync(string? search, CancellationToken ct);
        Task<TipoPagamentoUpdateDto> GetByIdAsync(int id, CancellationToken ct);
        Task<int> CreateAsync(TipoPagamentoCreateDto dto, CancellationToken ct);
        Task UpdateAsync(int id, TipoPagamentoUpdateDto dto, CancellationToken ct);
        Task<byte[]> ExportListToExcelAsync(string? search, CancellationToken ct);
    }
}
