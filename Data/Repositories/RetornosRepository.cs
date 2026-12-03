using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Retorno;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class RetornosRepository : IRetornosRepository
    {
        private readonly AppDbContext _db;

        public RetornosRepository(AppDbContext db) => _db = db;

        public async Task<PagedResult<RetornoListDto>> GetListPagedAsync(int page, int pageSize, int? idConta, DateOnly? de, DateOnly? ate, CancellationToken ct)
        {
            var q = _db.Retornos.AsNoTracking().AsQueryable();
            if (idConta.HasValue) q = q.Where(r => r.IdContaBancaria == idConta.Value);
            if (de.HasValue) { var d = de.Value.ToDateTime(TimeOnly.MinValue); q = q.Where(r => r.ProcessadoEm >= d); }
            if (ate.HasValue) { var a = ate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue); q = q.Where(r => r.ProcessadoEm < a); }

            var total = await q.CountAsync(ct);
            var items = await q
                .OrderByDescending(r => r.ProcessadoEm).ThenByDescending(r => r.IdRetorno)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(r => new RetornoListDto
                {
                    IdRetorno = r.IdRetorno, IdContaBancaria = r.IdContaBancaria,
                    ContaDescricao = _db.ContaBancaria.Where(c => c.IdContaBancaria == r.IdContaBancaria).Select(c => c.Descricao).FirstOrDefault(),
                    NomeArquivo = r.NomeArquivo, ProcessadoEm = r.ProcessadoEm, TotalItens = r.TotalItens,
                    TotalBaixados = r.TotalBaixados, TotalDivergencias = r.TotalDivergencias
                })
                .ToListAsync(ct);
            return new PagedResult<RetornoListDto> { Page = page, PageSize = pageSize, TotalItems = total, Items = items };
        }

        public async Task<RetornoDetalheDto?> GetDetalheAsync(int id, CancellationToken ct)
        {
            var dto = await _db.Retornos.AsNoTracking().Where(r => r.IdRetorno == id)
                .Select(r => new RetornoDetalheDto
                {
                    IdRetorno = r.IdRetorno, IdContaBancaria = r.IdContaBancaria,
                    ContaDescricao = _db.ContaBancaria.Where(c => c.IdContaBancaria == r.IdContaBancaria).Select(c => c.Descricao).FirstOrDefault(),
                    NomeArquivo = r.NomeArquivo, ProcessadoEm = r.ProcessadoEm, TotalItens = r.TotalItens,
                    TotalBaixados = r.TotalBaixados, TotalDivergencias = r.TotalDivergencias,
                    HashArquivo = r.HashArquivo, IdUsuario = r.IdUsuario
                })
                .FirstOrDefaultAsync(ct);
            if (dto == null) return null;

            dto.Itens = await _db.RetornoItems.AsNoTracking().Where(i => i.IdRetorno == id)
                .OrderBy(i => i.IdRetornoItem)
                .Select(i => new RetornoItemDto
                {
                    IdRetornoItem = i.IdRetornoItem, IdParcelaReceber = i.IdParcelaReceber, NossoNumero = i.NossoNumero, Ocorrencia = i.Ocorrencia,
                    ValorPago = i.ValorPago, Juros = i.Juros, Desconto = i.Desconto, DataOcorrencia = i.DataOcorrencia,
                    Resultado = i.Resultado, Erro = i.Erro
                }).ToListAsync(ct);
            return dto;
        }

        public Task<ContaBancarium?> GetContaAsync(int idConta, CancellationToken ct)
            => _db.ContaBancaria.AsNoTracking().FirstOrDefaultAsync(c => c.IdContaBancaria == idConta, ct);

        public Task<bool> HashExisteAsync(int idConta, string hash, CancellationToken ct)
            => _db.Retornos.AsNoTracking().AnyAsync(r => r.IdContaBancaria == idConta && r.HashArquivo == hash, ct);

        public Task<List<int>> GetTituloIdsPorNossoNumeroAsync(int idConta, IReadOnlyCollection<string> nossos, CancellationToken ct)
            => _db.ParcelaRecebers.AsNoTracking()
                .Where(p => p.IdContaBancaria == idConta && p.NossoNumero != null && nossos.Contains(p.NossoNumero))
                .Select(p => p.IdTituloReceber).Distinct().ToListAsync(ct);

        public async Task LockTitulosAsync(IEnumerable<int> idsTitulo, CancellationToken ct)
        {
            if (!_db.Database.IsRelational()) return;
            foreach (var id in idsTitulo.Distinct().OrderBy(i => i))
                await _db.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT 1 FROM TituloReceber WITH (UPDLOCK, ROWLOCK) WHERE IdTituloReceber = {id}", ct);
        }

        public Task<List<ParcelaReceber>> GetParcelasPorNossoNumeroAsync(int idConta, IReadOnlyCollection<string> nossos, CancellationToken ct)
            => _db.ParcelaRecebers
                .Where(p => p.IdContaBancaria == idConta && p.NossoNumero != null && nossos.Contains(p.NossoNumero))
                .ToListAsync(ct);

        public async Task AddRetornoAsync(Retorno retorno, CancellationToken ct)
            => await _db.Retornos.AddAsync(retorno, ct);

        public void ResetTracking() => _db.ChangeTracker.Clear();

        public async Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct)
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

        public async Task SaveAsync(CancellationToken ct)
        {
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException("Registro alterado por outro usuário, recarregue.");
            }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql
                                               && (sql.Number == 2601 || sql.Number == 2627))
            {
                throw new ConflictException("Arquivo de retorno já processado.");
            }
        }
    }
}
