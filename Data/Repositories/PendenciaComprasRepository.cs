using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class PendenciaComprasRepository : IPendenciaComprasRepository
    {
        private readonly AppDbContext _db;

        public PendenciaComprasRepository(AppDbContext db) => _db = db;

        /// <summary>
        /// Regra de "recebido" (mesma do dashboard Compras): Recebido = SUM(Lote.Quantidade) dos lotes do item
        /// (Lote.PedidoCompra + Lote.ItemPedidoCompra); AReceber = Quantidade - Recebido; pendente quando AReceber &gt; 0.
        /// Divergencia do legado: o legado listava itens com ipedidocompra.fechado = 'N' e quantidade total; no novo modelo nao ha
        /// flag "fechado" e o saldo e calculado pelos lotes (itens parcialmente recebidos aparecem com o saldo restante).
        /// Responsavel (legado usu_inclusao) = usuario que cadastrou o item (IdUsuarioCadastro). Periodo filtra a emissao do pedido.
        /// </summary>
        public async Task<List<PendenciaComprasItemDto>> GetItensAsync(PendenciaComprasFiltroDto f, CancellationToken ct)
        {
            var q = from i in _db.PedidosCompraItens.AsNoTracking()
                    join pc in _db.PedidosCompras.AsNoTracking() on i.IdPedidoCompra equals pc.IdPedidoCompra
                    join p in _db.Produtos.AsNoTracking() on i.IdProduto equals p.IdProduto
                    join fo in _db.Fornecedores.AsNoTracking() on pc.IdFornecedor equals fo.IdFornecedor
                    select new { i, pc, p, fo };

            if (f.DataInicio.HasValue) { var ini = DateOnly.FromDateTime(f.DataInicio.Value); q = q.Where(x => x.pc.DataEmissao >= ini); }
            if (f.DataFim.HasValue) { var fim = DateOnly.FromDateTime(f.DataFim.Value); q = q.Where(x => x.pc.DataEmissao <= fim); }
            if (f.IdFornecedor.HasValue) { var v = f.IdFornecedor.Value; q = q.Where(x => x.pc.IdFornecedor == v); }
            if (f.IdProduto.HasValue) { var v = f.IdProduto.Value; q = q.Where(x => x.i.IdProduto == v); }

            var rows = await (from x in q
                              let recebido = _db.Lotes
                                  .Where(l => l.PedidoCompra == x.i.IdPedidoCompra && l.ItemPedidoCompra == x.i.Item)
                                  .Sum(l => (decimal?)l.Quantidade) ?? 0m
                              where x.i.Quantidade > recebido
                              join u in _db.Usuarios.AsNoTracking() on x.i.IdUsuarioCadastro equals u.IdUsuario into uj
                              from u in uj.DefaultIfEmpty()
                              orderby x.pc.DataEmissao, x.i.IdPedidoCompra, x.i.Item
                              select new PendenciaComprasItemDto
                              {
                                  IdPedidoCompra = x.i.IdPedidoCompra,
                                  Item = x.i.Item,
                                  DataEmissao = x.pc.DataEmissao,
                                  IdFornecedor = x.fo.IdFornecedor,
                                  Fornecedor = x.fo.Fantasia ?? x.fo.Razaosocial ?? "",
                                  IdProduto = x.i.IdProduto,
                                  CodigoProduto = x.p.Codigo,
                                  Descricao = x.p.Descricao,
                                  Quantidade = x.i.Quantidade,
                                  Recebido = recebido,
                                  AReceber = x.i.Quantidade - recebido,
                                  PrecoUnitario = x.i.PrecoUnitario,
                                  ValorPendente = (x.i.Quantidade - recebido) * x.i.PrecoUnitario,
                                  DataEntrega = x.i.DataEntrega == null ? null : DateOnly.FromDateTime(x.i.DataEntrega.Value),
                                  Responsavel = u == null ? "" : (u.NomeExibicao ?? u.NomeCompleto)
                              }).ToListAsync(ct);
            return rows;
        }
    }
}
