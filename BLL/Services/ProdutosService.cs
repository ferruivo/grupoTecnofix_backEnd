using AutoMapper;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Fornecedor;
using GrupoTecnofix_Api.Dtos.Produto;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class ProdutosService : IProdutosService
    {
        private readonly IProdutosRepository _repo;
        private readonly IMapper _mapper;
        private readonly ICurrentUserService _currentUser;

        public ProdutosService(IProdutosRepository repo, IMapper mapper, ICurrentUserService currentUser)
        {
            _repo = repo;
            _mapper = mapper;
            _currentUser = currentUser;
        }

        public async Task<PagedResult<ProdutoListDto>> GetPagedAsync(int page, int pageSize, string? search, CancellationToken ct)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;

            return await _repo.GetListPagedAsync(page, pageSize, search, ct);
        }

        public async Task<List<ProdutoListDto>> GetListAsync(string? search, bool? somentePrecoCadastrado, int? idFornecedor, CancellationToken ct)
        {
            return await _repo.GetListAsync(search, somentePrecoCadastrado, idFornecedor, ct);
        }

        public async Task<ProdutoDto> GetByIdAsync(int id, CancellationToken ct)
        {
            var p = await _repo.GetByIdAsync(id, ct);
            if (p is null) throw new KeyNotFoundException("Produto não encontrado.");

            var dto = _mapper.Map<ProdutoDto>(p);

            return dto;
        }

        public async Task<int> CreateAsync(ProdutoCreateUpdate dto, CancellationToken ct)
        {
            await ValidarCodigoDuplicadoAsync(dto, null, ct);

            ValidarFatorEmbalagem(dto);

            var p = _mapper.Map<Produto>(dto);
            p.FatorEmbalagem = dto.FatorEmbalagem ?? FatorEmbalagemPadrao;

            p.EnsureCreationAudit(_currentUser);

            await _repo.AddAsync(p, ct);
            await _repo.SaveAsync(ct);

            return p.IdProduto;
        }

        private const int FatorEmbalagemPadrao = 9999;
        private const int FatorEmbalagemMax = 9999;

        private static void ValidarFatorEmbalagem(ProdutoCreateUpdate dto)
        {
            if (dto.FatorEmbalagem is { } f && (f < 1 || f > FatorEmbalagemMax))
                throw new BadRequestException("A embalagem padrão deve estar entre 1 e 9999.");
        }

        public async Task UpdateAsync(int id, ProdutoCreateUpdate dto, CancellationToken ct)
        {
            var p = await _repo.GetByIdAsync(id, ct);
            if (p is null) throw new KeyNotFoundException("Produto não encontrado.");

            ValidarFatorEmbalagem(dto);
            await ValidarCodigoDuplicadoAsync(dto, id, ct);

            var fatorAtual = p.FatorEmbalagem;
            _mapper.Map(dto, p);
            if (dto.FatorEmbalagem is null && fatorAtual <= 0)
                throw new BadRequestException("Este produto está sem embalagem padrão. Informe a embalagem padrão (entre 1 e 9999) para salvar.");
            p.FatorEmbalagem = dto.FatorEmbalagem ?? fatorAtual;
            p.EnsureUpdateAudit(_currentUser);

            await _repo.SaveAsync(ct);
        }

        private async Task ValidarCodigoDuplicadoAsync(ProdutoCreateUpdate dto, int? excludeId, CancellationToken ct)
        {
            var codigo = dto.Codigo?.Trim();
            if (codigo != null) dto.Codigo = codigo; // grava exatamente o que foi validado
            if (!string.IsNullOrEmpty(codigo) && await _repo.ExisteCodigoAsync(codigo, excludeId, ct))
                throw new ConflictException("Já existe um produto cadastrado com este código.");
        }

        public async Task<byte[]> ExportListToExcelAsync(IEnumerable<ProdutoListDto> list, CancellationToken ct)
        {
            return await Task.Run(() => Helpers.ExcelExporter.ExportToExcel(list, "Produtos"), ct);
        }

        public async Task<byte[]> ExportListToExcelAsync(string? search, CancellationToken ct)
        {
            var list = await _repo.GetListPagedAsync(1, 1000, search, ct);
            // use helper to export
            return await Task.Run(() => Helpers.ExcelExporter.ExportToExcel(list.Items, "produtos"), ct);
        }

        #region PrecoVenda
        public async Task<List<PrecoVendaDto>> GetListPrecoVendaAsync(int idCliente, CancellationToken ct)
        {
            return await _repo.GetListPrecoVendaAsync(idCliente, ct);
        }

        public async Task<PrecoVendaDto> GetPrecoVendaByIdAsync(int id, CancellationToken ct)
        {
            var p = await _repo.GetPrecoVendaByIdAsync(id, ct);
            if (p is null) throw new KeyNotFoundException("Preço venda não encontrado.");

            var dto = _mapper.Map<PrecoVendaDto>(p);

            return dto;
        }

        public async Task<int> CreateAsync(PrecoVendaCreateUpdateDto dto, CancellationToken ct)
        {
            ValidarPreco(dto.Preco);
            var p = _mapper.Map<Precovendum>(dto);

            p.EnsureCreationAudit(_currentUser);

            await _repo.AddAsync(p, ct);
            await _repo.SaveAsync(ct);

            return p.IdProduto;
        }

        private static void ValidarPreco(decimal preco)
        {
            if (preco <= 0) throw new BadRequestException("O preço deve ser maior que zero.");
        }

        public async Task UpdateAsync(int id, PrecoVendaCreateUpdateDto dto, CancellationToken ct)
        {
            ValidarPreco(dto.Preco);
            var p = await _repo.GetPrecoVendaByIdAsync(id, ct);
            if (p is null) throw new KeyNotFoundException("Preço venda não encontrado.");

            _mapper.Map(dto, p);
            p.EnsureUpdateAudit(_currentUser);

            await _repo.SaveAsync(ct);
        }

        public async Task UpdatePrecoVendaGeral(PrecoVendaReajusteGeralDto dto, CancellationToken ct)
        {
            var lista = await _repo.GetPrecosVendaTrackedByClienteAsync(dto.IdCliente, ct);
            if (lista.Count == 0) throw new KeyNotFoundException("Preço venda não encontrado.");

            // Valida tudo antes de alterar qualquer item
            var novos = lista.Select(p => CalcularReajuste(p.Preco, dto.Porcentagem)).ToList();

            for (var i = 0; i < lista.Count; i++)
            {
                var p = lista[i];
                p.Precoantigo = p.Preco;
                p.Preco = novos[i];
                if (!string.IsNullOrWhiteSpace(dto.Obs)) p.Obs = dto.Obs;
                p.DataAlteracao = DateTime.Now;
                p.EnsureUpdateAudit(_currentUser);
            }

            await _repo.SaveAsync(ct);
        }

        // Percentual: 10 = +10%, -5 = -5%. Precisão da coluna: decimal(16,5).
        private static decimal CalcularReajuste(decimal precoAtual, decimal percentual)
        {
            var novo = Math.Round(precoAtual * (1 + percentual / 100m), 5, MidpointRounding.AwayFromZero);
            ValidarPreco(novo);
            return novo;
        }

        public async Task<byte[]> ExportPrecoVendaToExcelAsync(int idCliente, CancellationToken ct)
        {
            var items = await _repo.GetListPrecoVendaAsync(idCliente, ct);
            return await Task.Run(() => Helpers.ExcelExporter.ExportToExcel(items, "PrecoVenda"), ct);
        }

        public async Task<PrecoVendaProdutoDto?> GetPrecoVendaProdutoAsync(int idCliente, int idProduto, CancellationToken ct)
        {
            return await _repo.GetPrecoVendaProdutoAsync(idCliente, idProduto, ct);
        }

        public async Task<bool> DeletePrecoVendaAsync(int id, CancellationToken ct)
        {
            var deleted = await _repo.DeletePrecoVendaAsync(id, ct);
            return deleted;
        }

        #endregion

        #region PrecoCompra
        public async Task<List<PrecoCompraDto>> GetListPrecoCompraAsync(int idFornecedor, CancellationToken ct)
        {
            return await _repo.GetListPrecoCompraAsync(idFornecedor, ct);
        }

        public async Task<PrecoCompraDto> GetPrecoCompraByIdAsync(int id, CancellationToken ct)
        {
            var p = await _repo.GetPrecoCompraByIdAsync(id, ct);
            if (p is null) throw new KeyNotFoundException("Preço compra não encontrado.");

            var dto = _mapper.Map<PrecoCompraDto>(p);

            return dto;
        }

        public async Task<int> CreateAsync(PrecoCompraCreateUpdateDto dto, CancellationToken ct)
        {
            ValidarPreco(dto.Preco);
            var p = _mapper.Map<Precocompra>(dto);

            p.EnsureCreationAudit(_currentUser);

            await _repo.AddAsync(p, ct);
            await _repo.SaveAsync(ct);

            return p.IdProduto;
        }

        public async Task UpdateAsync(int id, PrecoCompraCreateUpdateDto dto, CancellationToken ct)
        {
            ValidarPreco(dto.Preco);
            var p = await _repo.GetPrecoCompraByIdAsync(id, ct);
            if (p is null) throw new KeyNotFoundException("Preço compra não encontrado.");

            _mapper.Map(dto, p);
            p.EnsureUpdateAudit(_currentUser);

            await _repo.SaveAsync(ct);
        }

        public async Task UpdatePrecoCompraGeral(PrecoCompraReajusteGeralDto dto, CancellationToken ct)
        {
            var lista = await _repo.GetPrecosCompraTrackedByFornecedorAsync(dto.IdFornecedor, ct);
            if (lista.Count == 0) throw new KeyNotFoundException("Preço compra não encontrado.");

            var novos = lista.Select(p => CalcularReajuste(p.Preco, dto.Porcentagem)).ToList();

            for (var i = 0; i < lista.Count; i++)
            {
                var p = lista[i];
                p.Precoantigo = p.Preco;
                p.Preco = novos[i];
                if (!string.IsNullOrWhiteSpace(dto.Obs)) p.Obs = dto.Obs;
                p.DataAlteracao = DateTime.Now;
                p.EnsureUpdateAudit(_currentUser);
            }

            await _repo.SaveAsync(ct);
        }

        public async Task<byte[]> ExportPrecoCompraToExcelAsync(int idFornecedor, CancellationToken ct)
        {
            var items = await _repo.GetListPrecoCompraAsync(idFornecedor, ct);
            return await Task.Run(() => Helpers.ExcelExporter.ExportToExcel(items, "PrecoCompra"), ct);
        }

        public async Task<PrecoCompraProdutoDto?> GetPrecoCompraProdutoAsync(int idFornecedor, int idProduto, CancellationToken ct)
        {
            return await _repo.GetPrecoCompraProdutoAsync(idFornecedor, idProduto, ct);
        }

        public async Task<bool> DeletePrecoCompraAsync(int id, CancellationToken ct)
        {
            var deleted = await _repo.DeletePrecoCompraAsync(id, ct);
            return deleted;
        }

        #endregion

        #region KitProduto
        public async Task<List<ProdutoKitDto>> GetListProdutoKitAsync(int idProduto, CancellationToken ct)
        {
            return await _repo.GetListProdutoKitAsync(idProduto, ct);
        }

        public async Task<ProdutoKitDto> GetProdutoKitByIdAsync(int idProdutoKit, int idProduto, CancellationToken ct)
        {
            var p = await _repo.GetProdutoKitByIdAsync(idProdutoKit, idProduto, ct);
            if (p is null) throw new KeyNotFoundException("Produto kit não encontrado.");

            var dto = _mapper.Map<ProdutoKitDto>(p);

            return dto;
        }

        public async Task<int> CreateAsync(ProdutoKitCreateUpdateDto dto, CancellationToken ct)
        {
            var p = _mapper.Map<ProdutoKitIten>(dto);

            p.EnsureCreationAudit(_currentUser);

            await _repo.AddAsync(p, ct);
            await _repo.SaveAsync(ct);

            return p.IdProduto;
        }

        public async Task UpdateAsync(ProdutoKitCreateUpdateDto dto, CancellationToken ct)
        {
            var p = await _repo.GetProdutoKitByIdAsync(dto.IdProdutoKit, dto.IdProduto, ct);
            if (p is null) throw new KeyNotFoundException("Produto kit não encontrado.");

            _mapper.Map(dto, p);
            p.EnsureUpdateAudit(_currentUser);

            await _repo.SaveAsync(ct);
        }

        public async Task DeleteProdutoKitAsync(int IdProdutoKit, int idProduto, CancellationToken ct)
        {
            var k = await _repo.GetProdutoKitByIdAsync(IdProdutoKit, idProduto, ct);

            if (k == null)
                throw new KeyNotFoundException("Item não encontrado.");

            await _repo.DeleteProdutoKitAsync(k, ct);

        }
        #endregion
    }
}
