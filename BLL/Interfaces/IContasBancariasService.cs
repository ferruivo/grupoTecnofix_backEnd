using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.ContaBancaria;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IContasBancariasService
    {
        Task<PagedResult<ContaBancariaListDto>> GetPagedAsync(int page, int pageSize, string? search, CancellationToken ct);
        Task<List<ContaBancariaListDto>> GetListAsync(string? search, CancellationToken ct);
        Task<ContaBancariaUpdateDto> GetByIdAsync(int id, CancellationToken ct);
        Task<ContaBancarium> GetContaPadraoAsync(int idEmpresa, CancellationToken ct = default);
        Task<int> CreateAsync(ContaBancariaCreateDto dto, CancellationToken ct);
        Task UpdateAsync(int id, ContaBancariaUpdateDto dto, CancellationToken ct);
        Task UpdateSequenciaRemessaAsync(int id, int proximaSequencia, CancellationToken ct);
        Task<byte[]> ExportListToExcelAsync(string? search, CancellationToken ct);
    }
}
