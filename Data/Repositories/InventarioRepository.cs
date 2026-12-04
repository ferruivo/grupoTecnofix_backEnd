using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Inventario;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    /// <summary>
    /// INVENTARIO (legado UInventario). Unico ponto que escreve em LOTES.Quantidade a partir do inventario:
    /// somente em <see cref="ConfirmarAsync"/>, em transacao, por DELTA com guarda de saldo (nunca sobrescreve).
    /// </summary>
    public class InventarioRepository : IInventarioRepository
    {
        public const int MaxItens = 1000;
        private readonly AppDbContext _db;

        public InventarioRepository(AppDbContext db) => _db = db;

        // ------------------------------------------------------------------ leitura

        private IQueryable<Inventario> Filtrar(InventarioFiltro f)
        {
            var q = _db.Inventarios.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(f.Status)) { var s = f.Status.Trim().ToUpper(); q = q.Where(x => x.Status == s); }
            if (f.DataIni.HasValue) q = q.Where(x => x.DataAbertura >= f.DataIni.Value.Date);
            if (f.DataFim.HasValue) { var fim = f.DataFim.Value.Date.AddDays(1); q = q.Where(x => x.DataAbertura < fim); }
            if (int.TryParse(f.Search?.Trim(), out var id)) q = q.Where(x => x.IdInventario == id);
            return q;
        }

        public async Task<PagedResult<InventarioListDto>> GetListPagedAsync(int page, int pageSize, InventarioFiltro filtro, CancellationToken ct)
        {
            var q = Filtrar(filtro);
            var total = await q.CountAsync(ct);

            var items = await q.OrderByDescending(x => x.IdInventario)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(x => new InventarioListDto
                {
                    IdInventario = x.IdInventario,
                    DataAbertura = x.DataAbertura,
                    UsuarioAbertura = _db.Usuarios.Where(u => u.IdUsuario == x.IdUsuarioAbertura).Select(u => u.NomeCompleto).FirstOrDefault(),
                    Status = x.Status,
                    Observacao = x.Observacao,
                    QtdItens = x.Itens.Count,
                    QtdContados = x.Itens.Count(i => i.SaldoContado != null),
                    QtdDivergentes = x.Itens.Count(i => i.Diferenca != null && i.Diferenca != 0),
                    DataFechamento = x.DataFechamento
                }).ToListAsync(ct);

            return new PagedResult<InventarioListDto> { Page = page, PageSize = pageSize, TotalItems = total, Items = items };
        }

        public async Task<InventarioDto?> GetDetalheAsync(int id, CancellationToken ct)
        {
            var inv = await _db.Inventarios.AsNoTracking().FirstOrDefaultAsync(x => x.IdInventario == id, ct);
            if (inv == null) return null;

            var dto = new InventarioDto
            {
                IdInventario = inv.IdInventario,
                DataAbertura = inv.DataAbertura,
                IdUsuarioAbertura = inv.IdUsuarioAbertura,
                Status = inv.Status,
                Observacao = inv.Observacao,
                FiltroIdProduto = inv.FiltroIdProduto,
                FiltroIdLote = inv.FiltroIdLote,
                FiltroPrateleira = inv.FiltroPrateleira,
                DataFechamento = inv.DataFechamento,
                UsuarioAbertura = inv.IdUsuarioAbertura == null ? null
                    : await _db.Usuarios.AsNoTracking().Where(u => u.IdUsuario == inv.IdUsuarioAbertura).Select(u => u.NomeCompleto).FirstOrDefaultAsync(ct),
                UsuarioFechamento = inv.IdUsuarioFechamento == null ? null
                    : await _db.Usuarios.AsNoTracking().Where(u => u.IdUsuario == inv.IdUsuarioFechamento).Select(u => u.NomeCompleto).FirstOrDefaultAsync(ct)
            };

            var aberto = inv.Status == "ABERTO";
            var itens = await (
                from i in _db.InventarioItens.AsNoTracking()
                where i.IdInventario == id
                join l in _db.Lotes.AsNoTracking() on i.IdLote equals l.IdLote
                join p in _db.Produtos.AsNoTracking() on i.IdProduto equals p.IdProduto into ps
                from p in ps.DefaultIfEmpty()
                join pc in _db.PedidosCompras.AsNoTracking() on l.PedidoCompra equals pc.IdPedidoCompra into pcs
                from pc in pcs.DefaultIfEmpty()
                join f in _db.Fornecedores.AsNoTracking() on pc.IdFornecedor equals f.IdFornecedor into fs
                from f in fs.DefaultIfEmpty()
                orderby p.Codigo, i.IdLote descending
                select new InventarioItemDto
                {
                    IdInventarioItem = i.IdInventarioItem,
                    IdLote = i.IdLote,
                    IdProduto = i.IdProduto,
                    CodigoProduto = p.Codigo,
                    DescricaoProduto = p.Descricao,
                    DataEntrada = l.DataEntrada,
                    Fornecedor = f == null ? null : (f.Fantasia ?? f.Razaosocial),
                    SaldoSistema = i.SaldoSistema,
                    SaldoContado = i.SaldoContado,
                    Diferenca = i.Diferenca,
                    SaldoAtual = aberto ? l.Quantidade - (l.QtdUtilizada ?? 0m) : (decimal?)null,
                    AjusteAplicado = i.AjusteAplicado,
                    QuantidadeLoteAnterior = i.QuantidadeLoteAnterior,
                    QuantidadeLoteNova = i.QuantidadeLoteNova
                }).ToListAsync(ct);

            var prat = await PrateleirasPorLoteAsync(itens.Select(i => i.IdLote).Distinct().ToList(), ct);
            foreach (var i in itens) i.Prateleiras = prat.TryGetValue(i.IdLote, out var s) ? s : null;

            dto.Itens = itens;
            return dto;
        }

        private async Task<Dictionary<int, string>> PrateleirasPorLoteAsync(List<int> idsLote, CancellationToken ct)
        {
            if (idsLote.Count == 0) return new();
            var rows = await _db.AlocacaoMaterials.AsNoTracking()
                .Where(a => idsLote.Contains(a.IdLote) && a.Qtd > 0)
                .Select(a => new { a.IdLote, a.IdPrateleira }).Distinct().ToListAsync(ct);
            return rows.GroupBy(r => r.IdLote).ToDictionary(g => g.Key, g => string.Join(", ", g.Select(x => x.IdPrateleira).OrderBy(x => x)));
        }

        public async Task<List<InventarioExcelDto>> GetDivergenciasAsync(int idInventario, CancellationToken ct)
        {
            var d = await GetDetalheAsync(idInventario, ct) ?? throw new KeyNotFoundException("Inventário não encontrado.");
            return d.Itens
                .Where(i => i.SaldoContado != null && i.Diferenca != 0)
                .Select(i => new InventarioExcelDto
                {
                    Inventario = d.IdInventario,
                    Status = d.Status,
                    Lote = i.IdLote,
                    Produto = i.CodigoProduto,
                    Descricao = i.DescricaoProduto,
                    Fornecedor = i.Fornecedor,
                    Prateleiras = i.Prateleiras,
                    SaldoSistema = i.SaldoSistema,
                    SaldoContado = i.SaldoContado,
                    Diferenca = i.Diferenca,
                    AjusteAplicado = i.AjusteAplicado
                }).ToList();
        }

        // ------------------------------------------------------------------ abertura (somente insere; nao altera lotes)

        public async Task<int> AbrirAsync(InventarioCreateDto dto, int? idUsuario, CancellationToken ct)
        {
            var prat = string.IsNullOrWhiteSpace(dto.Prateleira) ? null : dto.Prateleira.Trim();

            var q = _db.Lotes.AsNoTracking().AsQueryable();
            if (dto.IdLote.HasValue)
            {
                var idLote = dto.IdLote.Value;
                q = q.Where(l => l.IdLote == idLote);          // lote explicito: entra mesmo com saldo 0
            }
            else
            {
                q = q.Where(l => l.Quantidade - (l.QtdUtilizada ?? 0m) > 0);  // como no legado: so lotes com saldo
            }
            if (dto.IdProduto.HasValue)
            {
                var idProduto = dto.IdProduto.Value;
                q = q.Where(l => l.IdProduto == idProduto);
            }
            if (prat != null)
                q = q.Where(l => _db.AlocacaoMaterials.Any(a => a.IdLote == l.IdLote && a.Qtd > 0 && a.IdPrateleira == prat));

            var lotes = await q.Select(l => new { l.IdLote, l.IdProduto, Saldo = l.Quantidade - (l.QtdUtilizada ?? 0m) })
                .Take(MaxItens + 1).ToListAsync(ct);

            if (lotes.Count == 0)
                throw new ConflictException("Nenhum lote encontrado para os filtros informados.");
            if (lotes.Count > MaxItens)
                throw new ConflictException($"Filtro muito amplo (mais de {MaxItens} lotes). Refine por produto, lote ou prateleira.");

            // um lote nao pode estar em dois inventarios abertos (evita contagens concorrentes sobre o mesmo saldo)
            var ids = lotes.Select(l => l.IdLote).ToList();
            var emAberto = await _db.InventarioItens.AsNoTracking()
                .Where(i => ids.Contains(i.IdLote) && i.Inventario.Status == "ABERTO")
                .Select(i => new { i.IdLote, i.IdInventario }).Take(5).ToListAsync(ct);
            if (emAberto.Count > 0)
                throw new ConflictException("Lote(s) já em inventário aberto: " +
                    string.Join(", ", emAberto.Select(x => $"lote {x.IdLote} (inventário {x.IdInventario})")) + ".");

            var inv = new Inventario
            {
                DataAbertura = DateTime.Now,
                IdUsuarioAbertura = idUsuario,
                Status = "ABERTO",
                Observacao = string.IsNullOrWhiteSpace(dto.Observacao) ? null : dto.Observacao.Trim(),
                FiltroIdProduto = dto.IdProduto,
                FiltroIdLote = dto.IdLote,
                FiltroPrateleira = prat
            };
            foreach (var l in lotes)
                inv.Itens.Add(new InventarioItem { IdLote = l.IdLote, IdProduto = l.IdProduto, SaldoSistema = l.Saldo });

            _db.Inventarios.Add(inv);
            await _db.SaveChangesAsync(ct);
            return inv.IdInventario;
        }

        // ------------------------------------------------------------------ contagem (nao altera lotes)

        public async Task GravarContagemAsync(int idInventario, InventarioContagemDto dto, int? idUsuario, CancellationToken ct)
        {
            var inv = await _db.Inventarios.FirstOrDefaultAsync(x => x.IdInventario == idInventario, ct)
                ?? throw new KeyNotFoundException("Inventário não encontrado.");
            if (inv.Status != "ABERTO")
                throw new ConflictException($"Inventário {inv.Status}: contagem não pode ser alterada.");

            var ids = dto.Itens.Select(i => i.IdInventarioItem).Distinct().ToList();
            var itens = await _db.InventarioItens.Where(i => i.IdInventario == idInventario && ids.Contains(i.IdInventarioItem)).ToDictionaryAsync(i => i.IdInventarioItem, ct);
            var agora = DateTime.Now;

            foreach (var c in dto.Itens)
            {
                if (!itens.TryGetValue(c.IdInventarioItem, out var item))
                    throw new ConflictException($"Item {c.IdInventarioItem} não pertence ao inventário {idInventario}.");
                if (c.SaldoContado.HasValue)
                {
                    var v = decimal.Round(c.SaldoContado.Value, 3);
                    if (v < 0) throw new ConflictException("Saldo contado não pode ser negativo.");
                    if (v > 9_999_999_999m) throw new ConflictException("Saldo contado inválido.");
                    item.SaldoContado = v;
                    item.Diferenca = v - item.SaldoSistema;
                    item.DataContagem = agora;
                    item.IdUsuarioContagem = idUsuario;
                }
                else
                {
                    item.SaldoContado = null;
                    item.Diferenca = null;
                    item.DataContagem = null;
                    item.IdUsuarioContagem = null;
                }
            }
            await _db.SaveChangesAsync(ct);
        }

        // ------------------------------------------------------------------ CONFIRMAR (unico ponto que escreve em LOTES)

        public async Task<InventarioConfirmarResultDto> ConfirmarAsync(int idInventario, int? idUsuario, CancellationToken ct)
        {
            var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                _db.ChangeTracker.Clear();
                await using var tx = await _db.Database.BeginTransactionAsync(ct);
                var agora = DateTime.Now;

                // 1) transicao atomica ABERTO -> CONFIRMADO (impede confirmacao dupla / concorrente)
                var existe = await _db.Inventarios.AsNoTracking().AnyAsync(x => x.IdInventario == idInventario, ct);
                if (!existe) throw new KeyNotFoundException("Inventário não encontrado.");
                var mudou = await _db.Inventarios
                    .Where(x => x.IdInventario == idInventario && x.Status == "ABERTO")
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(x => x.Status, "CONFIRMADO")
                        .SetProperty(x => x.DataFechamento, agora)
                        .SetProperty(x => x.IdUsuarioFechamento, idUsuario), ct);
                if (mudou == 0) throw new ConflictException("Inventário não está ABERTO (já confirmado ou abandonado).");

                var itens = await _db.InventarioItens.Where(i => i.IdInventario == idInventario).ToListAsync(ct);
                var contados = itens.Where(i => i.SaldoContado.HasValue).ToList();
                if (contados.Count == 0)
                    throw new ConflictException("Nenhum item foi contado. Informe ao menos uma contagem ou abandone o inventário.");

                var res = new InventarioConfirmarResultDto { IdInventario = idInventario, ItensNaoContados = itens.Count - contados.Count };

                foreach (var it in contados)
                {
                    var diff = it.SaldoContado!.Value - it.SaldoSistema;
                    it.Diferenca = diff;
                    if (diff == 0) { res.ItensSemDiferenca++; continue; }

                    // 2) ajuste por DELTA com guarda: so aplica se o saldo do lote continua igual ao da foto da abertura.
                    var idLote = it.IdLote;
                    var saldoFoto = it.SaldoSistema;
                    var afetadas = await _db.Lotes
                        .Where(l => l.IdLote == idLote && l.Quantidade - (l.QtdUtilizada ?? 0m) == saldoFoto)
                        .ExecuteUpdateAsync(s => s.SetProperty(l => l.Quantidade, l => l.Quantidade + diff), ct);
                    if (afetadas == 0)
                        throw new ConflictException(
                            $"O saldo do lote {idLote} mudou desde a abertura do inventário (houve movimentação). " +
                            "Nada foi ajustado; abandone este inventário e abra outro.");

                    var nova = await _db.Lotes.AsNoTracking().Where(l => l.IdLote == idLote).Select(l => l.Quantidade).FirstAsync(ct);
                    it.AjusteAplicado = diff;
                    it.QuantidadeLoteNova = nova;
                    it.QuantidadeLoteAnterior = nova - diff;
                    res.ItensAjustados++;
                }

                await _db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                return res;
            });
        }

        public async Task AbandonarAsync(int idInventario, string? motivo, int? idUsuario, CancellationToken ct)
        {
            var existe = await _db.Inventarios.AsNoTracking().AnyAsync(x => x.IdInventario == idInventario, ct);
            if (!existe) throw new KeyNotFoundException("Inventário não encontrado.");
            var agora = DateTime.Now;
            var obs = string.IsNullOrWhiteSpace(motivo) ? null : "ABANDONADO: " + motivo.Trim();
            var alvo = _db.Inventarios.Where(x => x.IdInventario == idInventario && x.Status == "ABERTO");
            var mudou = obs == null
                ? await alvo.ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Status, "ABANDONADO")
                    .SetProperty(x => x.DataFechamento, agora)
                    .SetProperty(x => x.IdUsuarioFechamento, idUsuario), ct)
                : await alvo.ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Status, "ABANDONADO")
                    .SetProperty(x => x.DataFechamento, agora)
                    .SetProperty(x => x.IdUsuarioFechamento, idUsuario)
                    .SetProperty(x => x.Observacao, x => x.Observacao == null ? obs : x.Observacao + " | " + obs), ct);
            if (mudou == 0) throw new ConflictException("Inventário não está ABERTO.");
        }
    }
}
