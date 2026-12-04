using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Dashboard;
using GrupoTecnofix_Api.Utils;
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

            dto.PedidosVendaMesAnterior = await _db.PedidosVenda.AsNoTracking()
                .CountAsync(p => p.DataPedido >= iniAnt && p.DataPedido < iniMes, ct);

            // Vendas dos últimos 6 meses (valor = soma dos itens, mesmo critério dos cards)
            var iniSerie = iniMes.AddMonths(-5);
            var serie = await (from i in _db.PedidosVendaItens.AsNoTracking()
                               join p in _db.PedidosVenda.AsNoTracking() on i.IdPedidoVenda equals p.IdPedidoVenda
                               where p.DataPedido >= iniSerie && p.DataPedido < iniProx
                               group new { i, p } by new { p.DataPedido.Year, p.DataPedido.Month } into g
                               select new
                               {
                                   g.Key.Year,
                                   g.Key.Month,
                                   Valor = g.Sum(x => x.i.Quantidade * x.i.PrecoUnitario),
                                   Pedidos = g.Select(x => x.p.IdPedidoVenda).Distinct().Count()
                               }).ToListAsync(ct);
            for (var m = iniSerie; m < iniProx; m = m.AddMonths(1))
            {
                var r = serie.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month);
                dto.VendasPorMes.Add(new DashboardVendaMesDto { Mes = m.ToString("yyyy-MM"), Valor = r?.Valor ?? 0m, Pedidos = r?.Pedidos ?? 0 });
            }

            dto.UltimosPedidos = await (from p in _db.PedidosVenda.AsNoTracking()
                                        join c in _db.Clientes.AsNoTracking() on p.IdCliente equals c.IdCliente
                                        orderby p.DataPedido descending, p.IdPedidoVenda descending
                                        select new DashboardPedidoDto
                                        {
                                            IdPedidoVenda = p.IdPedidoVenda,
                                            Cliente = c.Nome,
                                            DataPedido = p.DataPedido,
                                            TotalPedido = p.TotalPedido
                                        }).Take(8).ToListAsync(ct);

            dto.TopClientesMes = await (from i in _db.PedidosVendaItens.AsNoTracking()
                                        join p in _db.PedidosVenda.AsNoTracking() on i.IdPedidoVenda equals p.IdPedidoVenda
                                        join c in _db.Clientes.AsNoTracking() on p.IdCliente equals c.IdCliente
                                        where p.DataPedido >= iniMes && p.DataPedido < iniProx
                                        group new { i, p } by c.Nome into g
                                        orderby g.Sum(x => x.i.Quantidade * x.i.PrecoUnitario) descending
                                        select new DashboardTopClienteDto
                                        {
                                            Cliente = g.Key,
                                            Valor = g.Sum(x => x.i.Quantidade * x.i.PrecoUnitario),
                                            Pedidos = g.Select(x => x.p.IdPedidoVenda).Distinct().Count()
                                        }).Take(5).ToListAsync(ct);

            // Filas: liberado (aguardando separação) e separado (aguardando faturamento)
            dto.AguardandoSeparacao = await FilaAsync(ConsumoLoteStatus.Liberado, ct);
            dto.AguardandoFaturamento = await FilaAsync(ConsumoLoteStatus.Separado, ct);
            dto.PedidosAguardandoSeparacao = await ContaFilaAsync(ConsumoLoteStatus.Liberado, ct);
            dto.PedidosAguardandoFaturamento = await ContaFilaAsync(ConsumoLoteStatus.Separado, ct);
            dto.ValorAguardandoFaturamento = await (from c in _db.Consumolotes.AsNoTracking()
                                                    join i in _db.PedidosVendaItens.AsNoTracking()
                                                        on new { IdPedidoVenda = c.Idpedidovenda, c.Item } equals new { i.IdPedidoVenda, i.Item }
                                                    where c.Notafiscal == ConsumoLoteStatus.Separado
                                                    select (decimal?)(c.Quantidade * i.PrecoUnitario)).SumAsync(ct) ?? 0m;

            var lotesInsp = await (from l in _db.Lotes.AsNoTracking()
                                   join p in _db.Produtos.AsNoTracking() on l.IdProduto equals p.IdProduto
                                   where l.Status == "I"
                                   orderby l.DataEntrada, l.IdLote
                                   select new { l.IdLote, p.Codigo, p.Descricao, l.Quantidade, l.DataEntrada })
                                  .Take(8).ToListAsync(ct);
            dto.LotesParaInspecao = lotesInsp.Select(l =>
            {
                var d = l.DataEntrada.ToDateTime(TimeOnly.MinValue);
                return new DashboardLoteDto
                {
                    IdLote = l.IdLote,
                    ProdutoCodigo = l.Codigo,
                    ProdutoDescricao = l.Descricao,
                    Quantidade = l.Quantidade,
                    DataEntrada = d,
                    DiasAguardando = Math.Max(0, (hoje - d).Days)
                };
            }).ToList();

            await PreencherComprasECoberturaAsync(dto, hoje, iniMes, iniProx, iniAnt, ct);

            return dto;
        }

        private async Task PreencherComprasECoberturaAsync(DashboardResumoDto dto, DateTime hoje, DateTime iniMes, DateTime iniProx, DateTime iniAnt, CancellationToken ct)
        {
            // ---- Pedidos de compra: itens com saldo a receber (qtd pedida - qtd já recebida em lotes)
            var pcItens = await (from i in _db.PedidosCompraItens.AsNoTracking()
                                 join pc in _db.PedidosCompras.AsNoTracking() on i.IdPedidoCompra equals pc.IdPedidoCompra
                                 join f in _db.Fornecedores.AsNoTracking() on pc.IdFornecedor equals f.IdFornecedor
                                 select new
                                 {
                                     i.IdPedidoCompra,
                                     i.IdProduto,
                                     i.Quantidade,
                                     i.PrecoUnitario,
                                     pc.DataEmissao,
                                     Fornecedor = f.Fantasia ?? f.Razaosocial,
                                     Recebido = _db.Lotes.Where(l => l.PedidoCompra == i.IdPedidoCompra && l.ItemPedidoCompra == i.Item)
                                                         .Sum(l => (decimal?)l.Quantidade) ?? 0m
                                 }).ToListAsync(ct);
            var pcPend = pcItens.Where(x => x.Quantidade > x.Recebido)
                                .Select(x => new { x.IdPedidoCompra, x.IdProduto, x.DataEmissao, x.Fornecedor, Pend = x.Quantidade - x.Recebido, x.PrecoUnitario })
                                .ToList();

            var abertos = pcPend.GroupBy(x => new { x.IdPedidoCompra, x.Fornecedor, x.DataEmissao }).ToList();
            dto.PedidosCompraAbertos = abertos.Count;
            dto.ValorPedidosCompraAbertos = pcPend.Sum(x => x.Pend * x.PrecoUnitario);
            dto.PedidosCompraEmAberto = abertos
                .OrderByDescending(g => g.Key.IdPedidoCompra).Take(8)
                .Select(g => new DashboardPedidoCompraDto
                {
                    IdPedidoCompra = g.Key.IdPedidoCompra,
                    Fornecedor = g.Key.Fornecedor ?? string.Empty,
                    DataEmissao = g.Key.DataEmissao.ToDateTime(TimeOnly.MinValue),
                    ItensPendentes = g.Count(),
                    ValorPendente = g.Sum(x => x.Pend * x.PrecoUnitario)
                }).ToList();

            // ---- Compras por mês (últimos 6) e comparativo
            var iniSerie = iniMes.AddMonths(-5);
            var dIni = DateOnly.FromDateTime(iniSerie);
            var dFim = DateOnly.FromDateTime(iniProx);
            var compras = await _db.PedidosCompras.AsNoTracking()
                .Where(p => p.DataEmissao >= dIni && p.DataEmissao < dFim)
                .Select(p => new { p.DataEmissao.Year, p.DataEmissao.Month, p.TotalPedido })
                .ToListAsync(ct);
            for (var m = iniSerie; m < iniProx; m = m.AddMonths(1))
            {
                var g = compras.Where(c => c.Year == m.Year && c.Month == m.Month).ToList();
                dto.ComprasPorMes.Add(new DashboardVendaMesDto { Mes = m.ToString("yyyy-MM"), Valor = g.Sum(c => c.TotalPedido), Pedidos = g.Count });
            }
            var cm = dto.ComprasPorMes[^1];
            var ca = dto.ComprasPorMes[^2];
            dto.ValorComprasMes = cm.Valor; dto.PedidosCompraMes = cm.Pedidos;
            dto.ValorComprasMesAnterior = ca.Valor; dto.PedidosCompraMesAnterior = ca.Pedidos;

            // ---- Venda pendente (itens sem lote liberado) por produto
            var pvPend = await (from i in _db.PedidosVendaItens.AsNoTracking()
                                let consumido = _db.Consumolotes.Where(c => c.Idpedidovenda == i.IdPedidoVenda && c.Item == i.Item)
                                                                .Sum(c => (decimal?)c.Quantidade) ?? 0m
                                where i.Quantidade > consumido
                                select new { i.IdPedidoVenda, i.IdProduto, Pend = i.Quantidade - consumido })
                               .ToListAsync(ct);
            if (pvPend.Count == 0) return;

            var estoque = (await _db.Lotes.AsNoTracking()
                    .Where(l => (l.Status == "A" || l.Status == "C"))
                    .GroupBy(l => l.IdProduto)
                    .Select(g => new { IdProduto = g.Key, Saldo = g.Sum(l => l.Quantidade - (l.QtdUtilizada ?? 0m)) })
                    .ToListAsync(ct))
                .ToDictionary(x => x.IdProduto, x => x.Saldo);

            var porProduto = pvPend.GroupBy(x => x.IdProduto).Select(g => new
            {
                IdProduto = g.Key,
                Qtd = g.Sum(x => x.Pend),
                Pedidos = g.Select(x => x.IdPedidoVenda).Distinct().OrderBy(x => x).ToList()
            }).ToList();

            var linhas = new List<(int IdProduto, decimal Qtd, decimal Est, decimal Falta, decimal Rec, string Sit, List<int> Pv, List<int> Pc)>();
            foreach (var p in porProduto)
            {
                var est = Math.Max(0m, estoque.GetValueOrDefault(p.IdProduto));
                var falta = p.Qtd - est;
                if (falta <= 0) continue;
                var pcsProd = pcPend.Where(x => x.IdProduto == p.IdProduto).ToList();
                var rec = pcsProd.Sum(x => x.Pend);
                var sit = rec >= falta ? "coberto" : rec > 0 ? "parcial" : "sem";
                linhas.Add((p.IdProduto, p.Qtd, est, falta, rec, sit, p.Pedidos, pcsProd.Select(x => x.IdPedidoCompra).Distinct().OrderBy(x => x).ToList()));
            }
            if (linhas.Count == 0) return;

            dto.ProdutosSemEstoque = linhas.Count;
            dto.ProdutosCobertos = linhas.Count(l => l.Sit == "coberto");
            dto.ProdutosParciais = linhas.Count(l => l.Sit == "parcial");
            dto.ProdutosSemCobertura = linhas.Count(l => l.Sit == "sem");

            var ids = linhas.Select(l => l.IdProduto).ToList();
            var prods = await _db.Produtos.AsNoTracking().Where(p => ids.Contains(p.IdProduto))
                .Select(p => new { p.IdProduto, p.Codigo, p.Descricao }).ToDictionaryAsync(p => p.IdProduto, ct);

            static int Ordem(string s) => s == "sem" ? 0 : s == "parcial" ? 1 : 2;
            dto.ItensSemEstoque = linhas
                .OrderBy(l => Ordem(l.Sit)).ThenByDescending(l => l.Falta)
                .Take(15)
                .Select(l => new DashboardSemEstoqueDto
                {
                    IdProduto = l.IdProduto,
                    ProdutoCodigo = prods.TryGetValue(l.IdProduto, out var pr) ? pr.Codigo : string.Empty,
                    ProdutoDescricao = pr?.Descricao ?? string.Empty,
                    QtdVendida = l.Qtd,
                    Estoque = l.Est,
                    Falta = l.Falta,
                    AReceber = l.Rec,
                    Situacao = l.Sit,
                    PedidosVenda = l.Pv.Take(8).ToList(),
                    PedidosCompra = l.Pc.Take(8).ToList()
                }).ToList();
        }

        private Task<int> ContaFilaAsync(long status, CancellationToken ct) =>
            _db.Consumolotes.AsNoTracking().Where(c => c.Notafiscal == status)
                .Select(c => c.Idpedidovenda).Distinct().CountAsync(ct);

        private async Task<List<DashboardFilaPedidoDto>> FilaAsync(long status, CancellationToken ct)
        {
            var rows = await (from c in _db.Consumolotes.AsNoTracking()
                              join p in _db.PedidosVenda.AsNoTracking() on c.Idpedidovenda equals p.IdPedidoVenda
                              join cl in _db.Clientes.AsNoTracking() on p.IdCliente equals cl.IdCliente
                              where c.Notafiscal == status
                              group c by new { c.Idpedidovenda, cl.Nome } into g
                              orderby g.Max(x => x.Data) descending, g.Key.Idpedidovenda descending
                              select new
                              {
                                  g.Key.Idpedidovenda,
                                  g.Key.Nome,
                                  Itens = g.Select(x => x.Item).Distinct().Count(),
                                  Qtd = g.Sum(x => x.Quantidade),
                                  Data = g.Max(x => x.Data)
                              }).Take(8).ToListAsync(ct);
            return rows.Select(r => new DashboardFilaPedidoDto
            {
                IdPedidoVenda = r.Idpedidovenda,
                Cliente = r.Nome,
                Itens = r.Itens,
                Quantidade = r.Qtd,
                Data = r.Data.ToDateTime(TimeOnly.MinValue)
            }).ToList();
        }
    }
}
