using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class EstoqueValorizadoRepository : IEstoqueValorizadoRepository
    {
        private readonly AppDbContext _db;

        public EstoqueValorizadoRepository(AppDbContext db) => _db = db;

        /// <summary>
        /// Regra de saldo igual ao Dashboard "vendido sem estoque": lotes Status A/C, saldo = Quantidade - QtdUtilizada.
        /// Grupo = Substring(Codigo,3,3) (prefixo). Custo = PedidosCompraIten.PrecoUnitario de (Lote.PedidoCompra, Lote.ItemPedidoCompra).
        /// </summary>
        public async Task<List<LoteSaldoLinhaDto>> GetLotesComSaldoAsync(string? grupo, int? idProduto, CancellationToken ct)
        {
            var produtos = _db.Produtos.AsNoTracking().AsQueryable();
            grupo = grupo?.Trim();
            if (!string.IsNullOrEmpty(grupo))
                produtos = produtos.Where(p => p.Codigo.Length >= 6 && p.Codigo.Substring(3, 3).StartsWith(grupo));
            if (idProduto.HasValue) produtos = produtos.Where(p => p.IdProduto == idProduto.Value);

            var q = from l in _db.Lotes.AsNoTracking()
                    where (l.Status == "A" || l.Status == "C") && l.Quantidade - (l.QtdUtilizada ?? 0m) > 0
                    join p in produtos on l.IdProduto equals p.IdProduto
                    select new LoteSaldoLinhaDto
                    {
                        IdLote = l.IdLote,
                        IdProduto = p.IdProduto,
                        Codigo = p.Codigo,
                        Descricao = p.Descricao,
                        Status = l.Status,
                        DataEntrada = l.DataEntrada,
                        PedidoCompra = l.PedidoCompra,
                        ItemPedidoCompra = l.ItemPedidoCompra,
                        Saldo = l.Quantidade - (l.QtdUtilizada ?? 0m),
                        CustoUnitario = _db.PedidosCompraItens
                            .Where(i => i.IdPedidoCompra == l.PedidoCompra && i.Item == l.ItemPedidoCompra)
                            .Select(i => (decimal?)i.PrecoUnitario).FirstOrDefault()
                    };
            return await q.OrderBy(x => x.Codigo).ThenBy(x => x.IdLote).ToListAsync(ct);
        }
    }
}
