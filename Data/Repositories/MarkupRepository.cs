using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class MarkupRepository : IMarkupRepository
    {
        private readonly AppDbContext _db;

        public MarkupRepository(AppDbContext db) => _db = db;

        /// <summary>
        /// NF de venda (NotasVendaQuery) -> itens; custo = PedidosCompraIten.PrecoUnitario via
        /// NotaFiscalItem.IdConsumo -> Consumolote -> Lote(PedidoCompra, ItemPedidoCompra). Vendedor = interno do cliente
        /// (Vendedores.IdUsuario -> Usuarios).
        /// </summary>
        public async Task<List<MarkupItemDto>> GetItensAsync(DateTime inicio, DateTime fim, int? idVendedor, CancellationToken ct)
        {
            var notas = NotasVendaQuery.Notas(_db, true, NotasVendaQuery.Dia(inicio), NotasVendaQuery.Dia(fim));
            var clientes = _db.Clientes.AsNoTracking().AsQueryable();
            if (idVendedor.HasValue) clientes = clientes.Where(c => c.IdVendedorinterno == idVendedor.Value);

            var q = from i in _db.NotaFiscalItems.AsNoTracking()
                    join n in notas on i.IdNotaFiscal equals n.IdNotaFiscal
                    join c in clientes on n.IdDestinatario equals (int?)c.IdCliente
                    join v in _db.Vendedores.AsNoTracking() on c.IdVendedorinterno equals v.IdVendedor into vj
                    from v in vj.DefaultIfEmpty()
                    join u in _db.Usuarios.AsNoTracking() on (v == null ? 0 : v.IdUsuario) equals u.IdUsuario into uj
                    from u in uj.DefaultIfEmpty()
                    select new MarkupItemDto
                    {
                        IdNotaFiscal = n.IdNotaFiscal,
                        NumeroNota = n.NumeroNota,
                        Emissao = n.DataEmissao,
                        Item = i.Item,
                        IdCliente = c.IdCliente,
                        Cliente = c.Nome,
                        Produto = i.CodigoProduto ?? "",
                        Descricao = i.DescricaoProduto ?? "",
                        Quantidade = i.Quantidade,
                        VendaUnitario = i.PrecoUnitario,
                        Ipi = i.PercentualIpi,
                        CustoUnitario = (from cl in _db.Consumolotes
                                         join l in _db.Lotes on cl.Idlote equals l.IdLote
                                         join pci in _db.PedidosCompraItens on new { p = l.PedidoCompra, it = l.ItemPedidoCompra } equals new { p = pci.IdPedidoCompra, it = pci.Item }
                                         where cl.IdConsumolote == i.IdConsumo
                                         select (decimal?)pci.PrecoUnitario).FirstOrDefault(),
                        IdVendedor = c.IdVendedorinterno,
                        Vendedor = u == null ? "" : (u.NomeExibicao ?? u.NomeCompleto)
                    };

            var lista = await q.OrderBy(x => x.Emissao).ThenBy(x => x.NumeroNota).ThenBy(x => x.Item).ToListAsync(ct);
            foreach (var x in lista)
            {
                x.TotalVenda = Math.Round(x.VendaUnitario * x.Quantidade * (1 + x.Ipi / 100m), 2);
                if (x.CustoUnitario.HasValue)
                {
                    x.TotalCusto = Math.Round(x.CustoUnitario.Value * x.Quantidade, 2);
                    x.Indice = x.TotalCusto == 0 ? null : Math.Round(x.TotalVenda / x.TotalCusto.Value, 4);
                }
            }
            return lista;
        }
    }
}
