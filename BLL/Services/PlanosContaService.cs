using AutoMapper;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.PlanoConta;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class PlanosContaService : IPlanosContaService
    {
        private static readonly string[] Naturezas = { "F", "V", "I" };
        private const byte NivelMaximo = 3;

        private readonly IPlanosContaRepository _repo;
        private readonly ICurrentUserService _currentUser;
        private readonly IMapper _mapper;

        public PlanosContaService(IPlanosContaRepository repo, ICurrentUserService currentUser, IMapper mapper)
        {
            _repo = repo;
            _currentUser = currentUser;
            _mapper = mapper;
        }

        public async Task<PagedResult<PlanoContaListDto>> GetPagedAsync(int page, int pageSize, string? search, CancellationToken ct)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;
            return await _repo.GetListPagedAsync(page, pageSize, search, ct);
        }

        public Task<List<PlanoContaListDto>> GetListAsync(string? search, CancellationToken ct)
            => _repo.GetListAsync(search, ct);

        public async Task<PlanoContaUpdateDto> GetByIdAsync(int id, CancellationToken ct)
        {
            var p = await _repo.GetByIdAsync(id, ct)
                ?? throw new KeyNotFoundException("Plano de contas não encontrado.");
            return _mapper.Map<PlanoContaUpdateDto>(p);
        }

        public async Task<int> CreateAsync(PlanoContaCreateDto dto, CancellationToken ct)
        {
            dto.Codigo = dto.Codigo.Trim();
            dto.Natureza = dto.Natureza.Trim().ToUpperInvariant();
            if (!Naturezas.Contains(dto.Natureza))
                throw new BadRequestException("Natureza inválida. Válidas: F, V, I.");

            byte nivel = 1;
            if (dto.IdPai is not null)
            {
                var pai = await _repo.GetByIdAsync(dto.IdPai.Value, ct)
                    ?? throw new BadRequestException("Plano de contas pai não encontrado.");
                if (pai.Natureza != dto.Natureza)
                    throw new BadRequestException("A natureza do plano filho deve ser igual à do pai.");
                if (pai.Nivel >= NivelMaximo)
                    throw new BadRequestException($"Nível máximo ({NivelMaximo}) excedido.");
                nivel = (byte)(pai.Nivel + 1);
            }

            await ValidarCodigoAsync(dto.Codigo, null, ct);

            var plano = _mapper.Map<PlanoContum>(dto);
            plano.Nivel = nivel;
            plano.EnsureCreationAudit(_currentUser);
            await _repo.AddAsync(plano, ct);
            await _repo.SaveAsync(ct);
            return plano.IdPlanoConta;
        }

        public async Task UpdateAsync(int id, PlanoContaUpdateDto dto, CancellationToken ct)
        {
            var plano = await _repo.GetByIdAsync(id, ct)
                ?? throw new KeyNotFoundException("Plano de contas não encontrado.");

            dto.Codigo = dto.Codigo.Trim();
            await ValidarCodigoAsync(dto.Codigo, id, ct);

            _mapper.Map(dto, plano);
            plano.EnsureUpdateAudit(_currentUser);
            await _repo.SaveAsync(ct);
        }

        public async Task<byte[]> ExportListToExcelAsync(string? search, CancellationToken ct)
        {
            var list = await _repo.GetListExcelAsync(search, ct);
            return await Task.Run(() => Helpers.ExcelExporter.ExportToExcel(list, "plano-contas"), ct);
        }

        private async Task ValidarCodigoAsync(string codigo, int? exceptId, CancellationToken ct)
        {
            if (await _repo.CodigoExisteAsync(codigo, exceptId, ct))
                throw new ConflictException("Já existe um plano de contas com este código.");
        }
    }
}
