using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.ContaBancaria;
using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class ContasBancariasRepository : IContasBancariasRepository
    {
        private readonly AppDbContext _db;

        public ContasBancariasRepository(AppDbContext db) => _db = db;

        private IQueryable<ContaBancarium> Filtrar(string? search)
        {
            var query = _db.ContaBancaria.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(c => c.Descricao.Contains(s) || c.CodigoBanco.Contains(s) || c.Conta.Contains(s) || c.Agencia.Contains(s));
            }
            return query;
        }

        public async Task<PagedResult<ContaBancariaListDto>> GetListPagedAsync(int page, int pageSize, string? search, CancellationToken ct)
        {
            var query = Filtrar(search);
            var total = await query.CountAsync(ct);

            var items = await query
                .OrderBy(c => c.Descricao)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new ContaBancariaListDto
                {
                    IdContaBancaria = c.IdContaBancaria,
                    IdEmpresa = c.IdEmpresa,
                    Descricao = c.Descricao,
                    CodigoBanco = c.CodigoBanco,
                    Agencia = c.Agencia,
                    Conta = c.Conta,
                    Provedor = c.Provedor,
                    Padrao = c.Padrao,
                    Ativo = c.Ativo
                })
                .ToListAsync(ct);

            return new PagedResult<ContaBancariaListDto> { Page = page, PageSize = pageSize, TotalItems = total, Items = items };
        }

        public Task<List<ContaBancariaListDto>> GetListAsync(string? search, CancellationToken ct)
            => Filtrar(search)
                .Where(c => c.Ativo)
                .OrderBy(c => c.Descricao)
                .Select(c => new ContaBancariaListDto
                {
                    IdContaBancaria = c.IdContaBancaria,
                    IdEmpresa = c.IdEmpresa,
                    Descricao = c.Descricao,
                    Padrao = c.Padrao,
                    Ativo = c.Ativo
                })
                .ToListAsync(ct);

        public Task<List<ContaBancariaExcelDto>> GetListExcelAsync(string? search, CancellationToken ct)
            => Filtrar(search)
                .OrderBy(c => c.Descricao)
                .Select(c => new ContaBancariaExcelDto
                {
                    Descricao = c.Descricao,
                    Banco = c.CodigoBanco,
                    Agencia = c.Agencia + (c.AgenciaDigito != null ? "-" + c.AgenciaDigito : ""),
                    Conta = c.Conta + (c.ContaDigito != null ? "-" + c.ContaDigito : ""),
                    Carteira = c.Carteira ?? "",
                    Provedor = c.Provedor,
                    Padrao = c.Padrao,
                    Ativo = c.Ativo
                })
                .ToListAsync(ct);

        public Task<ContaBancarium?> GetByIdAsync(int id, CancellationToken ct)
            => _db.ContaBancaria.FirstOrDefaultAsync(x => x.IdContaBancaria == id, ct);

        public Task<ContaBancarium?> GetPadraoAsync(int idEmpresa, CancellationToken ct)
            => _db.ContaBancaria.AsNoTracking().FirstOrDefaultAsync(x => x.IdEmpresa == idEmpresa && x.Padrao && x.Ativo, ct);

        public async Task AddAsync(ContaBancarium conta, CancellationToken ct)
            => await _db.ContaBancaria.AddAsync(conta, ct);

        public async Task ClearPadraoAsync(int idEmpresa, int? exceptId, CancellationToken ct)
        {
            var atuais = await _db.ContaBancaria
                .Where(c => c.IdEmpresa == idEmpresa && c.Padrao && (exceptId == null || c.IdContaBancaria != exceptId))
                .ToListAsync(ct);
            if (atuais.Count == 0) return;
            foreach (var c in atuais) c.Padrao = false;
            await SaveAsync(ct);
        }

        public void ResetTracking() => _db.ChangeTracker.Clear();

        public virtual async Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct)
        {
            if (!_db.Database.IsRelational())
            {
                await action();
                return;
            }
            var strategy = _db.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await _db.Database.BeginTransactionAsync(ct);
                await action();
                await tx.CommitAsync(ct);
            });
        }

        public Task<bool> EmpresaExisteAsync(int idEmpresa, CancellationToken ct)
            => _db.Empresas.AsNoTracking().AnyAsync(e => e.IdEmpresa == idEmpresa, ct);

        public async Task SaveAsync(CancellationToken ct)
        {
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql
                                               && (sql.Number == 2601 || sql.Number == 2627))
            {
                throw new GrupoTecnofix_Api.Utils.ConflictException("Já existe uma conta bancária padrão para esta empresa.");
            }
        }
    }
}
