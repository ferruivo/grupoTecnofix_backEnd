using AutoMapper;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Cliente;
using GrupoTecnofix_Api.Dtos.Municipios;
using GrupoTecnofix_Api.Dtos.TipoDocumento;
using GrupoTecnofix_Api.Dtos.Transportadoras;
using GrupoTecnofix_Api.Dtos.Vendedor;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class ClientesService : IClientesService
    {
        private readonly IClientesRepository _repo;
        
       
        private readonly ICurrentUserService _currentUser;
        private readonly IMapper _mapper;

        public ClientesService(IClientesRepository repo, ICurrentUserService currentUser, IMapper mapper)
        {
            _repo = repo;
            _currentUser = currentUser;
            _mapper = mapper;
        }

        public async Task<PagedResult<ClienteListDto>> GetPagedAsync(int page, int pageSize, string? search, CancellationToken ct)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;

            return await _repo.GetListPagedAsync(page, pageSize, search, ct);
        }

        public async Task<ClienteDto?> GetByIdAsync(int id, CancellationToken ct)
        {
            var c = await _repo.GetClienteDtoByIdAsync(id, ct);
            if (c is null) throw new KeyNotFoundException("Cliente não encontrado.");

            return c;
        }

        public async Task<int> CreateAsync(ClienteCreateUpdate dto, CancellationToken ct)
        {
            await ValidarCondicaoPagamentoAsync(dto, ct);
            await ValidarDocumentoDuplicadoAsync(dto, null, ct);

            var cli = _mapper.Map<Cliente>(dto);
            cli.EnsureCreationAudit(_currentUser);

            await _repo.AddAsync(cli, ct);
            await _repo.SaveAsync(ct);

            return cli.IdCliente;
        }

        public async Task UpdateAsync(int id, ClienteCreateUpdate dto, CancellationToken ct)
        {
            var c = await _repo.GetByIdAsync(id, ct);
            if (c is null) throw new KeyNotFoundException("Cliente não encontrado.");

            await ValidarCondicaoPagamentoAsync(dto, ct);
            await ValidarDocumentoDuplicadoAsync(dto, id, ct);

            _mapper.Map(dto, c);
            c.EnsureUpdateAudit(_currentUser);

            await _repo.SaveAsync(ct);
        }

        public const string MsgCondicaoObrigatoria = "Condição de pagamento é obrigatória.";
        public const string MsgCondicaoInexistente = "Condição de pagamento informada não existe.";

        /// <summary>Função pura: exige condição de pagamento informada (> 0). Lança BadRequestException (400).</summary>
        public static void ValidarCondicaoInformada(int? idPagamento)
        {
            if (idPagamento is null || idPagamento <= 0)
                throw new BadRequestException(MsgCondicaoObrigatoria);
        }

        private async Task ValidarCondicaoPagamentoAsync(ClienteCreateUpdate dto, CancellationToken ct)
        {
            ValidarCondicaoInformada(dto.IdPagamento);
            dto.Segmento = SegmentosCliente.Normalizar(dto.Segmento);
            if (!await _repo.ExisteCondicaoPagamentoAsync(dto.IdPagamento!.Value, ct))
                throw new BadRequestException(MsgCondicaoInexistente);
        }

        private async Task ValidarDocumentoDuplicadoAsync(ClienteCreateUpdate dto, int? excludeId, CancellationToken ct)
        {
            var cnpj = DocumentoUtils.OnlyDigits(dto.Cnpj);
            if (!string.IsNullOrEmpty(cnpj) && await _repo.ExisteCnpjAsync(cnpj, excludeId, ct))
                throw new ConflictException("Já existe um cliente cadastrado com este CNPJ.");

            var cpf = DocumentoUtils.OnlyDigits(dto.Cpf);
            if (!string.IsNullOrEmpty(cpf) && await _repo.ExisteCpfAsync(cpf, excludeId, ct))
                throw new ConflictException("Já existe um cliente cadastrado com este CPF.");
        }

        public List<string> GetSegmentos() => SegmentosCliente.Lista.ToList();

        public async Task<List<OrigemCadastroDto>> GetListOrigemAsync(string? search, CancellationToken ct)
        {
            return await _repo.GetListOrigemAsync(search, ct);
        }

        public async Task<List<TipoDocumentoDto>> GetListTipoDocumentoAsync(string? search, CancellationToken ct)
        {
            return await _repo.GetListTipoDocumentoAsync(search, ct);
        }

        public async Task<byte[]> ExportListToExcelAsync(string? search, CancellationToken ct)
        {
            var list = await _repo.GetListExcelAsync(search, ct);
            // use helper to export
            return await Task.Run(() => Helpers.ExcelExporter.ExportToExcel(list, "Clientes"), ct);
        }

        public async Task<List<ClienteFornecedor>> GetListRestricaoFornecedorAsync(int idCliente, CancellationToken ct)
        {
            return await _repo.GetListRestricaoFornecedorAsync(idCliente, ct);
        }

        public async Task<int> AddAsync(ClienteFornecedor cf, CancellationToken ct)
        {

            cf.EnsureCreationAudit(_currentUser);

            await _repo.AddAsync(cf, ct);
            await _repo.SaveAsync(ct);

            return cf.IdCliente;
        }

       
        public async Task DeleteRestricaoFornecedorAsync(int idCliente, int idFornecedor, CancellationToken ct)
        {
            var list = await _repo.GetListRestricaoFornecedorAsync(idCliente, ct);

            ClienteFornecedor cf = list.Where(x => x.IdFornecedor == idFornecedor).FirstOrDefault();
            if (cf == null)
                throw new KeyNotFoundException("Restrição não encontrada.");

            await _repo.DeleteRestricaoFornecedorAsync(cf, ct);

        }

        public async Task<List<ClienteListDto>> GetListAsync(string? search, CancellationToken ct)
        {
            return await _repo.GetListAsync(search, ct);
        }

        public async Task<ClienteDefaultsDto> GetDefaultsByIdAsync(int id, CancellationToken ct)
        {
            return await _repo.GetDefaultsByIdAsync(id, ct);
        }
    }
}
