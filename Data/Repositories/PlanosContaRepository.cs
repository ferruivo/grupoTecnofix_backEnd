using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.PlanoConta;
using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class PlanosContaRepository : IPlanosContaRepository
    {
        private readonly AppDbContext _db;

        public PlanosContaRepository(AppDbContext db) => _db = db;

        private IQueryable<PlanoContum> Filtrar(string? search)
        {
            var query = _db.PlanoConta.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(p => p.Codigo.Contains(s) || p.Descricao.Contains(s));
            }
            return query;
        }

        private static IQueryable<PlanoContaListDto> ProjetarLista(IQueryable<PlanoContum> q)
            => q.Select(p => new PlanoContaListDto
            {
                IdPlanoConta = p.IdPlanoConta,
                IdPai = p.IdPai,
                Codigo = p.Codigo,
                Descricao = p.Descricao,
                Nivel = p.Nivel,
                Natureza = p.Natureza,
                Ativo = p.Ativo
            });

        public async Task<PagedResult<PlanoContaListDto>> GetListPagedAsync(int page, int pageSize, string? search, CancellationToken ct)
        {
            var query = Filtrar(search);
            var total = await query.CountAsync(ct);

            var items = await ProjetarLista(query
                    .OrderBy(p => p.Codigo)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize))
                .ToListAsync(ct);

            return new PagedResult<PlanoContaListDto> { Page = page, PageSize = pageSize, TotalItems = total, Items = items };
        }

        public Task<List<PlanoContaListDto>> GetListAsync(string? search, CancellationToken ct)
            => ProjetarLista(Filtrar(search).Where(p => p.Ativo).OrderBy(p => p.Codigo)).ToListAsync(ct);

        public Task<List<PlanoContaExcelDto>> GetListExcelAsync(string? search, CancellationToken ct)
            => Filtrar(search)
                .OrderBy(p => p.Codigo)
                .Select(p => new PlanoContaExcelDto
                {
                    Codigo = p.Codigo,
                    Descricao = p.Descricao,
                    Nivel = p.Nivel,
                    Natureza = p.Natureza,
                    Ativo = p.Ativo
                })
                .ToListAsync(ct);

        public Task<PlanoContum?> GetByIdAsync(int id, CancellationToken ct)
            => _db.PlanoConta.FirstOrDefaultAsync(x => x.IdPlanoConta == id, ct);

        public Task<bool> CodigoExisteAsync(string codigo, int? exceptId, CancellationToken ct)
            => _db.PlanoConta.AsNoTracking()
                .AnyAsync(p => p.Codigo == codigo && (exceptId == null || p.IdPlanoConta != exceptId), ct);

        public async Task AddAsync(PlanoContum plano, CancellationToken ct)
            => await _db.PlanoConta.AddAsync(plano, ct);

        public async Task SaveAsync(CancellationToken ct)
        {
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql
                                               && (sql.Number == 2601 || sql.Number == 2627))
            {
                throw new GrupoTecnofix_Api.Utils.ConflictException("Já existe um plano de contas com este código.");
            }
        }
    }
}
