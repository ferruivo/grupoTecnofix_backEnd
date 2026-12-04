using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Inventario;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IInventarioService
    {
        Task<PagedResult<InventarioListDto>> GetPagedAsync(int page, int pageSize, InventarioFiltro filtro, CancellationToken ct);
        Task<InventarioDto> GetByIdAsync(int id, CancellationToken ct);
        Task<int> AbrirAsync(InventarioCreateDto dto, CancellationToken ct);
        Task GravarContagemAsync(int id, InventarioContagemDto dto, CancellationToken ct);
        Task<InventarioConfirmarResultDto> ConfirmarAsync(int id, CancellationToken ct);
        Task AbandonarAsync(int id, InventarioAbandonarDto? dto, CancellationToken ct);
        Task<byte[]> ExportDivergenciasAsync(int id, CancellationToken ct);
    }
}
