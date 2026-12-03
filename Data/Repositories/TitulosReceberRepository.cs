using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.TituloReceber;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class TitulosReceberRepository : ITitulosReceberRepository
    {
        private readonly AppDbContext _db;

        public TitulosReceberRepository(AppDbContext db) => _db = db;

        private IQueryable<TituloReceberListDto> Query(string? search, string? status)
        {
            var q = from t in _db.TituloRecebers.AsNoTracking()
                    join c in _db.Clientes.AsNoTracking() on t.IdCliente equals c.IdCliente
                    select new { t, c.Nome };

            if (!string.IsNullOrWhiteSpace(status))
            {
                var st = status.Trim().ToUpper();
                q = q.Where(x => x.t.Status == st);
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                q = q.Where(x => x.t.NumeroDocumento.Contains(s) || x.Nome.Contains(s));
            }

            return q.Select(x => new TituloReceberListDto
            {
                IdTituloReceber = x.t.IdTituloReceber,
                IdCliente = x.t.IdCliente,
                ClienteNome = x.Nome,
                IdEmpresa = x.t.IdEmpresa,
                IdNotaFiscal = x.t.IdNotaFiscal,
                NumeroDocumento = x.t.NumeroDocumento,
                DataEmissao = x.t.DataEmissao,
                ValorTotal = x.t.ValorTotal,
                Saldo = x.t.ParcelaRecebers.Where(p => p.Status != "CANCELADA").Sum(p => (decimal?)p.Saldo) ?? 0m,
                Status = x.t.Status
            });
        }

        public async Task<PagedResult<TituloReceberListDto>> GetListPagedAsync(int page, int pageSize, string? search, string? status, CancellationToken ct)
        {
            var q = Query(search, status);
            var total = await q.CountAsync(ct);
            var items = await q.OrderByDescending(x => x.DataEmissao).ThenByDescending(x => x.IdTituloReceber)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
            return new PagedResult<TituloReceberListDto> { Page = page, PageSize = pageSize, TotalItems = total, Items = items };
        }

        public Task<List<TituloReceberExcelDto>> GetListExcelAsync(string? search, string? status, CancellationToken ct)
            => Query(search, status)
                .OrderByDescending(x => x.DataEmissao).ThenByDescending(x => x.IdTituloReceber)
                .Select(x => new TituloReceberExcelDto
                {
                    Cliente = x.ClienteNome,
                    NumeroDocumento = x.NumeroDocumento,
                    DataEmissao = x.DataEmissao,
                    ValorTotal = x.ValorTotal,
                    Saldo = x.Saldo,
                    Status = x.Status
                }).ToListAsync(ct);

        private IQueryable<ParcelaReceberListDto> ParcelasQuery()
            => from p in _db.ParcelaRecebers.AsNoTracking()
               join t in _db.TituloRecebers.AsNoTracking() on p.IdTituloReceber equals t.IdTituloReceber
               join c in _db.Clientes.AsNoTracking() on t.IdCliente equals c.IdCliente
               select new ParcelaReceberListDto
               {
                   IdParcelaReceber = p.IdParcelaReceber,
                   IdTituloReceber = p.IdTituloReceber,
                   IdCliente = t.IdCliente,
                   ClienteNome = c.Nome,
                   NumeroDocumento = t.NumeroDocumento,
                   Numero = p.Numero,
                   Desdobramento = p.Desdobramento,
                   VencimentoOriginal = p.VencimentoOriginal,
                   VencimentoAcordado = p.VencimentoAcordado,
                   ValorOriginal = p.ValorOriginal,
                   Saldo = p.Saldo,
                   Status = p.Status,
                   IdContaBancaria = p.IdContaBancaria,
                   NossoNumero = p.NossoNumero
               };

        public async Task<TituloReceberDetalheDto?> GetDetalheAsync(int id, CancellationToken ct)
        {
            var h = await Query(null, null).Where(x => x.IdTituloReceber == id).FirstOrDefaultAsync(ct);
            if (h == null) return null;
            var obs = await _db.TituloRecebers.AsNoTracking().Where(t => t.IdTituloReceber == id).Select(t => t.Observacao).FirstAsync(ct);
            var parcelas = await ParcelasQuery().Where(p => p.IdTituloReceber == id).OrderBy(p => p.Numero).ToListAsync(ct);
            return new TituloReceberDetalheDto
            {
                IdTituloReceber = h.IdTituloReceber, IdCliente = h.IdCliente, ClienteNome = h.ClienteNome, IdEmpresa = h.IdEmpresa,
                IdNotaFiscal = h.IdNotaFiscal, NumeroDocumento = h.NumeroDocumento, DataEmissao = h.DataEmissao,
                ValorTotal = h.ValorTotal, Saldo = h.Saldo, Status = h.Status, Observacao = obs, Parcelas = parcelas
            };
        }

        public async Task<PagedResult<ParcelaReceberListDto>> GetParcelasPagedAsync(int page, int pageSize, int? idCliente, string? status, DateOnly? de, DateOnly? ate, CancellationToken ct)
        {
            var q = ParcelasQuery();
            if (idCliente.HasValue) q = q.Where(p => p.IdCliente == idCliente.Value);
            if (!string.IsNullOrWhiteSpace(status))
            {
                var st = status.Trim().ToUpper();
                q = q.Where(p => p.Status == st);
            }
            // vencimento efetivo = acordado ?? original
            if (de.HasValue) q = q.Where(p => (p.VencimentoAcordado ?? p.VencimentoOriginal) >= de.Value);
            if (ate.HasValue) q = q.Where(p => (p.VencimentoAcordado ?? p.VencimentoOriginal) <= ate.Value);

            var total = await q.CountAsync(ct);
            var items = await q.OrderBy(p => p.VencimentoOriginal).ThenBy(p => p.IdParcelaReceber)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
            return new PagedResult<ParcelaReceberListDto> { Page = page, PageSize = pageSize, TotalItems = total, Items = items };
        }

        public Task<List<BaixaReceberItemDto>> GetBaixasDaParcelaAsync(int idParcela, CancellationToken ct)
            => _db.BaixaRecebers.AsNoTracking()
                .Where(b => b.IdParcelaReceber == idParcela)
                .OrderBy(b => b.DataBaixa).ThenBy(b => b.IdBaixaReceber)
                .Select(b => new BaixaReceberItemDto
                {
                    IdBaixaReceber = b.IdBaixaReceber, IdParcelaReceber = b.IdParcelaReceber, Tipo = b.Tipo, Valor = b.Valor,
                    DataPagamento = b.DataPagamento, DataBaixa = b.DataBaixa, IdUsuario = b.IdUsuario, Origem = b.Origem,
                    Motivo = b.Motivo, IdBaixaEstornada = b.IdBaixaEstornada
                }).ToListAsync(ct);

        public Task<TituloReceber?> GetTituloAsync(int id, CancellationToken ct)
            => _db.TituloRecebers.Include(t => t.ParcelaRecebers).FirstOrDefaultAsync(t => t.IdTituloReceber == id, ct);

        public Task<TituloReceber?> GetTituloByIdSimplesAsync(int id, CancellationToken ct)
            => _db.TituloRecebers.FirstOrDefaultAsync(t => t.IdTituloReceber == id, ct);

        public Task<ParcelaReceber?> GetParcelaAsync(int idParcela, CancellationToken ct)
            => _db.ParcelaRecebers.FirstOrDefaultAsync(p => p.IdParcelaReceber == idParcela, ct);

        public Task<List<ParcelaReceber>> GetParcelasByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct)
            => _db.ParcelaRecebers.Where(p => ids.Contains(p.IdParcelaReceber)).ToListAsync(ct);

        public Task<List<ParcelaReceber>> GetParcelasDoTituloAsync(int idTitulo, CancellationToken ct)
            => _db.ParcelaRecebers.Where(p => p.IdTituloReceber == idTitulo).ToListAsync(ct);

        public Task<BaixaReceber?> GetBaixaAsync(int idBaixa, CancellationToken ct)
            => _db.BaixaRecebers.FirstOrDefaultAsync(b => b.IdBaixaReceber == idBaixa, ct);

        public Task<List<BaixaReceber>> GetBaixasDaOperacaoAsync(int idParcela, DateTime dataBaixa, CancellationToken ct)
            => _db.BaixaRecebers.AsNoTracking()
                .Where(b => b.IdParcelaReceber == idParcela && b.DataBaixa == dataBaixa && b.Tipo != "ESTORNO")
                .ToListAsync(ct);

        public Task<bool> ExisteEstornoAsync(int idBaixa, CancellationToken ct)
            => _db.BaixaRecebers.AsNoTracking().AnyAsync(b => b.Tipo == "ESTORNO" && b.IdBaixaEstornada == idBaixa, ct);

        public Task<bool> TemPagamentoAsync(int idTitulo, CancellationToken ct)
            => _db.BaixaRecebers.AsNoTracking().AnyAsync(b => b.Tipo == "PAGAMENTO"
                && !_db.BaixaRecebers.Any(e => e.Tipo == "ESTORNO" && e.IdBaixaEstornada == b.IdBaixaReceber)
                && _db.ParcelaRecebers.Any(p => p.IdParcelaReceber == b.IdParcelaReceber && p.IdTituloReceber == idTitulo), ct);

        public Task<bool> ClienteExisteAsync(int idCliente, CancellationToken ct)
            => _db.Clientes.AsNoTracking().AnyAsync(c => c.IdCliente == idCliente, ct);

        public Task<bool> EmpresaExisteAsync(int idEmpresa, CancellationToken ct)
            => _db.Empresas.AsNoTracking().AnyAsync(e => e.IdEmpresa == idEmpresa, ct);

        public Task<bool> ContaBancariaExisteAsync(int idConta, CancellationToken ct)
            => _db.ContaBancaria.AsNoTracking().AnyAsync(c => c.IdContaBancaria == idConta, ct);

        public async Task AddTituloAsync(TituloReceber titulo, CancellationToken ct)
            => await _db.TituloRecebers.AddAsync(titulo, ct);

        public async Task AddBaixasAsync(IEnumerable<BaixaReceber> baixas, CancellationToken ct)
            => await _db.BaixaRecebers.AddRangeAsync(baixas, ct);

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

        public async Task LockTitulosAsync(IEnumerable<int> idsTitulo, CancellationToken ct)
        {
            if (!_db.Database.IsRelational()) return;
            foreach (var id in idsTitulo.Distinct().OrderBy(i => i))
                await _db.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT 1 FROM TituloReceber WITH (UPDLOCK, ROWLOCK) WHERE IdTituloReceber = {id}", ct);
        }

        public async Task SaveAsync(CancellationToken ct)
        {
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException("Parcela alterada por outro usuário, recarregue");
            }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql
                                               && (sql.Number == 2601 || sql.Number == 2627))
            {
                throw new ConflictException("Registro duplicado (chave de idempotência ou número de parcela).");
            }
        }
    }
}
