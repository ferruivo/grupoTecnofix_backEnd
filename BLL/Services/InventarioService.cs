using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Inventario;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class InventarioService : IInventarioService
    {
        private readonly IInventarioRepository _repo;
        private readonly ICurrentUserService _currentUser;

        public InventarioService(IInventarioRepository repo, ICurrentUserService currentUser)
        {
            _repo = repo;
            _currentUser = currentUser;
        }

        public Task<PagedResult<InventarioListDto>> GetPagedAsync(int page, int pageSize, InventarioFiltro filtro, CancellationToken ct)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;
            return _repo.GetListPagedAsync(page, pageSize, filtro, ct);
        }

        public async Task<InventarioDto> GetByIdAsync(int id, CancellationToken ct)
            => await _repo.GetDetalheAsync(id, ct) ?? throw new KeyNotFoundException("Inventário não encontrado.");

        public Task<int> AbrirAsync(InventarioCreateDto dto, CancellationToken ct)
        {
            if (!dto.IdProduto.HasValue && !dto.IdLote.HasValue && string.IsNullOrWhiteSpace(dto.Prateleira))
                throw new ConflictException("Informe ao menos um filtro: produto, lote ou prateleira.");
            if ((dto.Observacao?.Length ?? 0) > 250) throw new ConflictException("Observação deve ter no máximo 250 caracteres.");
            return _repo.AbrirAsync(dto, _currentUser.GetUsuarioLogadoId(), ct);
        }

        public Task GravarContagemAsync(int id, InventarioContagemDto dto, CancellationToken ct)
        {
            if (dto.Itens == null || dto.Itens.Count == 0)
                throw new ConflictException("Nenhuma contagem informada.");
            return _repo.GravarContagemAsync(id, dto, _currentUser.GetUsuarioLogadoId(), ct);
        }

        public Task<InventarioConfirmarResultDto> ConfirmarAsync(int id, CancellationToken ct)
            => _repo.ConfirmarAsync(id, _currentUser.GetUsuarioLogadoId(), ct);

        public Task AbandonarAsync(int id, InventarioAbandonarDto? dto, CancellationToken ct)
        {
            if ((dto?.Motivo?.Length ?? 0) > 200) throw new ConflictException("Motivo deve ter no máximo 200 caracteres.");
            return _repo.AbandonarAsync(id, dto?.Motivo, _currentUser.GetUsuarioLogadoId(), ct);
        }

        public async Task<byte[]> ExportDivergenciasAsync(int id, CancellationToken ct)
        {
            var rows = await _repo.GetDivergenciasAsync(id, ct);
            return await Task.Run(() => Helpers.ExcelExporter.ExportToExcel(rows, "divergencias"), ct);
        }
    }
}
