using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Inventario;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IInventarioRepository
    {
        Task<PagedResult<InventarioListDto>> GetListPagedAsync(int page, int pageSize, InventarioFiltro filtro, CancellationToken ct);
        Task<InventarioDto?> GetDetalheAsync(int id, CancellationToken ct);
        /// <summary>Abre o inventario fotografando o saldo dos lotes filtrados. Retorna o id.</summary>
        Task<int> AbrirAsync(InventarioCreateDto dto, int? idUsuario, CancellationToken ct);
        Task GravarContagemAsync(int idInventario, InventarioContagemDto dto, int? idUsuario, CancellationToken ct);
        /// <summary>Aplica os ajustes nos lotes e marca CONFIRMADO, tudo em uma unica transacao.</summary>
        Task<InventarioConfirmarResultDto> ConfirmarAsync(int idInventario, int? idUsuario, CancellationToken ct);
        Task AbandonarAsync(int idInventario, string? motivo, int? idUsuario, CancellationToken ct);
        Task<List<InventarioExcelDto>> GetDivergenciasAsync(int idInventario, CancellationToken ct);
    }
}
