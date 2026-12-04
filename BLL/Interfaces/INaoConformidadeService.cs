using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.NaoConformidade;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface INaoConformidadeService
    {
        Task<PagedResult<NaoConformidadeListDto>> GetPagedAsync(int page, int pageSize, NaoConformidadeFiltro filtro, CancellationToken ct);
        Task<NaoConformidadeDto> GetByIdAsync(int id, CancellationToken ct);
        Task<int> CreateAsync(NaoConformidadeCreateDto dto, CancellationToken ct);
        Task UpdateAsync(int id, NaoConformidadeUpdateDto dto, CancellationToken ct);
        Task DeleteAsync(int id, CancellationToken ct);
        Task<byte[]> ExportListToExcelAsync(NaoConformidadeFiltro filtro, CancellationToken ct);
        Task<byte[]> GeneratePdfAsync(int id, CancellationToken ct);
    }
}
