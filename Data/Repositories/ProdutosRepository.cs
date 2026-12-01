using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Cliente;
using GrupoTecnofix_Api.Dtos.Fornecedor;
using GrupoTecnofix_Api.Dtos.Municipios;
using GrupoTecnofix_Api.Dtos.Produto;
using GrupoTecnofix_Api.Dtos.TipoDocumento;
using GrupoTecnofix_Api.Dtos.Usuario;
using GrupoTecnofix_Api.Dtos.Vendedor;
using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class ProdutosRepository : IProdutosRepository
    {
        private readonly AppDbContext _db;

        public ProdutosRepository(AppDbContext db)
        {
            _db = db;
        }

        public async Task<PagedResult<ProdutoListDto>> GetListPagedAsync(int page, int pageSize, string? search, CancellationToken ct)
        {
            var query = _db.Produtos.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(c =>
                    c.Descricao.Contains(s) ||
                    c.Codigo.Contains(s) ||
                    c.Ncm.Contains(s));
            }

            var total = await query.CountAsync(ct);

            var items = await query
                .OrderBy(p => p.Descricao)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new ProdutoListDto
                {
                    IdProduto = p.IdProduto,
                    Codigo = p.Codigo,
                    Descricao = p.Descricao,
                    Ncm = p.Ncm,
                    IS_KIT = p.IS_KIT
                    
                })
                .ToListAsync(ct);

            return new PagedResult<ProdutoListDto>
            {
                Page = page,
                PageSize = pageSize,
                TotalItems = total,
                Items = items
            };
        }

        public async Task<List<ProdutoListDto>> GetListAsync(string? search, bool? somentePrecoCadastrado, int? idFornecedor, CancellationToken ct)
        {
            var query = _db.Produtos.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(f =>
                    (f.Descricao ?? "").Contains(s) ||
                    (f.Codigo ?? "").Contains(s));
            }

            if (somentePrecoCadastrado.HasValue && somentePrecoCadastrado.Value)
            {
                query = query.Where(p => _db.Precocompras.Any(pc => pc.IdProduto == p.IdProduto && (!idFornecedor.HasValue || pc.IdFornecedor == idFornecedor.Value)));
            }

            var items = await query
                .OrderBy(f => f.Descricao)
                .Select(p => new ProdutoListDto
                {
                    IdProduto = p.IdProduto,
                    Codigo = p.Codigo,
                    Descricao = p.Descricao,
                    Ncm = p.Ncm,
                    IS_KIT = p.IS_KIT
                })
                .ToListAsync(ct);

            return items;
        }

        public Task<Produto?> GetByIdAsync(int id, CancellationToken ct)
            => _db.Produtos.FirstOrDefaultAsync(x => x.IdProduto == id, ct);

        public Task AddAsync(Produto entity, CancellationToken ct)
        {
            return _db.Produtos.AddAsync(entity).AsTask();
        }

        public async Task SaveAsync(CancellationToken ct)
        {
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql
                                               && (sql.Number == 2601 || sql.Number == 2627))
            {
                if (sql.Message.Contains("UX_PRODUTOS_CODIGO", StringComparison.OrdinalIgnoreCase))
                    throw new GrupoTecnofix_Api.Utils.ConflictException("Já existe um produto cadastrado com este código.");
                throw new GrupoTecnofix_Api.Utils.ConflictException("Já existe um registro cadastrado com estes dados.");
            }
        }

        public Task<bool> ExisteCodigoAsync(string codigo, int? excludeId, CancellationToken ct)
        {
            return _db.Produtos.AsNoTracking()
                .AnyAsync(p => p.Codigo == codigo && (excludeId == null || p.IdProduto != excludeId), ct);
        }

        #region Preço venda
        public async Task<List<PrecoVendaDto>> GetListPrecoVendaAsync(int idCliente, CancellationToken ct)
        {
            var items = await _db.Precovenda
                .AsNoTracking()
                .Where(p => p.IdCliente == idCliente)
                .Select(p => new PrecoVendaDto
                {
                    IdPrecovenda = p.IdPrecovenda,
                    IdProduto = p.IdProduto,
                    IdCliente = p.IdCliente,
                    Preco = p.Preco,
                    Vigencia = p.Vigencia,
                    Revisao = p.Revisao,
                    Datarevisao = p.Datarevisao,
                    Usurevisao = p.Usurevisao,
                    Precoantigo = p.Precoantigo,
                    Obs = p.Obs,
                    DataCadastro = p.DataCadastro,
                    DataAlteracao = p.DataAlteracao,


                    // =========================
                    // Subquery: Produto
                    // =========================
                    Produto = _db.Produtos
                        .Where(pv => pv.IdProduto == p.IdProduto)
                        .Select(pv => new ProdutoListDto
                        {
                            IdProduto = pv.IdProduto,
                            Codigo = pv.Codigo,
                            Descricao = pv.Descricao,
                        })
                        .FirstOrDefault(),

                })
                .ToListAsync(ct);

            return items;
        }

        public Task<List<Precovendum>> GetPrecosVendaTrackedByClienteAsync(int idCliente, CancellationToken ct)
            => _db.Precovenda.Where(x => x.IdCliente == idCliente).ToListAsync(ct);

        public Task<List<Precocompra>> GetPrecosCompraTrackedByFornecedorAsync(int idFornecedor, CancellationToken ct)
            => _db.Precocompras.Where(x => x.IdFornecedor == idFornecedor).ToListAsync(ct);

        public Task<Precovendum?> GetPrecoVendaByIdAsync(int id, CancellationToken ct)
            => _db.Precovenda.FirstOrDefaultAsync(x => x.IdPrecovenda == id, ct);

        public Task AddAsync(Precovendum entity, CancellationToken ct)
        {
            return _db.Precovenda.AddAsync(entity).AsTask();
        }

        public async Task<PrecoVendaProdutoDto?> GetPrecoVendaProdutoAsync(int idCliente, int idProduto, CancellationToken ct)
        {
            var item = await _db.Precovenda
                .AsNoTracking()
                .Where(p => p.IdCliente == idCliente && p.IdProduto == idProduto)
                .OrderByDescending(p => p.Vigencia ?? DateTime.MaxValue)
                .Select(p => new PrecoVendaProdutoDto { Preco = p.Preco })
                .FirstOrDefaultAsync(ct);

            return item;
        }

        public async Task<bool> DeletePrecoVendaAsync(int id, CancellationToken ct)
        {
            var rows = await _db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM PRECOVENDA WHERE ID_PRECOVENDA = {id}", ct);
            return rows > 0;
        }

        #endregion

        #region Preço compra
        public async Task<List<PrecoCompraDto>> GetListPrecoCompraAsync(int idFornecedor, CancellationToken ct)
        {
            var items = await _db.Precocompras
                .AsNoTracking()
                .Where(p => p.IdFornecedor == idFornecedor)
                .Select(p => new PrecoCompraDto
                {
                    IdPrecocompra = p.IdPrecocompra,
                    IdProduto = p.IdProduto,
                    IdFornecedor = p.IdFornecedor,
                    Preco = p.Preco,
                    Vigencia = p.Vigencia,
                    Precoantigo = p.Precoantigo,
                    Obs = p.Obs,
                    DataCadastro = p.DataCadastro,
                    DataAlteracao = p.DataAlteracao,

                    // =========================
                    // Subquery: Produto
                    // =========================
                    Produto = _db.Produtos
                        .Where(pv => pv.IdProduto == p.IdProduto)
                        .Select(pv => new ProdutoListDto
                        {
                            IdProduto = pv.IdProduto,
                            Codigo = pv.Codigo,
                            Descricao = pv.Descricao,
                        })
                        .FirstOrDefault(),

                })
                .ToListAsync(ct);

            return items;
        }

        public Task<Precocompra?> GetPrecoCompraByIdAsync(int id, CancellationToken ct)
            => _db.Precocompras.FirstOrDefaultAsync(x => x.IdPrecocompra == id, ct);

        public Task AddAsync(Precocompra entity, CancellationToken ct)
        {
            return _db.Precocompras.AddAsync(entity).AsTask();
        }

        public async Task<PrecoCompraProdutoDto?> GetPrecoCompraProdutoAsync(int idFornecedor, int idProduto, CancellationToken ct)
        {
            var item = await _db.Precocompras
                .AsNoTracking()
                .Where(p => p.IdFornecedor == idFornecedor && p.IdProduto == idProduto)
                .OrderByDescending(p => p.Vigencia ?? DateTime.MaxValue)
                .Select(p => new PrecoCompraProdutoDto { Preco = p.Preco })
                .FirstOrDefaultAsync(ct);

            return item;
        }

        public async Task<bool> DeletePrecoCompraAsync(int id, CancellationToken ct)
        {
            // use SQL delete to avoid EF concurrency checks; return true if row deleted
            var rows = await _db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM PRECOCOMPRA WHERE ID_PRECOCOMPRA = {id}", ct);
            return rows > 0;
        }

        #endregion

        #region Kit
        public async Task<List<ProdutoKitDto>> GetListProdutoKitAsync(int idProdutoKit, CancellationToken ct)
        {
            var items = await _db.ProdutoKitItens
                .AsNoTracking()
                .Where(p => p.IdProdutoKit == idProdutoKit)
                .Select(p => new ProdutoKitDto
                {
                    IdProdutoKit = p.IdProdutoKit,
                    Quantidade = p.Quantidade,
                    DataCadastro = p.DataCadastro,
                    IdUsuarioCadastro = p.IdUsuarioCadastro,
                    DataAlteracao = p.DataAlteracao,
                    IdUsuarioAlteracao = p.IdUsuarioAlteracao,
                    // =========================
                    // Subquery: Produto Componente
                    // =========================
                    Produto = _db.Produtos
                        .Where(pk => pk.IdProduto == p.IdProduto)
                        .Select(pk => new ProdutoListDto
                        {
                            IdProduto = pk.IdProduto,
                            Codigo = pk.Codigo,
                            Descricao = pk.Descricao,
                        })
                        .FirstOrDefault(),
                })
                .ToListAsync(ct);
            return items;
        }

        public Task<ProdutoKitIten?> GetProdutoKitByIdAsync(int idProdutoKit, int idProduto, CancellationToken ct)
            => _db.ProdutoKitItens.FirstOrDefaultAsync(x => x.IdProdutoKit == idProdutoKit && x.IdProduto == idProduto, ct);

        public Task AddAsync(ProdutoKitIten entity, CancellationToken ct)
        {
            return _db.ProdutoKitItens.AddAsync(entity).AsTask();
        }

        public async Task DeleteProdutoKitAsync(ProdutoKitIten p, CancellationToken ct)
        {
            _db.Remove(p);
            await _db.SaveChangesAsync(ct);
        }

        #endregion
    }
}
