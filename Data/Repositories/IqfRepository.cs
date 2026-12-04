using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    /// <summary>
    /// Lotes ja inspecionados (Lote.Status A/C/R) por fornecedor do pedido de compra, agrupados por mes de DataEntrada.
    /// Mesma query do legado (lote -> pedidocompra -> fornecedor, status in A,R,C, MONTH(data_entrada)).
    /// </summary>
    public class IqfRepository : IIqfRepository
    {
        private readonly AppDbContext _db;

        public IqfRepository(AppDbContext db) => _db = db;

        public async Task<List<IqfContagemDto>> GetContagensAsync(int ano, int mesIni, int mesFim, int? idFornecedor, CancellationToken ct)
        {
            var ini = new DateOnly(ano, mesIni, 1);
            var fim = new DateOnly(ano, mesFim, 1).AddMonths(1); // exclusivo

            var q = from l in _db.Lotes.AsNoTracking()
                    join p in _db.PedidosCompras.AsNoTracking() on l.PedidoCompra equals p.IdPedidoCompra
                    join f in _db.Fornecedores.AsNoTracking() on p.IdFornecedor equals f.IdFornecedor
                    where (l.Status == "A" || l.Status == "C" || l.Status == "R")
                          && l.DataEntrada >= ini && l.DataEntrada < fim
                    select new { f.IdFornecedor, f.Razaosocial, f.Fantasia, l.DataEntrada, l.Status };
            if (idFornecedor.HasValue)
            {
                var id = idFornecedor.Value;
                q = q.Where(x => x.IdFornecedor == id);
            }

            var rows = await q.GroupBy(x => new { x.IdFornecedor, x.Razaosocial, x.Fantasia, x.DataEntrada.Month, x.Status })
                .Select(g => new { g.Key.IdFornecedor, g.Key.Razaosocial, g.Key.Fantasia, g.Key.Month, g.Key.Status, Total = g.Count() })
                .ToListAsync(ct);

            return rows.Select(r => new IqfContagemDto
            {
                IdFornecedor = r.IdFornecedor,
                Fornecedor = !string.IsNullOrWhiteSpace(r.Razaosocial) ? r.Razaosocial! : r.Fantasia ?? "",
                Mes = r.Month,
                Status = r.Status,
                Total = r.Total
            }).ToList();
        }

        public async Task<string?> GetNomeFornecedorAsync(int idFornecedor, CancellationToken ct)
            => await _db.Fornecedores.AsNoTracking().Where(f => f.IdFornecedor == idFornecedor)
                .Select(f => f.Razaosocial != null && f.Razaosocial != "" ? f.Razaosocial : f.Fantasia).FirstOrDefaultAsync(ct);
    }
}
