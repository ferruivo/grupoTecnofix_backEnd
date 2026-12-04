using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class PendenciaVendasService : IPendenciaVendasService
    {
        private readonly IPendenciaVendasRepository _repo;

        public PendenciaVendasService(IPendenciaVendasRepository repo) => _repo = repo;

        public async Task<PendenciaVendasDto> GetAsync(PendenciaVendasFiltroDto filtro, CancellationToken ct)
        {
            if (filtro.DataInicio.HasValue && filtro.DataFim.HasValue && filtro.DataInicio.Value.Date > filtro.DataFim.Value.Date)
                throw new BadRequestException("Data inicial não pode ser maior que a data final.");

            var itens = await _repo.GetItensAsync(filtro, ct);
            return new PendenciaVendasDto
            {
                Analitico = filtro.Analitico,
                Itens = itens,
                Totais = new PendenciaVendasTotaisDto
                {
                    QtdItens = itens.Count,
                    QtdPedidos = itens.Select(i => i.IdPedidoVenda).Distinct().Count(),
                    QtdClientes = itens.Select(i => i.IdCliente).Distinct().Count(),
                    Quantidade = itens.Sum(i => i.Quantidade),
                    Entregue = itens.Sum(i => i.Entregue),
                    Restante = itens.Sum(i => i.Restante),
                    ValorPendente = itens.Sum(i => i.ValorPendente ?? 0m)
                }
            };
        }

        public async Task<byte[]> ExportAsync(PendenciaVendasFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetAsync(filtro, ct);
            var t = r.Totais;
            var colunas = new List<Coluna<PendenciaVendasItemDto>>
            {
                Coluna<PendenciaVendasItemDto>.Data("Data pedido", x => x.DataPedido),
                Coluna<PendenciaVendasItemDto>.Inteiro("Cód. Cliente", x => x.IdCliente),
                Coluna<PendenciaVendasItemDto>.Texto("Cliente", x => x.Cliente),
                Coluna<PendenciaVendasItemDto>.Inteiro("Pedido", x => x.IdPedidoVenda),
                Coluna<PendenciaVendasItemDto>.Inteiro("Item", x => x.Item),
                Coluna<PendenciaVendasItemDto>.Texto("Código", x => x.CodigoProduto),
                Coluna<PendenciaVendasItemDto>.Texto("Descrição", x => x.Descricao),
                Coluna<PendenciaVendasItemDto>.Decimal("Quantidade", x => x.Quantidade),
                Coluna<PendenciaVendasItemDto>.Decimal("Entregue", x => x.Entregue),
                Coluna<PendenciaVendasItemDto>.Decimal("Restante", x => x.Restante)
            };
            var totais = new List<object?> { null, null, "TOTAL", t.QtdPedidos, null, null, null, t.Quantidade, t.Entregue, t.Restante };
            if (filtro.Analitico)
            {
                colunas.AddRange(new[]
                {
                    Coluna<PendenciaVendasItemDto>.Texto("Prod. Cliente", x => x.ProdutoCliente),
                    Coluna<PendenciaVendasItemDto>.Texto("Pedido Cliente", x => x.NumeroPedidoCliente),
                    Coluna<PendenciaVendasItemDto>.Texto("Nosso prazo", x => x.NossoPrazo),
                    Coluna<PendenciaVendasItemDto>.Texto("Prazo cliente", x => x.PrazoCliente),
                    Coluna<PendenciaVendasItemDto>.Decimal("Preço unit.", x => x.PrecoUnitario),
                    Coluna<PendenciaVendasItemDto>.Decimal("Valor pendente", x => x.ValorPendente),
                    Coluna<PendenciaVendasItemDto>.Decimal("Estoque", x => x.Estoque)
                });
                totais.AddRange(new object?[] { null, null, null, null, null, t.ValorPendente, null });
            }
            return RelatorioExcel.Gerar(filtro.Analitico ? "Pendência analítico" : "Pendência sintético", colunas, r.Itens, totais);
        }
    }
}
