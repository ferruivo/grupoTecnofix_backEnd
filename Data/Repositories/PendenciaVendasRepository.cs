using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class PendenciaVendasRepository : IPendenciaVendasRepository
    {
        private readonly AppDbContext _db;

        public PendenciaVendasRepository(AppDbContext db) => _db = db;

        /// <summary>
        /// Regra de pendencia (mesma do dashboard "vendido sem estoque" e de PedidoVendaRepository.GetDisponiveisAsync):
        /// Entregue = SUM(Consumolote.Quantidade) do item (IdPedidoVenda + Item); Restante = Quantidade - Entregue; pendente quando Restante &gt; 0.
        /// Divergencia do legado: o sintetico antigo usava ipedidovenda.qtd_liberada ("utilizado"); no novo modelo nao existe esse campo
        /// e o analitico legado ja usava consumolote — adotado consumolote nos dois modos.
        /// Prazos (NossoPrazo/PrazoCliente) sao texto livre no novo modelo, por isso o periodo filtra a DataPedido (legado analitico filtrava pelo prazo).
        /// Estoque (somente analitico) = saldo dos lotes com Status A/C (Quantidade - QtdUtilizada), como no dashboard.
        /// </summary>
        public async Task<List<PendenciaVendasItemDto>> GetItensAsync(PendenciaVendasFiltroDto f, CancellationToken ct)
        {
            var q = from i in _db.PedidosVendaItens.AsNoTracking()
                    join pv in _db.PedidosVenda.AsNoTracking() on i.IdPedidoVenda equals pv.IdPedidoVenda
                    join p in _db.Produtos.AsNoTracking() on i.IdProduto equals p.IdProduto
                    join c in _db.Clientes.AsNoTracking() on pv.IdCliente equals c.IdCliente
                    select new { i, pv, p, c };

            if (f.DataInicio.HasValue)
            {
                var ini = f.DataInicio.Value.Date;
                q = q.Where(x => x.pv.DataPedido >= ini);
            }
            if (f.DataFim.HasValue)
            {
                var fim = f.DataFim.Value.Date.AddDays(1);
                q = q.Where(x => x.pv.DataPedido < fim);
            }
            if (f.IdCliente.HasValue) { var v = f.IdCliente.Value; q = q.Where(x => x.pv.IdCliente == v); }
            if (f.IdVendedor.HasValue) { var v = f.IdVendedor.Value; q = q.Where(x => x.pv.IdVendedor == v); }
            if (f.IdProduto.HasValue) { var v = f.IdProduto.Value; q = q.Where(x => x.i.IdProduto == v); }

            var rows = await (from x in q
                              let entregue = _db.Consumolotes
                                  .Where(cl => cl.Idpedidovenda == x.i.IdPedidoVenda && cl.Item == x.i.Item)
                                  .Sum(cl => (decimal?)cl.Quantidade) ?? 0m
                              where x.i.Quantidade > entregue
                              select new
                              {
                                  x.i.IdPedidoVenda,
                                  x.i.Item,
                                  x.pv.DataPedido,
                                  x.c.IdCliente,
                                  ClienteNome = x.c.Nome != "" ? x.c.Nome : x.c.Fantasia,
                                  x.i.IdProduto,
                                  x.p.Codigo,
                                  x.p.Descricao,
                                  x.i.Quantidade,
                                  Entregue = entregue,
                                  x.i.ProdutoCliente,
                                  x.i.NumeroPedidoCliente,
                                  x.i.NossoPrazo,
                                  x.i.PrazoCliente,
                                  x.i.PrecoUnitario
                              }).ToListAsync(ct);

            Dictionary<int, decimal>? estoque = null;
            if (f.Analitico && rows.Count > 0)
            {
                estoque = (await _db.Lotes.AsNoTracking()
                        .Where(l => l.Status == "A" || l.Status == "C")
                        .GroupBy(l => l.IdProduto)
                        .Select(g => new { IdProduto = g.Key, Saldo = g.Sum(l => l.Quantidade - (l.QtdUtilizada ?? 0m)) })
                        .ToListAsync(ct))
                    .ToDictionary(x => x.IdProduto, x => Math.Max(0m, x.Saldo));
            }

            var itens = rows.Select(r =>
            {
                var restante = r.Quantidade - r.Entregue;
                var dto = new PendenciaVendasItemDto
                {
                    IdPedidoVenda = r.IdPedidoVenda,
                    Item = r.Item,
                    DataPedido = DateOnly.FromDateTime(r.DataPedido),
                    IdCliente = r.IdCliente,
                    Cliente = r.ClienteNome,
                    IdProduto = r.IdProduto,
                    CodigoProduto = r.Codigo,
                    Descricao = r.Descricao,
                    Quantidade = r.Quantidade,
                    Entregue = r.Entregue,
                    Restante = restante
                };
                if (f.Analitico)
                {
                    dto.ProdutoCliente = r.ProdutoCliente;
                    dto.NumeroPedidoCliente = r.NumeroPedidoCliente;
                    dto.NossoPrazo = r.NossoPrazo;
                    dto.PrazoCliente = r.PrazoCliente;
                    dto.PrecoUnitario = r.PrecoUnitario;
                    dto.ValorPendente = r.PrecoUnitario * restante;
                    dto.Estoque = estoque!.GetValueOrDefault(r.IdProduto);
                }
                return dto;
            });

            // Ordenacao: sintetico legado = prazo desc (texto livre aqui -> data do pedido desc); analitico = cliente, data, codigo (ou codigo).
            IEnumerable<PendenciaVendasItemDto> ordenado;
            if (string.Equals(f.Ordem, "produto", StringComparison.OrdinalIgnoreCase))
                ordenado = itens.OrderBy(i => i.CodigoProduto, StringComparer.OrdinalIgnoreCase).ThenBy(i => i.Cliente, StringComparer.OrdinalIgnoreCase).ThenBy(i => i.IdPedidoVenda).ThenBy(i => i.Item);
            else if (f.Analitico)
                ordenado = itens.OrderBy(i => i.Cliente, StringComparer.OrdinalIgnoreCase).ThenBy(i => i.DataPedido).ThenBy(i => i.CodigoProduto, StringComparer.OrdinalIgnoreCase).ThenBy(i => i.IdPedidoVenda).ThenBy(i => i.Item);
            else
                ordenado = itens.OrderByDescending(i => i.DataPedido).ThenBy(i => i.IdPedidoVenda).ThenBy(i => i.Item);

            return ordenado.ToList();
        }
    }
}
