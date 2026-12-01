using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Estoque;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    /// <summary>
    /// Separação por etiqueta (expedição). Baixa o saldo das etiquetas (ALOCACAO_MATERIAL.QTD) ao confirmar
    /// e devolve ao estornar. Consumolote: Liberado (1234567890) -> Separado (0) -> NF.
    /// </summary>
    public class SeparacaoRepository : ISeparacaoRepository
    {
        private readonly AppDbContext _db;

        public SeparacaoRepository(AppDbContext db) => _db = db;

        private static int? ParseInt(string? s) => int.TryParse(s, out var v) ? v : null;

        // ---------------------------------------------------------------- Listagens

        private IQueryable<SeparacaoItemDto> QueryItens(int idCliente, long status) =>
            from c in _db.Consumolotes.AsNoTracking()
            join pv in _db.PedidosVenda.AsNoTracking() on c.Idpedidovenda equals pv.IdPedidoVenda
            join pvi in _db.PedidosVendaItens.AsNoTracking()
                on new { IdPedidoVenda = c.Idpedidovenda, c.Item } equals new { pvi.IdPedidoVenda, pvi.Item }
            join p in _db.Produtos.AsNoTracking() on pvi.IdProduto equals p.IdProduto
            join l in _db.Lotes.AsNoTracking() on c.Idlote equals l.IdLote
            join pc in _db.PedidosCompras.AsNoTracking() on l.PedidoCompra equals pc.IdPedidoCompra into pcs
            from pc in pcs.DefaultIfEmpty()
            join f in _db.Fornecedores.AsNoTracking() on pc.IdFornecedor equals f.IdFornecedor into fs
            from f in fs.DefaultIfEmpty()
            where pv.IdCliente == idCliente && c.Notafiscal == status
            orderby p.Codigo, c.Idlote, c.IdConsumolote
            select new SeparacaoItemDto
            {
                IdConsumolote = c.IdConsumolote,
                IdPedidoVenda = c.Idpedidovenda,
                Item = c.Item,
                IdLote = c.Idlote,
                IdProduto = pvi.IdProduto,
                ProdutoCodigo = p.Codigo,
                ProdutoDescricao = p.Descricao,
                Quantidade = c.Quantidade,
                FornecedorNome = f == null ? string.Empty : (f.Fantasia ?? f.Razaosocial ?? string.Empty)
            };

        public async Task<List<SeparacaoItemDto>> GetItensAsync(int idCliente, CancellationToken ct)
        {
            var itens = await QueryItens(idCliente, ConsumoLoteStatus.Liberado).ToListAsync(ct);
            var loc = await LoteLocalizacao.GetAsync(_db, itens.Select(i => i.IdLote).ToList(), ct);
            foreach (var i in itens) i.Localizacao = loc.GetValueOrDefault(i.IdLote, string.Empty);
            return itens;
        }

        public async Task<List<SeparacaoItemDto>> GetRealizadasAsync(int idCliente, CancellationToken ct)
        {
            var itens = await QueryItens(idCliente, ConsumoLoteStatus.Separado).ToListAsync(ct);
            if (itens.Count == 0) return itens;

            var ids = itens.Select(i => i.IdConsumolote).ToList();
            var etqs = (await _db.ConsumoloteEtiquetas.AsNoTracking()
                    .Where(e => ids.Contains(e.IdConsumolote))
                    .OrderBy(e => e.IdConsumoloteEtiqueta)
                    .Select(e => new { e.IdConsumolote, e.Etq, e.Quantidade })
                    .ToListAsync(ct))
                .GroupBy(e => e.IdConsumolote)
                .ToDictionary(g => g.Key, g => g.Select(e => new SeparacaoEtiquetaQtdDto { Etq = e.Etq, Quantidade = e.Quantidade }).ToList());

            var loc = await LoteLocalizacao.GetAsync(_db, itens.Select(i => i.IdLote).ToList(), ct);
            foreach (var i in itens)
            {
                i.Etiquetas = etqs.GetValueOrDefault(i.IdConsumolote) ?? new();
                i.Localizacao = loc.GetValueOrDefault(i.IdLote, string.Empty);
            }
            return itens;
        }

        // ---------------------------------------------------------------- Confirmar

        public async Task<SeparacaoConfirmarResponseDto> ConfirmarAsync(SeparacaoConfirmarRequestDto dto, string usuario, CancellationToken ct)
        {
            var strategy = _db.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await _db.Database.BeginTransactionAsync(ct);

                var linhas = dto.Linhas;
                var consumoIds = linhas.Select(l => l.IdConsumolote).ToList();
                var consumos = await _db.Consumolotes.AsNoTracking()
                    .Where(c => consumoIds.Contains(c.IdConsumolote))
                    .ToDictionaryAsync(c => c.IdConsumolote, ct);

                var loteIds = consumos.Values.Select(c => c.Idlote).Distinct().ToList();
                var aloc = (await _db.AlocacaoMaterials.AsNoTracking()
                        .Where(a => loteIds.Contains(a.IdLote))
                        .Select(a => new { a.IdLote, a.Etq, a.Qtd })
                        .ToListAsync(ct))
                    .ToDictionary(a => (a.IdLote, a.Etq), a => a.Qtd);

                // ---- validação completa antes de gravar
                var usoPorEtiqueta = new Dictionary<(int, int), int>();
                foreach (var linha in linhas)
                {
                    if (!consumos.TryGetValue(linha.IdConsumolote, out var c))
                        throw new InvalidOperationException($"Linha {linha.IdConsumolote}: liberação não encontrada.");
                    if (c.Notafiscal != ConsumoLoteStatus.Liberado)
                        throw new InvalidOperationException($"Linha {linha.IdConsumolote}: o item não está liberado para separação.");
                    if (linha.Etiquetas is null || linha.Etiquetas.Count == 0)
                        throw new InvalidOperationException($"Linha {linha.IdConsumolote}: informe ao menos uma etiqueta.");

                    var vistas = new HashSet<int>();
                    decimal soma = 0;
                    foreach (var e in linha.Etiquetas)
                    {
                        if (e.Etq <= 0)
                            throw new InvalidOperationException($"Linha {linha.IdConsumolote}: etiqueta inválida.");
                        if (e.Quantidade <= 0 || e.Quantidade != Math.Truncate(e.Quantidade))
                            throw new InvalidOperationException($"Linha {linha.IdConsumolote}: a quantidade deve ser um número inteiro maior que zero.");
                        if (!vistas.Add(e.Etq))
                            throw new InvalidOperationException($"Linha {linha.IdConsumolote}: a etiqueta {e.Etq} está repetida.");
                        if (!aloc.ContainsKey((c.Idlote, e.Etq)))
                            throw new InvalidOperationException($"Linha {linha.IdConsumolote}: Etiqueta/lote inválida para a liberação deste pedido (etiqueta {e.Etq}, lote {c.Idlote}).");

                        var q = (int)e.Quantidade;
                        soma += q;
                        var key = (c.Idlote, e.Etq);
                        usoPorEtiqueta[key] = usoPorEtiqueta.GetValueOrDefault(key) + q;
                    }

                    if (soma != c.Quantidade)
                        throw new InvalidOperationException(
                            $"Linha {linha.IdConsumolote} (pedido {c.Idpedidovenda}, item {c.Item}, lote {c.Idlote}): separado {soma:0.####} de {c.Quantidade:0.####}; a linha deve estar completa.");
                }

                foreach (var (key, uso) in usoPorEtiqueta)
                {
                    if (uso > aloc[key])
                        throw new InvalidOperationException($"Quantidade ({uso}) maior que o saldo da etiqueta {key.Item2} do lote {key.Item1} ({aloc[key]}).");
                }

                // ---- gravação
                var agora = DateTime.Now;
                var usuarioEtq = usuario.Length > 50 ? usuario[..50] : usuario;

                foreach (var linha in linhas)
                {
                    var c = consumos[linha.IdConsumolote];

                    // guarda de concorrência: só passa de Liberado para Separado uma vez
                    var idConsumo = c.IdConsumolote;
                    var marcado = await _db.Consumolotes
                        .Where(x => x.IdConsumolote == idConsumo && x.Notafiscal == ConsumoLoteStatus.Liberado)
                        .ExecuteUpdateAsync(s => s.SetProperty(x => x.Notafiscal, ConsumoLoteStatus.Separado), ct);
                    if (marcado == 0)
                        throw new InvalidOperationException($"Linha {idConsumo}: o item não está mais liberado para separação.");

                    foreach (var e in linha.Etiquetas)
                    {
                        var q = (int)e.Quantidade;
                        var idLote = c.Idlote;
                        var etq = e.Etq;
                        var afetadas = await _db.AlocacaoMaterials
                            .Where(a => a.IdLote == idLote && a.Etq == etq && a.Qtd >= q)
                            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Qtd, a => a.Qtd - q), ct);
                        if (afetadas == 0)
                            throw new InvalidOperationException("Saldo da etiqueta alterado por outra operação. Releia a etiqueta.");

                        _db.ConsumoloteEtiquetas.Add(new ConsumoloteEtiqueta
                        {
                            IdConsumolote = idConsumo,
                            IdPedidoVenda = c.Idpedidovenda,
                            Item = c.Item,
                            IdLote = idLote,
                            Etq = etq,
                            Quantidade = q,
                            Data = agora,
                            Usuario = usuarioEtq
                        });
                    }
                }
                await _db.SaveChangesAsync(ct);

                var estado = await GetEstadoEtiquetasAsync(usoPorEtiqueta.Keys.Select(k => (k.Item1, k.Item2)).ToList(), ct);

                await tx.CommitAsync(ct);

                return new SeparacaoConfirmarResponseDto
                {
                    Separadas = linhas.Select(l => l.IdConsumolote).ToList(),
                    EtiquetasParaReimprimir = ParaReimprimir(estado.Values)
                };
            });
        }

        // ---------------------------------------------------------------- Estornar

        public async Task<SeparacaoEstornarResponseDto> EstornarAsync(int idConsumolote, CancellationToken ct)
        {
            var strategy = _db.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await _db.Database.BeginTransactionAsync(ct);

                var c = await _db.Consumolotes.AsNoTracking().FirstOrDefaultAsync(x => x.IdConsumolote == idConsumolote, ct)
                    ?? throw new KeyNotFoundException("Liberação não encontrada.");

                if (ConsumoLoteStatus.IsFaturado(c.Notafiscal))
                    throw new InvalidOperationException("Item já faturado; não é possível estornar a separação.");
                if (c.Notafiscal != ConsumoLoteStatus.Separado)
                    throw new InvalidOperationException("O item não está separado.");

                var linhas = await _db.ConsumoloteEtiquetas
                    .Where(x => x.IdConsumolote == idConsumolote)
                    .ToListAsync(ct);

                var devolvido = linhas.GroupBy(x => (x.IdLote, x.Etq)).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantidade));
                foreach (var (key, q) in devolvido)
                {
                    var (idLote, etq) = key;
                    var afetadas = await _db.AlocacaoMaterials
                        .Where(a => a.IdLote == idLote && a.Etq == etq)
                        .ExecuteUpdateAsync(s => s.SetProperty(a => a.Qtd, a => a.Qtd + q), ct);
                    if (afetadas == 0)
                        throw new InvalidOperationException($"Etiqueta {etq} do lote {idLote} não está mais alocada; realoque antes de estornar.");
                }

                _db.ConsumoloteEtiquetas.RemoveRange(linhas);

                var voltou = await _db.Consumolotes
                    .Where(x => x.IdConsumolote == idConsumolote && x.Notafiscal == ConsumoLoteStatus.Separado)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.Notafiscal, ConsumoLoteStatus.Liberado), ct);
                if (voltou == 0)
                    throw new InvalidOperationException("O item não está mais separado. Atualize a lista.");

                await _db.SaveChangesAsync(ct);

                var estado = await GetEstadoEtiquetasAsync(devolvido.Keys.Select(k => (k.IdLote, k.Etq)).ToList(), ct);

                await tx.CommitAsync(ct);

                return new SeparacaoEstornarResponseDto
                {
                    IdConsumolote = idConsumolote,
                    Status = "L",
                    EtiquetasParaReimprimir = ParaReimprimir(estado.Values)
                };
            });
        }

        // ---------------------------------------------------------------- Leitura

        public async Task<EtiquetaLiberacaoInfoDto> GetEtiquetaAsync(int idLote, int etq, int? idProduto, CancellationToken ct)
        {
            var row = await (
                from a in _db.AlocacaoMaterials.AsNoTracking()
                join l in _db.Lotes.AsNoTracking() on a.IdLote equals l.IdLote
                join p in _db.Produtos.AsNoTracking() on l.IdProduto equals p.IdProduto
                join pc in _db.PedidosCompras.AsNoTracking() on l.PedidoCompra equals pc.IdPedidoCompra into pcs
                from pc in pcs.DefaultIfEmpty()
                join f in _db.Fornecedores.AsNoTracking() on pc.IdFornecedor equals f.IdFornecedor into fs
                from f in fs.DefaultIfEmpty()
                where a.IdLote == idLote && a.Etq == etq
                select new { a.Qtd, a.IdPrateleira, l.IdProduto, l.Status, p.Codigo, p.Descricao,
                             FornecedorNome = f == null ? string.Empty : (f.Fantasia ?? f.Razaosocial ?? string.Empty) }
            ).FirstOrDefaultAsync(ct);

            if (row is null)
                throw new KeyNotFoundException("Etiqueta não encontrada ou não alocada para este lote.");

            if (idProduto.HasValue && idProduto.Value > 0 && idProduto.Value != row.IdProduto)
                throw new InvalidOperationException("A etiqueta pertence a outro produto.");

            var saldo = row.Qtd;
            if (saldo <= 0)
                throw new InvalidOperationException("Etiqueta sem saldo disponível.");

            var idPrat = ParseInt(row.IdPrateleira);
            var prat = idPrat.HasValue
                ? await _db.Prateleiras.AsNoTracking().Where(p => p.IdPrateleira == idPrat).Select(p => p.Descricao).FirstOrDefaultAsync(ct)
                : null;

            return new EtiquetaLiberacaoInfoDto
            {
                IdLote = idLote,
                Etq = etq,
                IdProduto = row.IdProduto,
                ProdutoCodigo = row.Codigo,
                ProdutoDescricao = row.Descricao,
                IdPrateleira = idPrat ?? 0,
                Prateleira = prat ?? "",
                QuantidadeAlocada = row.Qtd,
                Reservado = 0,
                Saldo = saldo,
                StatusLote = row.Status,
                FornecedorNome = row.FornecedorNome
            };
        }

        public async Task<List<EtiquetaSaldoInfo>> GetSaldosAsync(IReadOnlyCollection<(int IdLote, int Etq)> refs, CancellationToken ct)
        {
            var estado = await GetEstadoEtiquetasAsync(refs.ToList(), ct, exigirTodas: true);
            return estado.Values
                .Select(e => new EtiquetaSaldoInfo
                {
                    IdLote = e.IdLote,
                    Etq = e.Etq,
                    ProdutoCodigo = e.ProdutoCodigo,
                    ProdutoDescricao = e.ProdutoDescricao,
                    Saldo = e.Saldo
                })
                .OrderBy(e => e.IdLote).ThenBy(e => e.Etq)
                .ToList();
        }

        // ---------------------------------------------------------------- helpers

        private sealed record EstadoEtiqueta(int IdLote, int Etq, int Saldo, string ProdutoCodigo, string ProdutoDescricao, string Prateleira);

        private async Task<Dictionary<(int, int), EstadoEtiqueta>> GetEstadoEtiquetasAsync(
            List<(int IdLote, int Etq)> refs, CancellationToken ct, bool exigirTodas = false)
        {
            var loteIds = refs.Select(r => r.IdLote).Distinct().ToList();

            var rows = await (
                from a in _db.AlocacaoMaterials.AsNoTracking()
                join l in _db.Lotes.AsNoTracking() on a.IdLote equals l.IdLote
                join p in _db.Produtos.AsNoTracking() on l.IdProduto equals p.IdProduto
                where loteIds.Contains(a.IdLote)
                select new { a.IdLote, a.Etq, a.Qtd, a.IdPrateleira, p.Codigo, p.Descricao }
            ).ToListAsync(ct);

            var map = rows.ToDictionary(r => (r.IdLote, r.Etq));

            var pratIds = rows.Select(r => ParseInt(r.IdPrateleira)).Where(x => x.HasValue).Select(x => x!.Value).Distinct().ToList();
            var prats = pratIds.Count == 0
                ? new Dictionary<int, string>()
                : await _db.Prateleiras.AsNoTracking()
                    .Where(p => p.IdPrateleira != null && pratIds.Contains(p.IdPrateleira.Value))
                    .ToDictionaryAsync(p => p.IdPrateleira!.Value, p => p.Descricao, ct);

            var result = new Dictionary<(int, int), EstadoEtiqueta>();
            foreach (var (idLote, etq) in refs.Distinct())
            {
                if (!map.TryGetValue((idLote, etq), out var r))
                {
                    if (exigirTodas)
                        throw new KeyNotFoundException($"Etiqueta {etq} do lote {idLote} não está alocada.");
                    continue;
                }
                var idPrat = ParseInt(r.IdPrateleira);
                result[(idLote, etq)] = new EstadoEtiqueta(
                    idLote, etq, r.Qtd, r.Codigo, r.Descricao,
                    idPrat.HasValue && prats.TryGetValue(idPrat.Value, out var d) ? d : "");
            }
            return result;
        }

        private static List<EtiquetaReimpressaoDto> ParaReimprimir(IEnumerable<EstadoEtiqueta> estado) =>
            estado.Where(e => e.Saldo > 0)
                .OrderBy(e => e.IdLote).ThenBy(e => e.Etq)
                .Select(e => new EtiquetaReimpressaoDto
                {
                    IdLote = e.IdLote,
                    Etq = e.Etq,
                    QuantidadeAtual = e.Saldo,
                    ProdutoCodigo = e.ProdutoCodigo,
                    ProdutoDescricao = e.ProdutoDescricao,
                    Prateleira = e.Prateleira,
                    CodigoBarras = EtiquetasLote.CodigoBarras(e.IdLote.ToString(), e.Etq, e.Saldo)
                })
                .ToList();

    }
}
