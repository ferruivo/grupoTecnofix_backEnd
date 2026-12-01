using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Dashboard;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class DashboardRepository : IDashboardRepository
    {
        private readonly AppDbContext _db;

        public DashboardRepository(AppDbContext db) => _db = db;

        public async Task<DashboardResumoDto> GetResumoAsync(CancellationToken ct)
        {
            var hoje = DateTime.Today;
            var iniMes = new DateTime(hoje.Year, hoje.Month, 1);
            var iniProx = iniMes.AddMonths(1);
            var iniAnt = iniMes.AddMonths(-1);

            var dto = new DashboardResumoDto
            {
                TotalClientes = await _db.Clientes.AsNoTracking().CountAsync(ct),
                TotalTransportadoras = await _db.Transportadoras.AsNoTracking().CountAsync(ct),
                UsuariosAtivos = await _db.Usuarios.AsNoTracking().CountAsync(u => u.Ativo, ct),
                PedidosVendaMes = await _db.PedidosVenda.AsNoTracking()
                    .CountAsync(p => p.DataPedido >= iniMes && p.DataPedido < iniProx, ct),
                ValorVendasMes = await _db.PedidosVendaItens.AsNoTracking()
                    .Where(i => _db.PedidosVenda.Any(p => p.IdPedidoVenda == i.IdPedidoVenda
                        && p.DataPedido >= iniMes && p.DataPedido < iniProx))
                    .SumAsync(i => (decimal?)(i.Quantidade * i.PrecoUnitario), ct) ?? 0m,
                ValorVendasMesAnterior = await _db.PedidosVendaItens.AsNoTracking()
                    .Where(i => _db.PedidosVenda.Any(p => p.IdPedidoVenda == i.IdPedidoVenda
                        && p.DataPedido >= iniAnt && p.DataPedido < iniMes))
                    .SumAsync(i => (decimal?)(i.Quantidade * i.PrecoUnitario), ct) ?? 0m,
                ItensPendentesLiberacao = await _db.PedidosVendaItens.AsNoTracking()
                    .CountAsync(i => i.Quantidade > (_db.Consumolotes
                        .Where(c => c.Idpedidovenda == i.IdPedidoVenda && c.Item == i.Item)
                        .Sum(c => (decimal?)c.Quantidade) ?? 0m), ct),
                LotesAguardandoInspecao = await _db.Lotes.AsNoTracking().CountAsync(l => l.Status == "I", ct)
            };

            var pedidos = await (from p in _db.PedidosVenda.AsNoTracking()
                                 join c in _db.Clientes.AsNoTracking() on p.IdCliente equals c.IdCliente
                                 orderby p.DataPedido descending
                                 select new { p.IdPedidoVenda, c.Nome, p.DataPedido })
                                .Take(10).ToListAsync(ct);

            var lotes = await _db.Lotes.AsNoTracking()
                .OrderByDescending(l => l.DataEntrada).ThenByDescending(l => l.IdLote)
                .Select(l => new { l.IdLote, l.DataEntrada })
                .Take(10).ToListAsync(ct);

            dto.AtividadeRecente = pedidos
                .Select(p => new DashboardAtividadeDto
                {
                    Tipo = "pedido",
                    Descricao = $"Pedido #{p.IdPedidoVenda} - {p.Nome}",
                    Data = p.DataPedido
                })
                .Concat(lotes.Select(l => new DashboardAtividadeDto
                {
                    Tipo = "lote",
                    Descricao = $"Lote #{l.IdLote} recebido",
                    Data = l.DataEntrada.ToDateTime(TimeOnly.MinValue)
                }))
                .OrderByDescending(a => a.Data)
                .Take(10)
                .ToList();

            return dto;
        }
    }
}
