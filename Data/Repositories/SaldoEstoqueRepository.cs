using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class SaldoEstoqueRepository : ISaldoEstoqueRepository
    {
        private readonly AppDbContext _db;

        public SaldoEstoqueRepository(AppDbContext db) => _db = db;

        public static string DescricaoStatus(string? s) => (s ?? "").Trim().ToUpperInvariant() switch
        {
            "I" => "Em inspeção",
            "A" => "Aprovado",
            "C" => "Condicional",
            "R" => "Reprovado",
            var x => x
        };

        /// <summary>
        /// Saldo por produto. Regras (as mesmas do Dashboard "vendido sem estoque" e do PedidoVenda/Liberacao):
        /// Disponivel = SUM(Quantidade - QtdUtilizada) dos lotes A/C; EmInspecao = idem para status I (lotes R/outros sao ignorados);
        /// Reservado = SUM(item PV - consumolote) dos itens de pedido de venda nao totalmente liberados (nao considera NF emitida/cancelamento);
        /// AReceber = SUM(item PC - lotes recebidos) dos itens de pedido de compra com saldo. SaldoLivre = Disponivel - Reservado.
        /// Grupo = SUBSTRING(Codigo,4,3). Divergencia do legado (UEstoque: tabela estoque com 1 quantidade por produto): o novo modelo nao tem tabela de estoque, o saldo deriva dos lotes.
        /// </summary>
        public async Task<List<SaldoEstoqueItemDto>> GetSaldoAsync(SaldoEstoqueFiltroDto f, CancellationToken ct)
        {
            var pq = _db.Produtos.AsNoTracking().AsQueryable();
            if (f.IdProduto.HasValue) { var v = f.IdProduto.Value; pq = pq.Where(p => p.IdProduto == v); }
            var grupo = f.Grupo?.Trim();
            if (!string.IsNullOrEmpty(grupo)) pq = pq.Where(p => p.Codigo.Length >= 6 && p.Codigo.Substring(3, 3) == grupo);
            var busca = f.Busca?.Trim();
            if (!string.IsNullOrEmpty(busca)) pq = pq.Where(p => p.Codigo.Contains(busca) || p.Descricao.Contains(busca));

            var produtos = await pq.Select(p => new { p.IdProduto, p.Codigo, p.Descricao, p.Unidade, p.Minimo }).ToListAsync(ct);
            if (produtos.Count == 0) return new();
            var filtrado = f.IdProduto.HasValue || !string.IsNullOrEmpty(grupo) || !string.IsNullOrEmpty(busca);
            var ids = filtrado ? produtos.Select(p => p.IdProduto).ToList() : null;

            var lotes = _db.Lotes.AsNoTracking().AsQueryable();
            if (ids != null) lotes = lotes.Where(l => ids.Contains(l.IdProduto));
            var saldoLotes = await lotes
                .Where(l => l.Status == "A" || l.Status == "C" || l.Status == "I")
                .GroupBy(l => new { l.IdProduto, Insp = l.Status == "I" })
                .Select(g => new { g.Key.IdProduto, g.Key.Insp, Saldo = g.Sum(l => l.Quantidade - (l.QtdUtilizada ?? 0m)) })
                .ToListAsync(ct);

            var pv = _db.PedidosVendaItens.AsNoTracking().AsQueryable();
            if (ids != null) pv = pv.Where(i => ids.Contains(i.IdProduto));
            var reservado = await (from i in pv
                                   let consumido = _db.Consumolotes.Where(c => c.Idpedidovenda == i.IdPedidoVenda && c.Item == i.Item).Sum(c => (decimal?)c.Quantidade) ?? 0m
                                   where i.Quantidade > consumido
                                   select new { i.IdProduto, Pend = i.Quantidade - consumido }).ToListAsync(ct);

            var pc = _db.PedidosCompraItens.AsNoTracking().AsQueryable();
            if (ids != null) pc = pc.Where(i => ids.Contains(i.IdProduto));
            var aReceber = await (from i in pc
                                  let recebido = _db.Lotes.Where(l => l.PedidoCompra == i.IdPedidoCompra && l.ItemPedidoCompra == i.Item).Sum(l => (decimal?)l.Quantidade) ?? 0m
                                  where i.Quantidade > recebido
                                  select new { i.IdProduto, Pend = i.Quantidade - recebido }).ToListAsync(ct);

            var disp = saldoLotes.Where(x => !x.Insp).ToDictionary(x => x.IdProduto, x => x.Saldo);
            var insp = saldoLotes.Where(x => x.Insp).ToDictionary(x => x.IdProduto, x => x.Saldo);
            var res = reservado.GroupBy(x => x.IdProduto).ToDictionary(g => g.Key, g => g.Sum(x => x.Pend));
            var rec = aReceber.GroupBy(x => x.IdProduto).ToDictionary(g => g.Key, g => g.Sum(x => x.Pend));

            var itens = produtos.Select(p =>
            {
                var d = disp.GetValueOrDefault(p.IdProduto);
                var r = res.GetValueOrDefault(p.IdProduto);
                return new SaldoEstoqueItemDto
                {
                    IdProduto = p.IdProduto,
                    Codigo = p.Codigo,
                    Descricao = p.Descricao,
                    Unidade = p.Unidade,
                    Grupo = p.Codigo.Length >= 6 ? p.Codigo.Substring(3, 3) : "",
                    Minimo = p.Minimo,
                    Disponivel = d,
                    EmInspecao = insp.GetValueOrDefault(p.IdProduto),
                    Reservado = r,
                    AReceber = rec.GetValueOrDefault(p.IdProduto),
                    SaldoLivre = d - r
                };
            });
            if (f.SomenteComMovimento)
                itens = itens.Where(i => i.Disponivel != 0 || i.EmInspecao != 0 || i.Reservado != 0 || i.AReceber != 0);
            return itens.OrderBy(i => i.Codigo).ToList();
        }

        /// <summary>
        /// Consulta de lotes (legado UConsultaLote: lotes do produto com data, saldo, fornecedor e NF). Saldo = Quantidade - QtdUtilizada.
        /// Fornecedor vem do pedido de compra do lote. Prateleiras = alocacoes com Qtd &gt; 0. Periodo filtra a data de entrada.
        /// </summary>
        public async Task<List<ConsultaLoteItemDto>> GetLotesAsync(ConsultaLoteFiltroDto f, CancellationToken ct)
        {
            var q = from l in _db.Lotes.AsNoTracking()
                    join p in _db.Produtos.AsNoTracking() on l.IdProduto equals p.IdProduto
                    join pc in _db.PedidosCompras.AsNoTracking() on l.PedidoCompra equals pc.IdPedidoCompra into pcs
                    from pc in pcs.DefaultIfEmpty()
                    join fo in _db.Fornecedores.AsNoTracking() on pc.IdFornecedor equals fo.IdFornecedor into fos
                    from fo in fos.DefaultIfEmpty()
                    select new { l, p, IdFornecedor = fo == null ? (int?)null : fo.IdFornecedor, Fornecedor = fo == null ? "" : (fo.Fantasia ?? fo.Razaosocial ?? "") };

            if (f.IdLote.HasValue) { var v = f.IdLote.Value; q = q.Where(x => x.l.IdLote == v); }
            if (f.IdProduto.HasValue) { var v = f.IdProduto.Value; q = q.Where(x => x.l.IdProduto == v); }
            if (f.IdFornecedor.HasValue) { var v = f.IdFornecedor.Value; q = q.Where(x => x.IdFornecedor == v); }
            var grupo = f.Grupo?.Trim();
            if (!string.IsNullOrEmpty(grupo)) q = q.Where(x => x.p.Codigo.Length >= 6 && x.p.Codigo.Substring(3, 3) == grupo);
            var st = f.Status?.Trim().ToUpperInvariant();
            if (!string.IsNullOrEmpty(st)) q = q.Where(x => x.l.Status == st);
            if (f.DataInicio.HasValue) { var ini = DateOnly.FromDateTime(f.DataInicio.Value); q = q.Where(x => x.l.DataEntrada >= ini); }
            if (f.DataFim.HasValue) { var fim = DateOnly.FromDateTime(f.DataFim.Value); q = q.Where(x => x.l.DataEntrada <= fim); }
            if (f.SomenteComSaldo) q = q.Where(x => x.l.Quantidade - (x.l.QtdUtilizada ?? 0m) > 0);

            var rows = await q.OrderByDescending(x => x.l.DataEntrada).ThenByDescending(x => x.l.IdLote)
                .Select(x => new
                {
                    x.l.IdLote, x.l.DataEntrada, x.l.IdProduto, x.p.Codigo, x.p.Descricao, x.IdFornecedor, x.Fornecedor,
                    x.l.PedidoCompra, x.l.NfCompra, x.l.Certificado, x.l.Status, x.l.Quantidade, Util = x.l.QtdUtilizada ?? 0m,
                    QtdInsp = _db.Set<LoteInspecao>().Count(i => i.IdLote == x.l.IdLote)
                }).ToListAsync(ct);
            if (rows.Count == 0) return new();

            var loteIds = rows.Select(r => r.IdLote).ToList();
            var aloc = await _db.AlocacaoMaterials.AsNoTracking()
                .Where(a => a.Qtd > 0 && loteIds.Contains(a.IdLote))
                .Select(a => new { a.IdLote, a.IdPrateleira, a.Qtd }).ToListAsync(ct);
            var prat = (await _db.Prateleiras.AsNoTracking().Select(p => new { p.IdPrateleira, p.Descricao }).ToListAsync(ct))
                .Where(p => p.IdPrateleira.HasValue).GroupBy(p => p.IdPrateleira!.Value).ToDictionary(g => g.Key, g => g.First().Descricao);
            var porLote = aloc.GroupBy(a => a.IdLote).ToDictionary(g => g.Key, g => string.Join("; ",
                g.GroupBy(a => a.IdPrateleira?.Trim() ?? "")
                 .Select(pg => new { Nome = int.TryParse(pg.Key, out var pid) && prat.TryGetValue(pid, out var d) ? d : pg.Key, Qtd = pg.Sum(a => a.Qtd) })
                 .OrderBy(a => a.Nome).Select(a => $"{a.Nome} ({a.Qtd})")));

            return rows.Select(r => new ConsultaLoteItemDto
            {
                IdLote = r.IdLote,
                DataEntrada = r.DataEntrada,
                IdProduto = r.IdProduto,
                Codigo = r.Codigo,
                Descricao = r.Descricao,
                IdFornecedor = r.IdFornecedor,
                Fornecedor = r.Fornecedor,
                PedidoCompra = r.PedidoCompra,
                NfCompra = r.NfCompra,
                Certificado = r.Certificado,
                Status = r.Status?.Trim() ?? "",
                StatusDescricao = DescricaoStatus(r.Status),
                Quantidade = r.Quantidade,
                Utilizada = r.Util,
                Saldo = r.Quantidade - r.Util,
                Prateleiras = porLote.GetValueOrDefault(r.IdLote, ""),
                QtdInspecoes = r.QtdInsp
            }).ToList();
        }
    }
}
