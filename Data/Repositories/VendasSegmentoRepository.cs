using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class VendasSegmentoRepository : IVendasSegmentoRepository
    {
        private readonly AppDbContext _db;

        public VendasSegmentoRepository(AppDbContext db) => _db = db;

        /// <summary>
        /// Itens de NF de venda (ver NotasVendaQuery) agrupados por segmento do cliente (Cliente.Segmento, lista fixa).
        /// Vendedor = vendedor interno do cliente (legado: clientes.vendedor_int).
        /// </summary>
        public async Task<List<VendasSegmentoItemDto>> GetItensAsync(VendasSegmentoFiltroDto f, CancellationToken ct)
        {
            var notas = NotasVendaQuery.Notas(_db, f.SomenteVendas, NotasVendaQuery.Dia(f.DataInicio), NotasVendaQuery.Dia(f.DataFim));
            var clientes = _db.Clientes.AsNoTracking().AsQueryable();
            if (f.IdCliente.HasValue) clientes = clientes.Where(c => c.IdCliente == f.IdCliente.Value);
            if (f.IdVendedor.HasValue) clientes = clientes.Where(c => c.IdVendedorinterno == f.IdVendedor.Value);
            var seg = SegmentosCliente.Normalizar(f.Segmento);
            if (seg != null) clientes = clientes.Where(c => c.Segmento == seg);

            var q = from n in notas
                    join c in clientes on n.IdDestinatario equals (int?)c.IdCliente
                    from i in n.NotaFiscalItems
                    orderby c.Segmento, n.DataEmissao, n.NumeroNota, i.Item
                    select new VendasSegmentoItemDto
                    {
                        IdNotaFiscal = n.IdNotaFiscal,
                        NumeroNota = n.NumeroNota,
                        DataEmissao = n.DataEmissao,
                        IdCliente = c.IdCliente,
                        Cliente = c.Nome != "" ? c.Nome : c.Fantasia,
                        Segmento = c.Segmento ?? "",
                        Item = i.Item,
                        Codigo = i.CodigoProduto ?? "",
                        Descricao = i.DescricaoProduto ?? "",
                        Quantidade = i.Quantidade,
                        PrecoUnitario = i.PrecoUnitario,
                        Total = i.Quantidade * i.PrecoUnitario
                    };
            return await q.ToListAsync(ct);
        }
    }
}
