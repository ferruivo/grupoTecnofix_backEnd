using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Estoque;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class LiberacaoLoteRepository : ILiberacaoLoteRepository
    {
        private const decimal Tolerancia = 1.1m;
        private static readonly string[] StatusLiberaveis = { "A", "C" };

        private readonly AppDbContext _db;

        public LiberacaoLoteRepository(AppDbContext db) => _db = db;

        // ---------------------------------------------------------------- Liberar

        public async Task<LiberarPendenteResponseDto> LiberarAsync(LiberarPendenteRequestDto dto, string usuario, CancellationToken ct)
        {
            var strategy = _db.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await _db.Database.BeginTransactionAsync(ct);

                var item = await (
                    from i in _db.PedidosVendaItens.AsNoTracking()
                    join p in _db.PedidosVenda.AsNoTracking() on i.IdPedidoVenda equals p.IdPedidoVenda
                    where i.IdPedidoVenda == dto.IdPedidoVenda && i.Item == dto.Item
                    select new { i.IdProduto, i.Quantidade, p.IdCliente }
                ).FirstOrDefaultAsync(ct);

                if (item is null)
                    throw new KeyNotFoundException("Item do pedido não encontrado.");
                if (item.IdProduto != dto.IdProduto)
                    throw new InvalidOperationException("O item do pedido não pertence ao produto informado.");

                var req = dto.Alocacoes;
                if (req is null || req.Count == 0)
                    throw new InvalidOperationException("Informe ao menos um lote.");

                var vistos = new HashSet<int>();
                foreach (var a in req)
                {
                    if (a.IdLote <= 0) throw new InvalidOperationException("Lote inválido.");
                    if (a.Quantidade <= 0) throw new InvalidOperationException("A quantidade deve ser maior que zero.");
                    if (!vistos.Add(a.IdLote)) throw new InvalidOperationException($"O lote {a.IdLote} está repetido.");
                }

                var loteIds = req.Select(a => a.IdLote).ToList();
                var lotes = await (
                    from l in _db.Lotes.AsNoTracking()
                    join pc in _db.PedidosCompras.AsNoTracking() on l.PedidoCompra equals pc.IdPedidoCompra into pcs
                    from pc in pcs.DefaultIfEmpty()
                    where loteIds.Contains(l.IdLote)
                    select new { l.IdLote, l.IdProduto, l.Status, l.Quantidade, QtdUtilizada = l.QtdUtilizada ?? 0, IdFornecedor = pc == null ? (int?)null : pc.IdFornecedor }
                ).ToDictionaryAsync(l => l.IdLote, ct);

                var restricao = await RestricaoFornecedorCliente.CarregarAsync(_db, item.IdCliente, ct);

                foreach (var a in req)
                {
                    if (!lotes.TryGetValue(a.IdLote, out var l) || l.IdProduto != dto.IdProduto)
                        throw new InvalidOperationException($"Lote {a.IdLote} não encontrado para o produto informado.");
                    if (!StatusLiberaveis.Contains(l.Status))
                        throw new InvalidOperationException($"Lote {a.IdLote} não está aprovado.");
                    if (!restricao.Permite(l.IdFornecedor))
                        throw new InvalidOperationException($"Lote {a.IdLote} não permitido: cliente com restrição de fornecedores.");
                    if (a.Quantidade > l.Quantidade - l.QtdUtilizada)
                        throw new InvalidOperationException($"Quantidade ({a.Quantidade:0.####}) maior que o disponível do lote {a.IdLote} ({l.Quantidade - l.QtdUtilizada:0.####}).");
                }

                var total = req.Sum(a => a.Quantidade);
                var jaLiberado = await _db.Consumolotes.AsNoTracking()
                    .Where(c => c.Idpedidovenda == dto.IdPedidoVenda && c.Item == dto.Item)
                    .SumAsync(c => (decimal?)c.Quantidade, ct) ?? 0;
                if (jaLiberado + total > item.Quantidade * Tolerancia)
                    throw new InvalidOperationException("Quantidade consumida no lote ultrapassa o requerido do item");

                // ---- gravação
                var agora = DateTime.Now;
                var consumos = new List<Consumolote>();
                foreach (var a in req)
                {
                    var q = a.Quantidade;
                    var idLote = a.IdLote;
                    var afetadas = await _db.Lotes
                        .Where(l => l.IdLote == idLote && l.Quantidade - (l.QtdUtilizada ?? 0) >= q)
                        .ExecuteUpdateAsync(s => s.SetProperty(l => l.QtdUtilizada, l => (l.QtdUtilizada ?? 0) + q), ct);
                    if (afetadas == 0)
                        throw new InvalidOperationException($"Saldo do lote {idLote} alterado por outra liberação. Atualize e tente novamente.");

                    var consumo = new Consumolote
                    {
                        Idpedidovenda = dto.IdPedidoVenda,
                        Item = dto.Item,
                        Idproduto = dto.IdProduto,
                        Idlote = idLote,
                        Quantidade = q,
                        Data = DateOnly.FromDateTime(agora),
                        Usuario = usuario,
                        Notafiscal = ConsumoLoteStatus.Liberado
                    };
                    _db.Consumolotes.Add(consumo);
                    consumos.Add(consumo);
                }
                await _db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                return new LiberarPendenteResponseDto
                {
                    IdPedidoVenda = dto.IdPedidoVenda,
                    Item = dto.Item,
                    Quantidade = item.Quantidade,
                    Liberado = jaLiberado + total,
                    Status = "L",
                    Alocacoes = consumos.Select(c => new LiberarPendenteAlocacaoResponseDto
                    {
                        IdConsumolote = c.IdConsumolote,
                        IdLote = c.Idlote,
                        NumeroLote = c.Idlote.ToString(),
                        Quantidade = c.Quantidade
                    }).ToList()
                };
            });
        }

        // ---------------------------------------------------------------- Estornar

        public async Task<EstornarLiberacaoResponseDto> EstornarAsync(EstornarLiberacaoRequestDto dto, CancellationToken ct)
        {
            var strategy = _db.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await _db.Database.BeginTransactionAsync(ct);

                var todos = await _db.Consumolotes
                    .Where(c => c.Idpedidovenda == dto.IdPedidoVenda && c.Item == dto.Item && c.Idlote == dto.IdLote)
                    .OrderByDescending(c => c.IdConsumolote)
                    .ToListAsync(ct);

                if (todos.Count == 0)
                    throw new KeyNotFoundException("Liberação do lote não encontrada.");

                var liberados = todos.Where(c => c.Notafiscal == ConsumoLoteStatus.Liberado).ToList();
                if (liberados.Count == 0)
                    throw new InvalidOperationException("Item já separado; estorne a separação antes.");

                var totalLiberado = liberados.Sum(c => c.Quantidade);
                var quantidadeEstornar = dto.Quantidade ?? totalLiberado;
                if (quantidadeEstornar <= 0)
                    throw new InvalidOperationException("A quantidade deve ser maior que zero.");
                if (quantidadeEstornar > totalLiberado)
                    throw new InvalidOperationException("Quantidade de estorno maior que a quantidade liberada para o lote.");

                var restante = quantidadeEstornar;
                foreach (var c in liberados)
                {
                    if (restante <= 0) break;
                    if (c.Quantidade <= restante)
                    {
                        restante -= c.Quantidade;
                        _db.Consumolotes.Remove(c);
                    }
                    else
                    {
                        c.Quantidade -= restante;
                        restante = 0;
                    }
                }

                var q = quantidadeEstornar;
                var idLote = dto.IdLote;
                var afetadas = await _db.Lotes
                    .Where(l => l.IdLote == idLote)
                    .ExecuteUpdateAsync(s => s.SetProperty(l => l.QtdUtilizada,
                        l => (l.QtdUtilizada ?? 0) - q < 0 ? 0 : (l.QtdUtilizada ?? 0) - q), ct);
                if (afetadas == 0)
                    throw new KeyNotFoundException("Lote não encontrado.");

                await _db.SaveChangesAsync(ct);

                var liberadoAtual = await _db.Consumolotes.AsNoTracking()
                    .Where(c => c.Idpedidovenda == dto.IdPedidoVenda && c.Item == dto.Item)
                    .SumAsync(c => (decimal?)c.Quantidade, ct) ?? 0;

                await tx.CommitAsync(ct);

                return new EstornarLiberacaoResponseDto
                {
                    IdPedidoVenda = dto.IdPedidoVenda,
                    Item = dto.Item,
                    Liberado = liberadoAtual,
                    Status = liberadoAtual == 0 ? "P" : "X"
                };
            });
        }

        // ---------------------------------------------------------------- Lotes disponíveis

        public async Task<List<LoteDisponivelDto>> GetLotesDisponiveisAsync(int idProduto, int? idCliente, CancellationToken ct)
        {
            var rows = await (
                from l in _db.Lotes.AsNoTracking()
                join pc in _db.PedidosCompras.AsNoTracking() on l.PedidoCompra equals pc.IdPedidoCompra into pcs
                from pc in pcs.DefaultIfEmpty()
                join f in _db.Fornecedores.AsNoTracking() on pc.IdFornecedor equals f.IdFornecedor into fs
                from f in fs.DefaultIfEmpty()
                where l.IdProduto == idProduto
                      && (l.Status == "A" || l.Status == "C")
                      && l.Quantidade - (l.QtdUtilizada ?? 0) > 0
                orderby l.IdLote
                select new
                {
                    l.IdLote,
                    l.Status,
                    l.DataEntrada,
                    Saldo = l.Quantidade - (l.QtdUtilizada ?? 0),
                    IdFornecedor = f == null ? (int?)null : f.IdFornecedor,
                    FornecedorNome = f == null ? string.Empty : (f.Fantasia ?? f.Razaosocial ?? string.Empty)
                }
            ).ToListAsync(ct);

            if (idCliente is > 0)
            {
                var restricao = await RestricaoFornecedorCliente.CarregarAsync(_db, idCliente.Value, ct);
                if (restricao.TemRestricao)
                    rows = rows.Where(r => restricao.Permite(r.IdFornecedor)).ToList();
            }

            return rows.Select(r => new LoteDisponivelDto
            {
                IdLote = r.IdLote,
                NumeroLote = r.IdLote.ToString(),
                IdFornecedor = r.IdFornecedor ?? 0,
                FornecedorCodigo = r.IdFornecedor?.ToString() ?? string.Empty,
                FornecedorNome = r.FornecedorNome,
                Status = r.Status,
                Saldo = r.Saldo,
                Reservado = 0,
                Disponivel = r.Saldo,
                DataEntrada = r.DataEntrada,
                DataValidade = null
            }).ToList();
        }
    }
}
