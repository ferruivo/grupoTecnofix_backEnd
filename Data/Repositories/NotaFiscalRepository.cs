using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.NotaFiscal;
using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class NotaFiscalRepository : INotaFiscalRepository
    {
        private readonly AppDbContext _db;

        public Task<List<ProdutoImportacaoInfo>> ListProdutosPorCodigosAsync(IEnumerable<string> codigosSomenteAlfanumericos, CancellationToken ct = default)
        {
            var lista = codigosSomenteAlfanumericos.Distinct().ToList();
            return _db.Set<Produto>().AsNoTracking()
                .Where(p => lista.Contains(p.Codigo.Replace(".", "").Replace("-", "").Replace(" ", "")))
                .Select(p => new ProdutoImportacaoInfo(p.IdProduto, p.Codigo, p.Descricao, p.Ncm, p.Unidade))
                .ToListAsync(ct);
        }

        public NotaFiscalRepository(AppDbContext db)
        {
            _db = db;
        }

        public async Task<PagedResult<NotaFiscalListDto>> GetListPagedAsync(NotasFiscaisQueryDto queryDto, CancellationToken ct = default)
        {
            var page = queryDto.Page;
            var pageSize = queryDto.PageSize;
            var search = queryDto.Search;
            var status = queryDto.Status;
            var dataInicio = queryDto.DataInicio;
            var dataFim = queryDto.DataFim;

            if (page <= 0)
                page = 1;
            if (pageSize <= 0)
                pageSize = 10;

            var query = _db.Set<NotaFiscal>().AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(n =>
                    n.NumeroNota.ToString().Contains(s) ||
                    n.Serie.ToString().Contains(s) ||
                    n.Modelo.Contains(s) ||
                    (n.ChaveAcesso != null && n.ChaveAcesso.Contains(s)) ||
                    n.TipoMovimento.Contains(s) ||
                    n.TipoOperacao.Contains(s) ||
                    n.Status.Contains(s) ||
                    (n.IdNfe != null && n.IdNfe.Contains(s)));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                var st = status.Trim().ToUpper();
                query = query.Where(n => n.Status.ToUpper() == st);
            }

            if (queryDto.IdDestinatario.HasValue)
            {
                var idDest = queryDto.IdDestinatario.Value;
                var fornecedor = string.Equals(queryDto.TipoDestinatario?.Trim(), "F", StringComparison.OrdinalIgnoreCase);
                query = query.Where(n => n.IdDestinatario == idDest
                    && (fornecedor ? n.TipoDestinatario == "F" : (n.TipoDestinatario == null || n.TipoDestinatario != "F")));
            }

            if (queryDto.SomenteComChave == true)
                query = query.Where(n => n.ChaveAcesso != null && n.ChaveAcesso != "");

            if (dataInicio.HasValue)
            {
                var dataIni = DateOnly.FromDateTime(dataInicio.Value.Date);
                query = query.Where(n => n.DataEmissao >= dataIni);
            }
            if (dataFim.HasValue)
            {
                var dataFimOnly = DateOnly.FromDateTime(dataFim.Value.Date);
                query = query.Where(n => n.DataEmissao <= dataFimOnly);
            }

            var total = await query.CountAsync(ct);

            var items = await query
                .OrderByDescending(n => n.DataEmissao)
                .ThenByDescending(n => n.NumeroNota)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(n => new NotaFiscalListDto
                {
                    IdNotaFiscal = n.IdNotaFiscal,
                    NumeroNota = n.NumeroNota,
                    Serie = n.Serie,
                    DataEmissao = n.DataEmissao,
                    TipoMovimento = n.TipoMovimento,
                    TipoOperacao = n.TipoOperacao,
                    Status = n.Status,
                    ValorNota = n.ValorNota,
                    IdDestinatario = n.IdDestinatario,
                    // Fornecedor (TipoDestinatario 'F') vem da tabela de fornecedores; antes saía sempre de clientes.
                    Destinatario = (n.TipoDestinatario == "F"
                        ? _db.Fornecedores.Where(f => f.IdFornecedor == n.IdDestinatario).Select(f => f.Fantasia ?? f.Razaosocial).FirstOrDefault()
                        : _db.Clientes.Where(c => c.IdCliente == n.IdDestinatario).Select(c => c.Fantasia).FirstOrDefault()) ?? string.Empty,
                    IdNfe = n.IdNfe,
                    TipoDestinatario = n.TipoDestinatario,
                    ChaveAcesso = n.ChaveAcesso
                })
                .ToListAsync(ct);

            return new PagedResult<NotaFiscalListDto>
            {
                Page = page,
                PageSize = pageSize,
                TotalItems = total,
                Items = items
            };
        }

        public async Task<NotaFiscal?> GetByIdAsync(long idNotaFiscal, CancellationToken ct = default)
        {
            return await _db.Set<NotaFiscal>()
                .AsNoTracking()
                .Include(x => x.NotaFiscalItems)
                    .ThenInclude(x => x.NotaFiscalItemTributos)
                .Include(x => x.NotaFiscalEventos)
                .Include(x => x.NotaFiscalReferencias)
                .Include(x => x.ComercioExterior)
                .Include(x => x.NotaFiscalItems)
                    .ThenInclude(x => x.Importacao)
                .FirstOrDefaultAsync(x => x.IdNotaFiscal == idNotaFiscal, ct);
        }

        public async Task<NotaFiscal?> GetByNumeroAsync(long numeroNota, int serie, string modelo, CancellationToken ct = default)
        {
            return await _db.Set<NotaFiscal>()
                .AsNoTracking()
                .Include(x => x.NotaFiscalItems)
                    .ThenInclude(x => x.NotaFiscalItemTributos)
                .Include(x => x.NotaFiscalEventos)
                .Include(x => x.NotaFiscalReferencias)
                .Include(x => x.ComercioExterior)
                .Include(x => x.NotaFiscalItems)
                    .ThenInclude(x => x.Importacao)
                .FirstOrDefaultAsync(x =>
                    x.NumeroNota == numeroNota &&
                    x.Serie == serie &&
                    x.Modelo == modelo, ct);
        }

        public async Task<List<NotaFiscal>> GetAllAsync(CancellationToken ct = default)
        {
            return await _db.Set<NotaFiscal>()
                .AsNoTracking()
                .OrderByDescending(x => x.DataEmissao)
                .ThenByDescending(x => x.NumeroNota)
                .ToListAsync(ct);
        }

        public async Task<NotaFiscal> AddAsync(NotaFiscal notaFiscal, CancellationToken ct = default)
        {
            // Use the EF Core execution strategy to support retries when the provider
            // is configured with EnableRetryOnFailure. The whole unit (transaction + ops)
            // must be executed inside the strategy.
            var strategy = _db.Database.CreateExecutionStrategy();

            NotaFiscal result = null!;

            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

                // compute next NumeroNota scoped by Serie + Modelo to respect uniqueness
                var lastNumero = await _db.Set<NotaFiscal>()
                    .Where(n => n.Serie == notaFiscal.Serie && n.Modelo == notaFiscal.Modelo)
                    .MaxAsync(n => (long?)n.NumeroNota, ct) ?? 0L;

                notaFiscal.NumeroNota = lastNumero + 1;

                // Add nota fiscal (includes items and tributos if present in the object graph)
                // ensure relationships are wired up: set navigation on tributos to their item
                if (notaFiscal.NotaFiscalItems != null)
                {
                    foreach (var it in notaFiscal.NotaFiscalItems)
                    {
                        if (it.NotaFiscalItemTributos != null)
                        {
                            foreach (var tr in it.NotaFiscalItemTributos)
                            {
                                // set navigation so EF knows the relationship
                                tr.IdNotaFiscalItemNavigation = it;
                            }
                        }
                    }
                }

                // Somente consumos SEPARADOS (Notafiscal == 0) podem ser faturados (Delphi: cl.notafiscal = 0).
                var consumoIdsPre = notaFiscal.NotaFiscalItems?
                    .Where(i => i.IdConsumo.HasValue)
                    .Select(i => i.IdConsumo!.Value)
                    .Distinct()
                    .ToList();
                if (consumoIdsPre != null && consumoIdsPre.Count > 0)
                {
                    var estados = await _db.Consumolotes.AsNoTracking()
                        .Where(c => consumoIdsPre.Contains(c.IdConsumolote))
                        .Select(c => new { c.IdConsumolote, c.Notafiscal })
                        .ToListAsync(ct);
                    var faltando = consumoIdsPre.Except(estados.Select(e => e.IdConsumolote)).ToList();
                    if (faltando.Count > 0)
                        throw new GrupoTecnofix_Api.Utils.ConflictException($"Consumo(s) {string.Join(", ", faltando)} não encontrado(s).");
                    var invalidos = estados.Where(e => e.Notafiscal != GrupoTecnofix_Api.Utils.ConsumoLoteStatus.Separado).Select(e => e.IdConsumolote).ToList();
                    if (invalidos.Count > 0)
                        throw new GrupoTecnofix_Api.Utils.ConflictException($"Consumo(s) {string.Join(", ", invalidos)} não está(ão) separado(s) ou já foi(ram) faturado(s).");
                }

                _db.Set<NotaFiscal>().Add(notaFiscal);
                await _db.SaveChangesAsync(ct);

                // If any items reference IdConsumo, update corresponding Consumolote.Notafiscal
                var consumoIds = notaFiscal.NotaFiscalItems?
                    .Where(i => i.IdConsumo.HasValue)
                    .Select(i => i.IdConsumo!.Value)
                    .Distinct()
                    .ToList();

                if (consumoIds != null && consumoIds.Count > 0)
                {
                    var consumos = await _db.Consumolotes
                        .Where(c => consumoIds.Contains(c.IdConsumolote))
                        .ToListAsync(ct);

                    foreach (var c in consumos)
                    {
                        c.Notafiscal = notaFiscal.NumeroNota;
                    }

                    await _db.SaveChangesAsync(ct);
                }

                await transaction.CommitAsync(ct);

                result = notaFiscal;
            });

            return result;
        }

        public async Task UpdateAsync(NotaFiscal notaFiscal, CancellationToken ct = default)
        {
            notaFiscal.DataAlteracao = DateTime.Now;

            _db.Set<NotaFiscal>().Update(notaFiscal);

            await _db.SaveChangesAsync(ct);
        }

        public async Task DeleteAsync(long idNotaFiscal, CancellationToken ct = default)
        {
            var notaFiscal = await _db.Set<NotaFiscal>()
                .FirstOrDefaultAsync(x => x.IdNotaFiscal == idNotaFiscal, ct);

            if (notaFiscal is null)
                return;

            _db.Set<NotaFiscal>().Remove(notaFiscal);

            await _db.SaveChangesAsync(ct);
        }

        public async Task AddItemAsync(NotaFiscalItem item, CancellationToken ct = default)
        {
            _db.Set<NotaFiscalItem>().Add(item);

            await _db.SaveChangesAsync(ct);
        }

        public async Task AddTributoItemAsync(NotaFiscalItemTributo tributo, CancellationToken ct = default)
        {
            _db.Set<NotaFiscalItemTributo>().Add(tributo);

            await _db.SaveChangesAsync(ct);
        }

        public async Task AddEventoAsync(NotaFiscalEvento evento, CancellationToken ct = default)
        {
            _db.Set<NotaFiscalEvento>().Add(evento);

            await _db.SaveChangesAsync(ct);
        }

        public void RemoverTributos(IEnumerable<NotaFiscalItemTributo> tributos)
        {
            _db.Set<NotaFiscalItemTributo>().RemoveRange(tributos);
        }

        public void RemoverItens(IEnumerable<NotaFiscalItem> itens)
        {
            _db.Set<NotaFiscalItem>().RemoveRange(itens);
        }

        public async Task<bool> ExistsAsync(long idNotaFiscal, CancellationToken ct = default)
        {
            return await _db.Set<NotaFiscal>()
                .AnyAsync(x => x.IdNotaFiscal == idNotaFiscal, ct);
        }

        public async Task<NotaFiscal?> GetByIdForUpdateAsync(long idNotaFiscal, CancellationToken ct = default)
        {
            return await _db.Set<NotaFiscal>()
                .Include(x => x.NotaFiscalItems)
                    .ThenInclude(x => x.NotaFiscalItemTributos)
                .Include(x => x.NotaFiscalEventos)
                .Include(x => x.NotaFiscalReferencias)
                .Include(x => x.ComercioExterior)
                .Include(x => x.NotaFiscalItems)
                    .ThenInclude(x => x.Importacao)
                .FirstOrDefaultAsync(x => x.IdNotaFiscal == idNotaFiscal, ct);
        }

        public async Task<(string Status, string? Protocolo, DateTime? DataAlteracao)?> GetEstadoEmissaoAsync(long idNotaFiscal, CancellationToken ct = default)
        {
            var r = await _db.Set<NotaFiscal>().AsNoTracking()
                .Where(x => x.IdNotaFiscal == idNotaFiscal)
                .Select(x => new { x.Status, x.ProtocoloAutorizacao, x.DataAlteracao })
                .FirstOrDefaultAsync(ct);
            return r == null ? null : (r.Status, r.ProtocoloAutorizacao, r.DataAlteracao);
        }

        public async Task<bool> TentarIniciarEmissaoAsync(long idNotaFiscal, DateTime staleAntesDe, CancellationToken ct = default)
        {
            var agora = DateTime.Now;
            var n = await _db.Set<NotaFiscal>()
                .Where(x => x.IdNotaFiscal == idNotaFiscal
                    && (x.ProtocoloAutorizacao == null || x.ProtocoloAutorizacao == "")
                    && ((x.Status != "AUTORIZADA" && x.Status != "CANCELADA" && x.Status != "EM_PROCESSAMENTO")
                        || (x.Status == "EM_PROCESSAMENTO" && (x.DataAlteracao == null || x.DataAlteracao < staleAntesDe))))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Status, "EM_PROCESSAMENTO")
                    .SetProperty(x => x.DataAlteracao, agora), ct);
            return n > 0;
        }

        public async Task LiberarReservaAsync(long idNotaFiscal, string statusAnterior, CancellationToken ct = default)
        {
            var agora = DateTime.Now;
            await _db.Set<NotaFiscal>()
                .Where(x => x.IdNotaFiscal == idNotaFiscal && x.Status == "EM_PROCESSAMENTO")
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Status, statusAnterior)
                    .SetProperty(x => x.DataAlteracao, agora), ct);
        }

        public Task DeleteAsync(NotaFiscal notaFiscal, CancellationToken ct = default)
        {
            _db.Set<NotaFiscal>().Remove(notaFiscal);

            return Task.CompletedTask;
        }

        public async Task DeleteELiberarConsumosAsync(NotaFiscal notaFiscal, CancellationToken ct = default)
        {
            var strategy = _db.Database.CreateExecutionStrategy();

            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _db.Database.BeginTransactionAsync(ct);

                // NumeroNota é único só por Serie+Modelo; por isso reverte apenas os consumos
                // referenciados pelos itens desta nota E ainda carimbados com o número dela.
                var consumoIds = (notaFiscal.NotaFiscalItems ?? new List<NotaFiscalItem>())
                    .Where(i => i.IdConsumo.HasValue)
                    .Select(i => i.IdConsumo!.Value)
                    .Distinct()
                    .ToList();

                if (consumoIds.Count > 0)
                {
                    var consumos = await _db.Consumolotes
                        .Where(c => consumoIds.Contains(c.IdConsumolote) && c.Notafiscal == notaFiscal.NumeroNota)
                        .ToListAsync(ct);

                    foreach (var c in consumos)
                        c.Notafiscal = GrupoTecnofix_Api.Utils.ConsumoLoteStatus.Separado;
                }

                // FKs são ClientSetNull: remove filhos explicitamente (tributos -> itens -> eventos -> nota).
                foreach (var it in notaFiscal.NotaFiscalItems.ToList())
                {
                    _db.Set<NotaFiscalItemTributo>().RemoveRange(it.NotaFiscalItemTributos.ToList());
                    _db.Set<NotaFiscalItem>().Remove(it);
                }
                _db.Set<NotaFiscalEvento>().RemoveRange(notaFiscal.NotaFiscalEventos.ToList());
                _db.Set<NotaFiscal>().Remove(notaFiscal);

                await _db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            });
        }

        public async Task SaveAsync(CancellationToken ct = default)
        {
            await _db.SaveChangesAsync(ct);
        }
    }
}
