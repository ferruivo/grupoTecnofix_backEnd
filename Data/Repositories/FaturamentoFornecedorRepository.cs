using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class FaturamentoFornecedorRepository : IFaturamentoFornecedorRepository
    {
        private readonly AppDbContext _db;

        public FaturamentoFornecedorRepository(AppDbContext db) => _db = db;

        /// <summary>
        /// Itens de NF de venda (regra em RelatorioNotaVendaQuery, somenteVendas=true como no legado) com o fornecedor de origem:
        /// NotaFiscalItem.IdConsumo -> Consumolote.IdConsumolote -> Lote.IdLote -> PedidosCompra.IdFornecedor.
        /// Itens sem consumo de lote ficam com IdFornecedor nulo (legado: LEFT JOIN -> grupo "sem fornecedor").
        /// Filtro IdFornecedor exclui os sem rastreio (legado: c.fornecedor_id = :p).
        /// </summary>
        public async Task<List<FaturamentoFornecedorLinhaDto>> GetLinhasAsync(FaturamentoFornecedorFiltroDto f, CancellationToken ct)
        {
            var notas = RelatorioNotaVendaQuery.NotasSaida(_db, f.DataInicio, f.DataFim, somenteVendas: true);

            var q = from i in _db.NotaFiscalItems.AsNoTracking()
                    join n in notas on i.IdNotaFiscal equals n.IdNotaFiscal
                    select new FaturamentoFornecedorLinhaDto
                    {
                        IdNotaFiscal = i.IdNotaFiscal,
                        Valor = i.ValorProduto - i.ValorDesconto,
                        IdFornecedor = (from cl in _db.Consumolotes
                                        join l in _db.Lotes on cl.Idlote equals l.IdLote
                                        join pc in _db.PedidosCompras on l.PedidoCompra equals pc.IdPedidoCompra
                                        where cl.IdConsumolote == i.IdConsumo
                                        select (int?)pc.IdFornecedor).FirstOrDefault()
                    };

            if (f.IdFornecedor.HasValue)
            {
                var idf = f.IdFornecedor.Value;
                q = q.Where(x => x.IdFornecedor == idf);
            }

            return await q.ToListAsync(ct);
        }

        public async Task<Dictionary<int, string>> GetNomesFornecedoresAsync(IEnumerable<int> ids, CancellationToken ct)
        {
            var lista = ids.Distinct().ToList();
            if (lista.Count == 0) return new();
            return await _db.Fornecedores.AsNoTracking()
                .Where(x => lista.Contains(x.IdFornecedor))
                .Select(x => new { x.IdFornecedor, Nome = x.Razaosocial ?? x.Fantasia ?? "" })
                .ToDictionaryAsync(x => x.IdFornecedor, x => x.Nome, ct);
        }
    }
}
