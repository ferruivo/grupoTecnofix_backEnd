using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class KardexVendaRepository : IKardexVendaRepository
    {
        private readonly AppDbContext _db;

        public KardexVendaRepository(AppDbContext db) => _db = db;

        /// <summary>
        /// Uma linha por item de NF de saida (regra em RelatorioNotaVendaQuery; legado do Kardex nao filtrava status/CFOP,
        /// aqui so AUTORIZADA+SAIDA e CFOP venda opcional). Rastro: item -> consumolote (IdConsumo) -> item do pedido de venda
        /// (pedido+item) -> pedido de venda -> usuario cadastro. Destinatario restrito a cliente (legado: tipodestinatario='C').
        /// </summary>
        public async Task<(List<KardexVendaItemDto>, KardexVendaTotaisDto)> GetAsync(KardexVendaFiltroDto f, int? skip, int? take, CancellationToken ct)
        {
            var notas = RelatorioNotaVendaQuery.NotasSaida(_db, f.DataInicio, f.DataFim, f.SomenteVendas)
                .Where(n => n.TipoDestinatario == null || n.TipoDestinatario == "" || n.TipoDestinatario == "C" || n.TipoDestinatario == "CLIENTE");

            if (f.IdCliente.HasValue)
            {
                var idc = f.IdCliente.Value;
                notas = notas.Where(n => n.IdDestinatario == idc);
            }

            var q = from i in _db.NotaFiscalItems.AsNoTracking()
                    join n in notas on i.IdNotaFiscal equals n.IdNotaFiscal
                    join c in _db.Clientes.AsNoTracking() on n.IdDestinatario equals (int?)c.IdCliente
                    join p in _db.Produtos.AsNoTracking() on i.IdProduto equals p.IdProduto
                    join cl in _db.Consumolotes.AsNoTracking() on i.IdConsumo equals (int?)cl.IdConsumolote into clj
                    from cl in clj.DefaultIfEmpty()
                    join pi in _db.PedidosVendaItens.AsNoTracking()
                        on new { A = (int?)cl.Idpedidovenda, B = (int?)cl.Item } equals new { A = (int?)pi.IdPedidoVenda, B = (int?)pi.Item } into pij
                    from pi in pij.DefaultIfEmpty()
                    join pv in _db.PedidosVenda.AsNoTracking() on (int?)pi.IdPedidoVenda equals (int?)pv.IdPedidoVenda into pvj
                    from pv in pvj.DefaultIfEmpty()
                    join u in _db.Usuarios.AsNoTracking() on (int?)pv.IdUsuarioCadastro equals (int?)u.IdUsuario into uj
                    from u in uj.DefaultIfEmpty()
                    select new { i, n, c, p, cl, pi, pv, u };

            if (f.IdProduto.HasValue)
            {
                var idp = f.IdProduto.Value;
                q = q.Where(x => x.i.IdProduto == idp);
            }
            if (!string.IsNullOrWhiteSpace(f.CodProdutoCliente))
            {
                var cod = f.CodProdutoCliente.Trim();
                q = q.Where(x => x.pi != null && x.pi.ProdutoCliente == cod);
            }

            var totais = new KardexVendaTotaisDto
            {
                QtdLinhas = await q.CountAsync(ct),
                Quantidade = await q.SumAsync(x => (decimal?)x.i.Quantidade, ct) ?? 0m,
                ValorTotal = await q.SumAsync(x => (decimal?)x.i.ValorProduto, ct) ?? 0m
            };

            var ordenado = string.Equals(f.OrdenarPor, "produto", StringComparison.OrdinalIgnoreCase)
                ? q.OrderBy(x => x.p.Codigo).ThenBy(x => x.n.DataEmissao).ThenBy(x => x.n.NumeroNota).ThenBy(x => x.i.Item)
                : q.OrderBy(x => x.n.DataEmissao).ThenBy(x => x.p.Codigo).ThenBy(x => x.n.NumeroNota).ThenBy(x => x.i.Item);

            var paginado = ordenado.AsQueryable();
            if (skip.HasValue) paginado = paginado.Skip(skip.Value);
            if (take.HasValue) paginado = paginado.Take(take.Value);

            var itens = await paginado.Select(x => new KardexVendaItemDto
            {
                IdNotaFiscalItem = x.i.IdNotaFiscalItem,
                NumeroNota = x.n.NumeroNota,
                Serie = x.n.Serie,
                DataEmissao = x.n.DataEmissao,
                IdCliente = x.c.IdCliente,
                Cliente = x.c.Nome != "" ? x.c.Nome : x.c.Fantasia,
                CodigoProduto = x.p.Codigo,
                Produto = x.p.Descricao,
                Quantidade = x.i.Quantidade,
                PrecoUnitario = x.i.PrecoUnitario,
                ValorTotal = x.i.ValorProduto,
                IdLote = x.cl == null ? null : (int?)x.cl.Idlote,
                CodProdutoCliente = x.pi == null ? null : x.pi.ProdutoCliente,
                PedidoCompraCliente = x.pi == null ? null : x.pi.NumeroPedidoCliente,
                ItemPedidoCliente = x.pi == null ? null : x.pi.ItemPedidoCliente,
                IdPedidoVenda = x.pi == null ? null : (int?)x.pi.IdPedidoVenda,
                ItemPedidoVenda = x.pi == null ? null : (int?)x.pi.Item,
                UsuarioPedido = x.u == null ? null : (x.u.NomeExibicao ?? x.u.NomeCompleto),
                DataPedido = x.pv == null ? null : (DateTime?)x.pv.DataPedido
            }).ToListAsync(ct);

            return (itens, totais);
        }
    }
}
