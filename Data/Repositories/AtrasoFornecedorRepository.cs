using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    /// <summary>
    /// Entregas = itens de pedido de compra com lote recebido no periodo (Lote.DataEntrada). Igual ao legado
    /// (group by pedido+item), cada item aparece uma vez, com a PRIMEIRA data de entrada no periodo.
    /// Previsao = PedidosCompraIten.DataEntrega (nullable).
    /// </summary>
    public class AtrasoFornecedorRepository : IAtrasoFornecedorRepository
    {
        private readonly AppDbContext _db;

        public AtrasoFornecedorRepository(AppDbContext db) => _db = db;

        public async Task<List<AtrasoFornecedorEntregaBrutaDto>> GetEntregasAsync(DateOnly ini, DateOnly fim, int? idFornecedor, CancellationToken ct)
        {
            var entradas = _db.Lotes.AsNoTracking()
                .Where(l => l.DataEntrada >= ini && l.DataEntrada <= fim)
                .GroupBy(l => new { l.PedidoCompra, l.ItemPedidoCompra })
                .Select(g => new { g.Key.PedidoCompra, g.Key.ItemPedidoCompra, Entregue = g.Min(x => x.DataEntrada) });

            var q = from e in entradas
                    join pi in _db.PedidosCompraItens.AsNoTracking()
                        on new { A = e.PedidoCompra, B = e.ItemPedidoCompra } equals new { A = pi.IdPedidoCompra, B = pi.Item }
                    join pc in _db.PedidosCompras.AsNoTracking() on pi.IdPedidoCompra equals pc.IdPedidoCompra
                    join f in _db.Fornecedores.AsNoTracking() on pc.IdFornecedor equals f.IdFornecedor
                    select new { e.Entregue, pi.IdPedidoCompra, pi.Item, pi.DataEntrega, f.IdFornecedor, f.Razaosocial, f.Fantasia };

            if (idFornecedor.HasValue)
            {
                var idf = idFornecedor.Value;
                q = q.Where(x => x.IdFornecedor == idf);
            }

            var rows = await q.OrderBy(x => x.Razaosocial).ThenBy(x => x.IdPedidoCompra).ThenBy(x => x.Item).ToListAsync(ct);
            return rows.Select(x => new AtrasoFornecedorEntregaBrutaDto
            {
                IdFornecedor = x.IdFornecedor,
                Fornecedor = string.IsNullOrWhiteSpace(x.Razaosocial) ? x.Fantasia : x.Razaosocial,
                IdPedidoCompra = x.IdPedidoCompra,
                Item = x.Item,
                Previsao = x.DataEntrega.HasValue ? DateOnly.FromDateTime(x.DataEntrega.Value) : null,
                Entregue = x.Entregue
            }).ToList();
        }

        public async Task<string?> GetNomeFornecedorAsync(int idFornecedor, CancellationToken ct)
            => await _db.Fornecedores.AsNoTracking().Where(f => f.IdFornecedor == idFornecedor)
                .Select(f => f.Razaosocial != null && f.Razaosocial != "" ? f.Razaosocial : f.Fantasia).FirstOrDefaultAsync(ct);
    }
}
