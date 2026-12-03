using AutoMapper;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.TipoPagamento;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class TiposPagamentoService : ITiposPagamentoService
    {
        private readonly ITiposPagamentoRepository _repo;
        private readonly ICurrentUserService _currentUser;
        private readonly IMapper _mapper;

        public TiposPagamentoService(ITiposPagamentoRepository repo, ICurrentUserService currentUser, IMapper mapper)
        {
            _repo = repo;
            _currentUser = currentUser;
            _mapper = mapper;
        }

        public async Task<PagedResult<TipoPagamentoListDto>> GetPagedAsync(int page, int pageSize, string? search, CancellationToken ct)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;
            return await _repo.GetListPagedAsync(page, pageSize, search, ct);
        }

        public Task<List<TipoPagamentoListDto>> GetListAsync(string? search, CancellationToken ct)
            => _repo.GetListAsync(search, ct);

        public async Task<TipoPagamentoUpdateDto> GetByIdAsync(int id, CancellationToken ct)
        {
            var t = await _repo.GetByIdAsync(id, ct)
                ?? throw new KeyNotFoundException("Tipo de pagamento não encontrado.");
            return _mapper.Map<TipoPagamentoUpdateDto>(t);
        }

        public async Task<int> CreateAsync(TipoPagamentoCreateDto dto, CancellationToken ct)
        {
            dto.Descricao = dto.Descricao.Trim();
            await ValidarDescricaoAsync(dto.Descricao, null, ct);

            var tipo = _mapper.Map<TipoPagamento>(dto);
            tipo.EnsureCreationAudit(_currentUser);
            await _repo.AddAsync(tipo, ct);
            await _repo.SaveAsync(ct);
            return tipo.IdTipoPagamento;
        }

        public async Task UpdateAsync(int id, TipoPagamentoUpdateDto dto, CancellationToken ct)
        {
            var tipo = await _repo.GetByIdAsync(id, ct)
                ?? throw new KeyNotFoundException("Tipo de pagamento não encontrado.");

            dto.Descricao = dto.Descricao.Trim();
            await ValidarDescricaoAsync(dto.Descricao, id, ct);

            _mapper.Map(dto, tipo);
            tipo.EnsureUpdateAudit(_currentUser);
            await _repo.SaveAsync(ct);
        }

        public async Task<byte[]> ExportListToExcelAsync(string? search, CancellationToken ct)
        {
            var list = await _repo.GetListExcelAsync(search, ct);
            return await Task.Run(() => Helpers.ExcelExporter.ExportToExcel(list, "tipos-pagamento"), ct);
        }

        private async Task ValidarDescricaoAsync(string descricao, int? exceptId, CancellationToken ct)
        {
            if (await _repo.DescricaoExisteAsync(descricao, exceptId, ct))
                throw new ConflictException("Já existe um tipo de pagamento com esta descrição.");
        }
    }
}
