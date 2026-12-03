using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.TipoPagamento;
using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class TiposPagamentoRepository : ITiposPagamentoRepository
    {
        private readonly AppDbContext _db;

        public TiposPagamentoRepository(AppDbContext db) => _db = db;

        private IQueryable<TipoPagamento> Filtrar(string? search)
        {
            var query = _db.TipoPagamentos.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(t => t.Descricao.Contains(s));
            }
            return query;
        }

        private static IQueryable<TipoPagamentoListDto> ProjetarLista(IQueryable<TipoPagamento> q)
            => q.Select(t => new TipoPagamentoListDto { IdTipoPagamento = t.IdTipoPagamento, Descricao = t.Descricao, Ativo = t.Ativo });

        public async Task<PagedResult<TipoPagamentoListDto>> GetListPagedAsync(int page, int pageSize, string? search, CancellationToken ct)
        {
            var query = Filtrar(search);
            var total = await query.CountAsync(ct);

            var items = await ProjetarLista(query
                    .OrderBy(t => t.Descricao)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize))
                .ToListAsync(ct);

            return new PagedResult<TipoPagamentoListDto> { Page = page, PageSize = pageSize, TotalItems = total, Items = items };
        }

        public Task<List<TipoPagamentoListDto>> GetListAsync(string? search, CancellationToken ct)
            => ProjetarLista(Filtrar(search).Where(t => t.Ativo).OrderBy(t => t.Descricao)).ToListAsync(ct);

        public Task<List<TipoPagamentoExcelDto>> GetListExcelAsync(string? search, CancellationToken ct)
            => Filtrar(search)
                .OrderBy(t => t.Descricao)
                .Select(t => new TipoPagamentoExcelDto { Descricao = t.Descricao, Ativo = t.Ativo })
                .ToListAsync(ct);

        public Task<TipoPagamento?> GetByIdAsync(int id, CancellationToken ct)
            => _db.TipoPagamentos.FirstOrDefaultAsync(x => x.IdTipoPagamento == id, ct);

        // ToLower vira LOWER() no SQL Server e tambem funciona no InMemory.
        public Task<bool> DescricaoExisteAsync(string descricao, int? exceptId, CancellationToken ct)
        {
            var d = descricao.ToLower();
            return _db.TipoPagamentos.AsNoTracking()
                .AnyAsync(t => t.Descricao.ToLower() == d && (exceptId == null || t.IdTipoPagamento != exceptId), ct);
        }

        public async Task AddAsync(TipoPagamento tipo, CancellationToken ct)
            => await _db.TipoPagamentos.AddAsync(tipo, ct);

        public async Task SaveAsync(CancellationToken ct)
        {
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql
                                               && (sql.Number == 2601 || sql.Number == 2627))
            {
                throw new GrupoTecnofix_Api.Utils.ConflictException("Já existe um tipo de pagamento com esta descrição.");
            }
        }
    }
}
