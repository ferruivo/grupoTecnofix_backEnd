using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.TituloPagar;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class TitulosPagarRepository : ITitulosPagarRepository
    {
        private readonly AppDbContext _db;

        public TitulosPagarRepository(AppDbContext db) => _db = db;

        private IQueryable<TituloPagarListDto> Query(TituloPagarFiltro f)
        {
            var q = from t in _db.TituloPagars.AsNoTracking()
                    join fo in _db.Fornecedores.AsNoTracking() on t.IdFornecedor equals fo.IdFornecedor
                    select new { t, Nome = fo.Razaosocial ?? fo.Fantasia ?? "" };

            if (!string.IsNullOrWhiteSpace(f.Status))
            {
                var st = f.Status.Trim().ToUpper();
                q = q.Where(x => x.t.Status == st);
            }
            if (f.IdFornecedor.HasValue) q = q.Where(x => x.t.IdFornecedor == f.IdFornecedor.Value);
            if (f.ForaDoFluxo.HasValue) q = q.Where(x => x.t.ForaDoFluxo == f.ForaDoFluxo.Value);
            if (!string.IsNullOrWhiteSpace(f.Search))
            {
                var s = f.Search.Trim();
                q = q.Where(x => (x.t.NumeroDocumento != null && x.t.NumeroDocumento.Contains(s)) || x.Nome.Contains(s));
            }
            if (f.Vencidas)
            {
                var hoje = f.Hoje;
                q = q.Where(x => x.t.ParcelaPagars.Any(p => (p.Status == "ABERTA" || p.Status == "PARCIAL") && p.Vencimento < hoje));
            }
            if (f.AVencerDias.HasValue)
            {
                var hoje = f.Hoje;
                var ate = f.Hoje.AddDays(f.AVencerDias.Value);
                q = q.Where(x => x.t.ParcelaPagars.Any(p => (p.Status == "ABERTA" || p.Status == "PARCIAL") && p.Vencimento >= hoje && p.Vencimento <= ate));
            }
            if (f.VencimentoDe.HasValue)
            {
                var de = f.VencimentoDe.Value;
                q = q.Where(x => x.t.ParcelaPagars.Any(p => p.Vencimento >= de));
            }
            if (f.VencimentoAte.HasValue)
            {
                var ate = f.VencimentoAte.Value;
                q = q.Where(x => x.t.ParcelaPagars.Any(p => p.Vencimento <= ate));
            }

            return q.Select(x => new TituloPagarListDto
            {
                IdTituloPagar = x.t.IdTituloPagar,
                IdFornecedor = x.t.IdFornecedor,
                FornecedorNome = x.Nome,
                IdEmpresa = x.t.IdEmpresa,
                IdPlanoConta = x.t.IdPlanoConta,
                IdTipoPagamento = x.t.IdTipoPagamento,
                NumeroDocumento = x.t.NumeroDocumento,
                DocPagamento = x.t.DocPagamento,
                DataEmissao = x.t.DataEmissao,
                ValorTotal = x.t.ValorTotal,
                Saldo = x.t.ParcelaPagars.Where(p => p.Status != "CANCELADA").Sum(p => (decimal?)p.Saldo) ?? 0m,
                ForaDoFluxo = x.t.ForaDoFluxo,
                Status = x.t.Status
            });
        }

        public async Task<PagedResult<TituloPagarListDto>> GetListPagedAsync(int page, int pageSize, TituloPagarFiltro filtro, CancellationToken ct)
        {
            var q = Query(filtro);
            var total = await q.CountAsync(ct);
            var items = await q.OrderByDescending(x => x.DataEmissao).ThenByDescending(x => x.IdTituloPagar)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
            return new PagedResult<TituloPagarListDto> { Page = page, PageSize = pageSize, TotalItems = total, Items = items };
        }

        public Task<List<TituloPagarExcelDto>> GetListExcelAsync(TituloPagarFiltro filtro, CancellationToken ct)
            => Query(filtro)
                .OrderByDescending(x => x.DataEmissao).ThenByDescending(x => x.IdTituloPagar)
                .Select(x => new TituloPagarExcelDto
                {
                    Fornecedor = x.FornecedorNome,
                    NumeroDocumento = x.NumeroDocumento,
                    DataEmissao = x.DataEmissao,
                    ValorTotal = x.ValorTotal,
                    Saldo = x.Saldo,
                    ForaDoFluxo = x.ForaDoFluxo,
                    Status = x.Status
                }).ToListAsync(ct);

        private IQueryable<ParcelaPagarListDto> ParcelasQuery()
            => from p in _db.ParcelaPagars.AsNoTracking()
               join t in _db.TituloPagars.AsNoTracking() on p.IdTituloPagar equals t.IdTituloPagar
               join fo in _db.Fornecedores.AsNoTracking() on t.IdFornecedor equals fo.IdFornecedor
               select new ParcelaPagarListDto
               {
                   IdParcelaPagar = p.IdParcelaPagar,
                   IdTituloPagar = p.IdTituloPagar,
                   IdFornecedor = t.IdFornecedor,
                   FornecedorNome = fo.Razaosocial ?? fo.Fantasia ?? "",
                   NumeroDocumento = t.NumeroDocumento,
                   ForaDoFluxo = t.ForaDoFluxo,
                   Numero = p.Numero,
                   Vencimento = p.Vencimento,
                   Valor = p.Valor,
                   Saldo = p.Saldo,
                   Status = p.Status,
                   IdContaBancaria = p.IdContaBancaria
               };

        public async Task<TituloPagarDetalheDto?> GetDetalheAsync(int id, CancellationToken ct)
        {
            var h = await Query(new TituloPagarFiltro()).Where(x => x.IdTituloPagar == id).FirstOrDefaultAsync(ct);
            if (h == null) return null;
            var obs = await _db.TituloPagars.AsNoTracking().Where(t => t.IdTituloPagar == id).Select(t => t.Observacao).FirstAsync(ct);
            var parcelas = await ParcelasQuery().Where(p => p.IdTituloPagar == id).OrderBy(p => p.Numero).ToListAsync(ct);
            return new TituloPagarDetalheDto
            {
                IdTituloPagar = h.IdTituloPagar, IdFornecedor = h.IdFornecedor, FornecedorNome = h.FornecedorNome, IdEmpresa = h.IdEmpresa,
                IdPlanoConta = h.IdPlanoConta, IdTipoPagamento = h.IdTipoPagamento, NumeroDocumento = h.NumeroDocumento,
                DocPagamento = h.DocPagamento, DataEmissao = h.DataEmissao, ValorTotal = h.ValorTotal, Saldo = h.Saldo,
                ForaDoFluxo = h.ForaDoFluxo, Status = h.Status, Observacao = obs, Parcelas = parcelas
            };
        }

        public async Task<PagedResult<ParcelaPagarListDto>> GetParcelasPagedAsync(int page, int pageSize, TituloPagarFiltro f, CancellationToken ct)
        {
            var q = ParcelasQuery();
            if (f.IdFornecedor.HasValue) q = q.Where(p => p.IdFornecedor == f.IdFornecedor.Value);
            if (f.ForaDoFluxo.HasValue) q = q.Where(p => p.ForaDoFluxo == f.ForaDoFluxo.Value);
            if (!string.IsNullOrWhiteSpace(f.Status))
            {
                var st = f.Status.Trim().ToUpper();
                q = q.Where(p => p.Status == st);
            }
            if (!string.IsNullOrWhiteSpace(f.Search))
            {
                var s = f.Search.Trim();
                q = q.Where(p => (p.NumeroDocumento != null && p.NumeroDocumento.Contains(s)) || p.FornecedorNome.Contains(s));
            }
            if (f.Vencidas)
            {
                var hoje = f.Hoje;
                q = q.Where(p => (p.Status == "ABERTA" || p.Status == "PARCIAL") && p.Vencimento < hoje);
            }
            if (f.AVencerDias.HasValue)
            {
                var hoje = f.Hoje;
                var ate = f.Hoje.AddDays(f.AVencerDias.Value);
                q = q.Where(p => (p.Status == "ABERTA" || p.Status == "PARCIAL") && p.Vencimento >= hoje && p.Vencimento <= ate);
            }
            if (f.VencimentoDe.HasValue) q = q.Where(p => p.Vencimento >= f.VencimentoDe.Value);
            if (f.VencimentoAte.HasValue) q = q.Where(p => p.Vencimento <= f.VencimentoAte.Value);

            var total = await q.CountAsync(ct);
            var items = await q.OrderBy(p => p.Vencimento).ThenBy(p => p.IdParcelaPagar)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
            return new PagedResult<ParcelaPagarListDto> { Page = page, PageSize = pageSize, TotalItems = total, Items = items };
        }

        public Task<List<BaixaPagarItemDto>> GetBaixasDaParcelaAsync(int idParcela, CancellationToken ct)
            => _db.BaixaPagars.AsNoTracking()
                .Where(b => b.IdParcelaPagar == idParcela)
                .OrderBy(b => b.DataBaixa).ThenBy(b => b.IdBaixaPagar)
                .Select(b => new BaixaPagarItemDto
                {
                    IdBaixaPagar = b.IdBaixaPagar, IdParcelaPagar = b.IdParcelaPagar, Tipo = b.Tipo, Valor = b.Valor,
                    DataPagamento = b.DataPagamento, DataBaixa = b.DataBaixa, IdUsuario = b.IdUsuario, Origem = b.Origem,
                    Motivo = b.Motivo, IdBaixaEstornada = b.IdBaixaEstornada
                }).ToListAsync(ct);

        public Task<TituloPagar?> GetTituloAsync(int id, CancellationToken ct)
            => _db.TituloPagars.Include(t => t.ParcelaPagars).FirstOrDefaultAsync(t => t.IdTituloPagar == id, ct);

        public Task<TituloPagar?> GetTituloByIdSimplesAsync(int id, CancellationToken ct)
            => _db.TituloPagars.FirstOrDefaultAsync(t => t.IdTituloPagar == id, ct);

        public Task<ParcelaPagar?> GetParcelaAsync(int idParcela, CancellationToken ct)
            => _db.ParcelaPagars.FirstOrDefaultAsync(p => p.IdParcelaPagar == idParcela, ct);

        public Task<List<ParcelaPagar>> GetParcelasByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct)
            => _db.ParcelaPagars.Where(p => ids.Contains(p.IdParcelaPagar)).ToListAsync(ct);

        public Task<List<ParcelaPagar>> GetParcelasDoTituloAsync(int idTitulo, CancellationToken ct)
            => _db.ParcelaPagars.Where(p => p.IdTituloPagar == idTitulo).ToListAsync(ct);

        public Task<BaixaPagar?> GetBaixaAsync(int idBaixa, CancellationToken ct)
            => _db.BaixaPagars.FirstOrDefaultAsync(b => b.IdBaixaPagar == idBaixa, ct);

        public Task<List<BaixaPagar>> GetBaixasDaOperacaoAsync(int idParcela, DateTime dataBaixa, CancellationToken ct)
            => _db.BaixaPagars.AsNoTracking()
                .Where(b => b.IdParcelaPagar == idParcela && b.DataBaixa == dataBaixa && b.Tipo != "ESTORNO")
                .ToListAsync(ct);

        public Task<bool> ExisteEstornoAsync(int idBaixa, CancellationToken ct)
            => _db.BaixaPagars.AsNoTracking().AnyAsync(b => b.Tipo == "ESTORNO" && b.IdBaixaEstornada == idBaixa, ct);

        public Task<bool> TemPagamentoAsync(int idTitulo, CancellationToken ct)
            => _db.BaixaPagars.AsNoTracking().AnyAsync(b => b.Tipo == "PAGAMENTO"
                && !_db.BaixaPagars.Any(e => e.Tipo == "ESTORNO" && e.IdBaixaEstornada == b.IdBaixaPagar)
                && _db.ParcelaPagars.Any(p => p.IdParcelaPagar == b.IdParcelaPagar && p.IdTituloPagar == idTitulo), ct);

        public Task<bool> ParcelaTemPagamentoAsync(int idParcela, CancellationToken ct)
            => _db.BaixaPagars.AsNoTracking().AnyAsync(b => b.Tipo == "PAGAMENTO" && b.IdParcelaPagar == idParcela
                && !_db.BaixaPagars.Any(e => e.Tipo == "ESTORNO" && e.IdBaixaEstornada == b.IdBaixaPagar), ct);

        public Task<bool> FornecedorExisteAsync(int idFornecedor, CancellationToken ct)
            => _db.Fornecedores.AsNoTracking().AnyAsync(f => f.IdFornecedor == idFornecedor, ct);

        public Task<bool> EmpresaExisteAsync(int idEmpresa, CancellationToken ct)
            => _db.Empresas.AsNoTracking().AnyAsync(e => e.IdEmpresa == idEmpresa, ct);

        public Task<bool> PlanoContaAtivoAsync(int idPlanoConta, CancellationToken ct)
            => _db.PlanoConta.AsNoTracking().AnyAsync(p => p.IdPlanoConta == idPlanoConta && p.Ativo, ct);

        public Task<bool> PlanoContaExisteAsync(int idPlanoConta, CancellationToken ct)
            => _db.PlanoConta.AsNoTracking().AnyAsync(p => p.IdPlanoConta == idPlanoConta, ct);

        public Task<bool> TipoPagamentoExisteAsync(int idTipoPagamento, CancellationToken ct)
            => _db.TipoPagamentos.AsNoTracking().AnyAsync(p => p.IdTipoPagamento == idTipoPagamento, ct);

        public Task<bool> ContaBancariaExisteAsync(int idConta, CancellationToken ct)
            => _db.ContaBancaria.AsNoTracking().AnyAsync(c => c.IdContaBancaria == idConta, ct);

        public Task<Condicoespagamento?> GetCondicaoAsync(int idCondicao, CancellationToken ct)
            => _db.Condicoespagamentos.AsNoTracking().FirstOrDefaultAsync(c => c.IdCondicoespagamento == idCondicao, ct);

        public async Task AddTituloAsync(TituloPagar titulo, CancellationToken ct)
            => await _db.TituloPagars.AddAsync(titulo, ct);

        public async Task AddBaixasAsync(IEnumerable<BaixaPagar> baixas, CancellationToken ct)
            => await _db.BaixaPagars.AddRangeAsync(baixas, ct);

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
                    $"SELECT 1 FROM TituloPagar WITH (UPDLOCK, ROWLOCK) WHERE IdTituloPagar = {id}", ct);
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
                throw new ConflictException("Registro duplicado (número de parcela).");
            }
        }
    }
}
