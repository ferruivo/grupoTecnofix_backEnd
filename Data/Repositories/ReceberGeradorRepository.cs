using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Financeiro;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class ReceberGeradorRepository : IReceberGeradorRepository
    {
        private readonly AppDbContext _db;

        public ReceberGeradorRepository(AppDbContext db) => _db = db;

        public Task<NotaFiscal?> GetNotaAsync(long idNotaFiscal, CancellationToken ct)
            => _db.NotaFiscals.AsNoTracking().FirstOrDefaultAsync(n => n.IdNotaFiscal == idNotaFiscal, ct);

        // NotaFiscal.IdNaturezaOperacao referencia Cfop.IdCfop (mesma resolucao de NotaFiscalPreviewRepository).
        public Task<Cfop?> GetCfopAsync(int idCfop, CancellationToken ct)
            => _db.Cfops.AsNoTracking().FirstOrDefaultAsync(c => c.IdCfop == idCfop, ct);

        public Task<Condicoespagamento?> GetCondicaoAsync(int idCondicao, CancellationToken ct)
            => _db.Condicoespagamentos.AsNoTracking().FirstOrDefaultAsync(c => c.IdCondicoespagamento == idCondicao, ct);

        public Task<bool> ClienteExisteAsync(int idCliente, CancellationToken ct)
            => _db.Clientes.AsNoTracking().AnyAsync(c => c.IdCliente == idCliente, ct);

        public Task<int?> GetDiaSemanaClienteAsync(int idCliente, CancellationToken ct)
            => _db.ClienteDiaPagamentos.AsNoTracking()
                .Where(x => x.IdCliente == idCliente).OrderBy(x => x.IdClienteDiaPagamento)
                .Select(x => (int?)x.DiaSemana).FirstOrDefaultAsync(ct);

        public Task<int?> GetEmpresaPrincipalIdAsync(CancellationToken ct)
            => _db.Empresas.AsNoTracking().OrderBy(e => e.RazaoSocial).Select(e => (int?)e.IdEmpresa).FirstOrDefaultAsync(ct);

        public Task<bool> ExisteParcelaDaNotaAsync(long idNotaFiscal, CancellationToken ct)
        {
            var prefixo = $"{idNotaFiscal}:";
            return _db.ParcelaRecebers.AsNoTracking().AnyAsync(p => p.ChaveIdempotencia.StartsWith(prefixo), ct);
        }

        public Task<int?> GetIdTituloDaNotaAsync(long idNotaFiscal, CancellationToken ct)
            => _db.TituloRecebers.AsNoTracking().Where(t => t.IdNotaFiscal == idNotaFiscal)
                .OrderBy(t => t.IdTituloReceber).Select(t => (int?)t.IdTituloReceber).FirstOrDefaultAsync(ct);

        public Task<List<TituloReceber>> GetTitulosDaNotaAsync(long idNotaFiscal, CancellationToken ct)
            => _db.TituloRecebers.Include(t => t.ParcelaRecebers).Where(t => t.IdNotaFiscal == idNotaFiscal).ToListAsync(ct);

        public async Task AddTituloAsync(TituloReceber titulo, CancellationToken ct)
            => await _db.TituloRecebers.AddAsync(titulo, ct);

        public Task<PendenciaFinanceira?> GetPendenciaAbertaAsync(long idNotaFiscal, string tipo, CancellationToken ct)
            => _db.PendenciaFinanceiras.FirstOrDefaultAsync(p => p.IdNotaFiscal == idNotaFiscal && p.Tipo == tipo && !p.Resolvida, ct);

        public async Task AddPendenciaAsync(PendenciaFinanceira p, CancellationToken ct)
            => await _db.PendenciaFinanceiras.AddAsync(p, ct);

        public async Task<PagedResult<PendenciaFinanceiraListDto>> GetPendenciasPagedAsync(int page, int pageSize, string? tipo, bool? resolvida, CancellationToken ct)
        {
            var q = from p in _db.PendenciaFinanceiras.AsNoTracking()
                    join n in _db.NotaFiscals.AsNoTracking() on p.IdNotaFiscal equals n.IdNotaFiscal into nj
                    from n in nj.DefaultIfEmpty()
                    select new { p, n };

            if (!string.IsNullOrWhiteSpace(tipo))
            {
                var t = tipo.Trim().ToUpper();
                q = q.Where(x => x.p.Tipo == t);
            }
            if (resolvida.HasValue) q = q.Where(x => x.p.Resolvida == resolvida.Value);

            var total = await q.CountAsync(ct);
            var items = await q.OrderByDescending(x => x.p.DataCadastro).ThenByDescending(x => x.p.IdPendenciaFinanceira)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(x => new PendenciaFinanceiraListDto
                {
                    IdPendenciaFinanceira = x.p.IdPendenciaFinanceira,
                    IdNotaFiscal = x.p.IdNotaFiscal,
                    NumeroNota = x.n != null ? x.n.NumeroNota : (long?)null,
                    Serie = x.n != null ? x.n.Serie : (int?)null,
                    Tipo = x.p.Tipo,
                    Motivo = x.p.Motivo,
                    Tentativas = x.p.Tentativas,
                    Resolvida = x.p.Resolvida,
                    DataResolucao = x.p.DataResolucao,
                    DataCadastro = x.p.DataCadastro
                }).ToListAsync(ct);
            return new PagedResult<PendenciaFinanceiraListDto> { Page = page, PageSize = pageSize, TotalItems = total, Items = items };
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

        public virtual async Task SaveAsync(CancellationToken ct)
        {
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException("Registro alterado por outro usuário, recarregue");
            }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql
                                               && (sql.Number == 2601 || sql.Number == 2627))
            {
                throw new RegistroDuplicadoException(ex);
            }
        }

        public void DescartarPendentes()
        {
            // Filhos (parcelas) antes dos pais: destacar o titulo primeiro "corta" a FK obrigatoria das parcelas ainda rastreadas
            // (a ordem de Entries() nao e garantida, ex.: apos ChangeTracker.Clear()).
            var pendentes = _db.ChangeTracker.Entries()
                .Where(e => (e.Entity is TituloReceber || e.Entity is ParcelaReceber || e.Entity is PendenciaFinanceira)
                            && (e.State == EntityState.Added || e.State == EntityState.Modified))
                .OrderBy(e => e.Entity is ParcelaReceber ? 0 : 1)
                .ToList();
            foreach (var e in pendentes)
                e.State = EntityState.Detached;
        }
    }
}
