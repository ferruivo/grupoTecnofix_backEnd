using AutoMapper;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.BLL.Templates;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.NaoConformidade;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class NaoConformidadeService : INaoConformidadeService
    {
        private static readonly string[] Origens =
        {
            "AUDITORIA INTERNA", "DESVIO/CONCESSÃO", "REC. CLIENTES", "DEVOLUÇÃO CLIENTE",
            "IND. DESEMPENHO", "SISTEMA DA QUALIDADE", "FORNECEDORES", "OUTROS"
        };
        private static readonly string[] TiposAcao = { "N. C REAL", "N. C POTENCIAL", "MELHORIA", "CLIENTE" };
        private static readonly string[] Classes = { "MAIOR", "MENOR" };
        private static readonly string[] Pareceres = { "AUTORIZADO", "RECUSADO" };
        private static readonly string[] Statuses = { "ABERTA", "ENCERRADA" };

        private readonly INaoConformidadeRepository _repo;
        private readonly IEmpresaService _empresa;
        private readonly ICurrentUserService _currentUser;
        private readonly IMapper _mapper;

        public NaoConformidadeService(INaoConformidadeRepository repo, IEmpresaService empresa, ICurrentUserService currentUser, IMapper mapper)
        {
            _repo = repo;
            _empresa = empresa;
            _currentUser = currentUser;
            _mapper = mapper;
        }

        public Task<PagedResult<NaoConformidadeListDto>> GetPagedAsync(int page, int pageSize, NaoConformidadeFiltro filtro, CancellationToken ct)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;
            return _repo.GetListPagedAsync(page, pageSize, filtro, ct);
        }

        public async Task<NaoConformidadeDto> GetByIdAsync(int id, CancellationToken ct)
            => await _repo.GetDetalheAsync(id, ct) ?? throw new KeyNotFoundException("Não conformidade não encontrada.");

        public async Task<int> CreateAsync(NaoConformidadeCreateDto dto, CancellationToken ct)
        {
            await ValidarAsync(dto, ct);

            var nc = _mapper.Map<NaoConformidade>(dto);
            Normalizar(nc);
            nc.DataCadastro = DateTime.Now;
            nc.IdUsuarioCadastro = _currentUser.GetUsuarioLogadoId();
            foreach (var a in dto.Acoes.Where(a => !string.IsNullOrWhiteSpace(a.OQue)))
                nc.Acoes.Add(new NaoConformidadeAcao { OQue = a.OQue.Trim(), Como = a.Como, Quem = a.Quem, Quando = a.Quando });

            await _repo.AddAsync(nc, ct);
            await _repo.SaveAsync(ct);
            return nc.IdNaoConformidade;
        }

        public async Task UpdateAsync(int id, NaoConformidadeUpdateDto dto, CancellationToken ct)
        {
            var nc = await _repo.GetByIdAsync(id, ct) ?? throw new KeyNotFoundException("Não conformidade não encontrada.");
            await ValidarAsync(dto, ct);

            _mapper.Map(dto, nc);
            Normalizar(nc);
            nc.DataAlteracao = DateTime.Now;
            nc.IdUsuarioAlteracao = _currentUser.GetUsuarioLogadoId();

            // sincroniza plano de ação: atualiza existentes, remove ausentes, insere novos
            var recebidas = dto.Acoes.Where(a => !string.IsNullOrWhiteSpace(a.OQue)).ToList();
            var idsRecebidos = recebidas.Where(a => a.IdAcao.HasValue).Select(a => a.IdAcao!.Value).ToHashSet();
            foreach (var antiga in nc.Acoes.Where(a => !idsRecebidos.Contains(a.IdAcao)).ToList())
                _repo.RemoveAcao(antiga);
            foreach (var a in recebidas)
            {
                var existente = a.IdAcao.HasValue ? nc.Acoes.FirstOrDefault(x => x.IdAcao == a.IdAcao.Value) : null;
                if (existente is null)
                    nc.Acoes.Add(new NaoConformidadeAcao { OQue = a.OQue.Trim(), Como = a.Como, Quem = a.Quem, Quando = a.Quando });
                else
                {
                    existente.OQue = a.OQue.Trim();
                    existente.Como = a.Como;
                    existente.Quem = a.Quem;
                    existente.Quando = a.Quando;
                }
            }

            await _repo.SaveAsync(ct);
        }

        public async Task DeleteAsync(int id, CancellationToken ct)
        {
            var nc = await _repo.GetByIdAsync(id, ct) ?? throw new KeyNotFoundException("Não conformidade não encontrada.");
            _repo.Remove(nc); // ações removidas em cascata
            await _repo.SaveAsync(ct);
        }

        public async Task<byte[]> ExportListToExcelAsync(NaoConformidadeFiltro filtro, CancellationToken ct)
        {
            var list = await _repo.GetListExcelAsync(filtro, ct);
            return await Task.Run(() => Helpers.ExcelExporter.ExportToExcel(list, "nao_conformidades"), ct);
        }

        public async Task<byte[]> GeneratePdfAsync(int id, CancellationToken ct)
        {
            var nc = await GetByIdAsync(id, ct);
            var empresa = await _empresa.GetAsync("", ct);
            return NaoConformidadePdfBuilder.Build(empresa, nc, PdfService.ResolveLogoPath());
        }

        // ----- regras -----

        private async Task ValidarAsync(NaoConformidadeSaveDto dto, CancellationToken ct)
        {
            dto.TipoDestinatario = (dto.TipoDestinatario ?? "").Trim().ToUpper();
            dto.Origem = (dto.Origem ?? "").Trim().ToUpper();
            dto.Status = string.IsNullOrWhiteSpace(dto.Status) ? "ABERTA" : dto.Status.Trim().ToUpper();

            if (dto.TipoDestinatario != "C" && dto.TipoDestinatario != "F")
                throw new ConflictException("Tipo de destinatário inválido (use C = cliente ou F = fornecedor).");
            if (!Origens.Contains(dto.Origem))
                throw new ConflictException("Origem inválida.");
            if (!Statuses.Contains(dto.Status))
                throw new ConflictException("Status inválido.");
            if (!string.IsNullOrWhiteSpace(dto.TipoAcao) && !TiposAcao.Contains(dto.TipoAcao.Trim().ToUpper()))
                throw new ConflictException("Tipo de ação inválido.");
            if (!string.IsNullOrWhiteSpace(dto.Classe) && !Classes.Contains(dto.Classe.Trim().ToUpper()))
                throw new ConflictException("Classe inválida.");
            if (!string.IsNullOrWhiteSpace(dto.Parecer) && !Pareceres.Contains(dto.Parecer.Trim().ToUpper()))
                throw new ConflictException("Parecer inválido.");
            if (dto.Acoes.Any(a => !string.IsNullOrWhiteSpace(a.Como + a.Quem + a.Quando) && string.IsNullOrWhiteSpace(a.OQue)))
                throw new ConflictException("Toda ação do plano precisa do campo 'O que fazer'.");

            if (dto.IdDestinatario.HasValue && !await _repo.DestinatarioExisteAsync(dto.TipoDestinatario, dto.IdDestinatario.Value, ct))
                throw new ConflictException(dto.TipoDestinatario == "C" ? "Cliente não encontrado." : "Fornecedor não encontrado.");
            if (dto.IdLote.HasValue && !await _repo.LoteExisteAsync(dto.IdLote.Value, ct))
                throw new ConflictException("Lote não encontrado.");
        }

        private static void Normalizar(NaoConformidade nc)
        {
            nc.TipoAcao = string.IsNullOrWhiteSpace(nc.TipoAcao) ? null : nc.TipoAcao.Trim().ToUpper();
            nc.Classe = string.IsNullOrWhiteSpace(nc.Classe) ? null : nc.Classe.Trim().ToUpper();
            nc.Parecer = string.IsNullOrWhiteSpace(nc.Parecer) ? null : nc.Parecer.Trim().ToUpper();
        }
    }
}
