using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class RelatoriosRepository : IRelatoriosRepository
    {
        private readonly AppDbContext _db;

        public RelatoriosRepository(AppDbContext db) => _db = db;

        // Pedido + Cliente + Municipio (endereco principal: Cliente.IdMunicipio)
        private IQueryable<PedidoCidadeRow> BaseQuery(PedidosPorCidadeFiltroDto f)
        {
            var pedidos = _db.PedidosVenda.AsNoTracking().AsQueryable();

            if (f.DataInicio.HasValue)
            {
                var ini = f.DataInicio.Value.Date;
                pedidos = pedidos.Where(p => p.DataPedido >= ini);
            }
            if (f.DataFim.HasValue)
            {
                var fimExcl = f.DataFim.Value.Date.AddDays(1);
                pedidos = pedidos.Where(p => p.DataPedido < fimExcl);
            }
            if (f.IdVendedor.HasValue)
                pedidos = pedidos.Where(p => p.IdVendedor == f.IdVendedor.Value);

            var q = from p in pedidos
                    join c in _db.Clientes.AsNoTracking() on p.IdCliente equals c.IdCliente
                    join m in _db.Municipios.AsNoTracking() on c.IdMunicipio equals m.IdMunicipio
                    select new PedidoCidadeRow
                    {
                        IdPedidoVenda = p.IdPedidoVenda,
                        DataPedido = p.DataPedido,
                        IdCliente = c.IdCliente,
                        IdVendedor = p.IdVendedor,
                        IdMunicipio = m.IdMunicipio,
                        Cidade = m.Nome,
                        Uf = m.Uf,
                        TotalProdutos = p.TotalProdutos,
                        TotalPedido = p.TotalPedido
                    };

            if (!string.IsNullOrWhiteSpace(f.Uf))
            {
                var uf = f.Uf;
                q = q.Where(x => x.Uf == uf);
            }
            if (f.IdMunicipio.HasValue)
                q = q.Where(x => x.IdMunicipio == f.IdMunicipio.Value);

            return q;
        }

        public async Task<List<PedidosPorCidadeItemDto>> GetPedidosPorCidadeAsync(PedidosPorCidadeFiltroDto filtro, CancellationToken ct)
        {
            return await BaseQuery(filtro)
                .GroupBy(x => new { x.IdMunicipio, x.Cidade, x.Uf })
                .Select(g => new PedidosPorCidadeItemDto
                {
                    IdMunicipio = g.Key.IdMunicipio,
                    Cidade = g.Key.Cidade,
                    Uf = g.Key.Uf,
                    QtdPedidos = g.Count(),
                    QtdClientes = g.Select(x => x.IdCliente).Distinct().Count(),
                    TotalProdutos = g.Sum(x => x.TotalProdutos),
                    TotalPedido = g.Sum(x => x.TotalPedido)
                })
                .OrderByDescending(x => x.TotalPedido)
                .ToListAsync(ct);
        }

        public Task<int> GetTotalClientesDistintosAsync(PedidosPorCidadeFiltroDto filtro, CancellationToken ct)
            => BaseQuery(filtro).Select(x => x.IdCliente).Distinct().CountAsync(ct);

        public async Task<List<PedidoDaCidadeDto>> GetPedidosDaCidadeAsync(int idMunicipio, PedidosPorCidadeFiltroDto filtro, CancellationToken ct)
        {
            filtro.IdMunicipio = idMunicipio;
            filtro.Uf = null;

            var q = from x in BaseQuery(filtro)
                    join c in _db.Clientes.AsNoTracking() on x.IdCliente equals c.IdCliente
                    join v in _db.Vendedores.AsNoTracking() on x.IdVendedor equals v.IdVendedor into vj
                    from v in vj.DefaultIfEmpty()
                    join u in _db.Usuarios.AsNoTracking() on (v == null ? 0 : v.IdUsuario) equals u.IdUsuario into uj
                    from u in uj.DefaultIfEmpty()
                    orderby x.DataPedido descending
                    select new PedidoDaCidadeDto
                    {
                        IdPedidoVenda = x.IdPedidoVenda,
                        DataPedido = x.DataPedido,
                        IdCliente = c.IdCliente,
                        Cliente = !string.IsNullOrEmpty(c.Fantasia) ? c.Fantasia : c.Nome,
                        Documento = c.Cnpj ?? c.Cpf,
                        Vendedor = u == null ? "" : (u.NomeExibicao ?? u.NomeCompleto),
                        TotalPedido = x.TotalPedido
                    };

            return await q.ToListAsync(ct);
        }

        private class PedidoCidadeRow
        {
            public int IdPedidoVenda { get; set; }
            public DateTime DataPedido { get; set; }
            public int IdCliente { get; set; }
            public int IdVendedor { get; set; }
            public int IdMunicipio { get; set; }
            public string Cidade { get; set; } = "";
            public string Uf { get; set; } = "";
            public decimal TotalProdutos { get; set; }
            public decimal TotalPedido { get; set; }
        }
    }
}
