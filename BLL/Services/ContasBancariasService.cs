using AutoMapper;
using GrupoTecnofix_Api.BLL.Cobranca;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.ContaBancaria;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class ContasBancariasService : IContasBancariasService
    {
        private static readonly string[] Estrategias = { "NF_PARCELA", "SEQUENCIAL" };

        private readonly IContasBancariasRepository _repo;
        private readonly ICurrentUserService _currentUser;
        private readonly IMapper _mapper;

        public ContasBancariasService(IContasBancariasRepository repo, ICurrentUserService currentUser, IMapper mapper)
        {
            _repo = repo;
            _currentUser = currentUser;
            _mapper = mapper;
        }

        public async Task<PagedResult<ContaBancariaListDto>> GetPagedAsync(int page, int pageSize, string? search, CancellationToken ct)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;
            return await _repo.GetListPagedAsync(page, pageSize, search, ct);
        }

        public Task<List<ContaBancariaListDto>> GetListAsync(string? search, CancellationToken ct)
            => _repo.GetListAsync(search, ct);

        public async Task<ContaBancariaUpdateDto> GetByIdAsync(int id, CancellationToken ct)
        {
            var c = await _repo.GetByIdAsync(id, ct)
                ?? throw new KeyNotFoundException("Conta bancária não encontrada.");
            return _mapper.Map<ContaBancariaUpdateDto>(c);
        }

        public async Task<ContaBancarium> GetContaPadraoAsync(int idEmpresa, CancellationToken ct = default)
            => await _repo.GetPadraoAsync(idEmpresa, ct)
               ?? throw new KeyNotFoundException("Nenhuma conta bancária padrão cadastrada para a empresa.");

        public async Task<int> CreateAsync(ContaBancariaCreateDto dto, CancellationToken ct)
        {
            Validar(dto.Provedor, dto.EstrategiaNossoNumero, dto.ProximaSequenciaRemessa);

            await ValidarEmpresaAsync(dto.IdEmpresa, ct);

            // Retry-safe: a entidade e mapeada/criada DENTRO do delegate (apos ChangeTracker.Clear()); nova tentativa nao reaproveita
            // instancia Added da tentativa anterior.
            var idCriado = 0;
            await _repo.ExecuteInTransactionAsync(async () =>
            {
                _repo.ResetTracking();
                var conta = _mapper.Map<ContaBancarium>(dto);
                conta.EnsureCreationAudit(_currentUser);

                if (conta.Padrao)
                    await _repo.ClearPadraoAsync(conta.IdEmpresa, null, ct);

                await _repo.AddAsync(conta, ct);
                await _repo.SaveAsync(ct);
                idCriado = conta.IdContaBancaria;
            }, ct);

            return idCriado;
        }

        public async Task UpdateAsync(int id, ContaBancariaUpdateDto dto, CancellationToken ct)
        {
            if (await _repo.GetByIdAsync(id, ct) == null)
                throw new KeyNotFoundException("Conta bancária não encontrada.");

            Validar(dto.Provedor, dto.EstrategiaNossoNumero, null);
            await ValidarEmpresaAsync(dto.IdEmpresa, ct);

            // Retry-safe: a conta e RECARREGADA dentro do delegate (apos ChangeTracker.Clear()), nunca mutada a partir de leitura externa.
            await _repo.ExecuteInTransactionAsync(async () =>
            {
                _repo.ResetTracking();
                var conta = await _repo.GetByIdAsync(id, ct)
                    ?? throw new KeyNotFoundException("Conta bancária não encontrada.");
                if (dto.Padrao)
                    await _repo.ClearPadraoAsync(dto.IdEmpresa, id, ct);

                _mapper.Map(dto, conta);
                conta.EnsureUpdateAudit(_currentUser);
                await _repo.SaveAsync(ct);
            }, ct);
        }

        public async Task UpdateSequenciaRemessaAsync(int id, int proximaSequencia, CancellationToken ct)
        {
            if (proximaSequencia < 1)
                throw new BadRequestException("ProximaSequenciaRemessa deve ser maior ou igual a 1.");

            var conta = await _repo.GetByIdAsync(id, ct)
                ?? throw new KeyNotFoundException("Conta bancária não encontrada.");

            conta.ProximaSequenciaRemessa = proximaSequencia;
            conta.EnsureUpdateAudit(_currentUser);
            await _repo.SaveAsync(ct);
        }

        public async Task<byte[]> ExportListToExcelAsync(string? search, CancellationToken ct)
        {
            var list = await _repo.GetListExcelAsync(search, ct);
            return await Task.Run(() => Helpers.ExcelExporter.ExportToExcel(list, "contas-bancarias"), ct);
        }

        private async Task ValidarEmpresaAsync(int idEmpresa, CancellationToken ct)
        {
            if (!await _repo.EmpresaExisteAsync(idEmpresa, ct))
                throw new BadRequestException("Empresa não encontrada.");
        }

        private static void Validar(string provedor, string estrategia, int? sequencia)
        {
            if (!ProvedoresCobranca.IsValido(provedor))
                throw new BadRequestException($"Provedor inválido. Válidos: {string.Join(", ", ProvedoresCobranca.Todos)}.");
            if (!Estrategias.Contains(estrategia))
                throw new BadRequestException($"EstrategiaNossoNumero inválida. Válidas: {string.Join(", ", Estrategias)}.");
            if (sequencia is < 1)
                throw new BadRequestException("ProximaSequenciaRemessa deve ser maior ou igual a 1.");
        }
    }
}
