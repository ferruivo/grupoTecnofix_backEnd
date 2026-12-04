using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class PendenciaComprasService : IPendenciaComprasService
    {
        private readonly IPendenciaComprasRepository _repo;

        public PendenciaComprasService(IPendenciaComprasRepository repo) => _repo = repo;

        public async Task<PendenciaComprasDto> GetAsync(PendenciaComprasFiltroDto filtro, CancellationToken ct)
        {
            if (filtro.DataInicio.HasValue && filtro.DataFim.HasValue && filtro.DataInicio.Value.Date > filtro.DataFim.Value.Date)
                throw new BadRequestException("Data inicial não pode ser maior que a data final.");

            var itens = await _repo.GetItensAsync(filtro, ct);
            return new PendenciaComprasDto
            {
                Itens = itens,
                Totais = new PendenciaComprasTotaisDto
                {
                    QtdItens = itens.Count,
                    QtdPedidos = itens.Select(i => i.IdPedidoCompra).Distinct().Count(),
                    QtdFornecedores = itens.Select(i => i.IdFornecedor).Distinct().Count(),
                    Quantidade = itens.Sum(i => i.Quantidade),
                    Recebido = itens.Sum(i => i.Recebido),
                    AReceber = itens.Sum(i => i.AReceber),
                    ValorPendente = itens.Sum(i => i.ValorPendente)
                }
            };
        }

        public async Task<byte[]> ExportAsync(PendenciaComprasFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetAsync(filtro, ct);
            var t = r.Totais;
            var colunas = new List<Coluna<PendenciaComprasItemDto>>
            {
                Coluna<PendenciaComprasItemDto>.Data("Emissão", x => x.DataEmissao),
                Coluna<PendenciaComprasItemDto>.Inteiro("Cód. Fornecedor", x => x.IdFornecedor),
                Coluna<PendenciaComprasItemDto>.Texto("Fornecedor", x => x.Fornecedor),
                Coluna<PendenciaComprasItemDto>.Inteiro("Pedido", x => x.IdPedidoCompra),
                Coluna<PendenciaComprasItemDto>.Inteiro("Item", x => x.Item),
                Coluna<PendenciaComprasItemDto>.Texto("Código", x => x.CodigoProduto),
                Coluna<PendenciaComprasItemDto>.Texto("Descrição", x => x.Descricao),
                Coluna<PendenciaComprasItemDto>.Decimal("Quantidade", x => x.Quantidade),
                Coluna<PendenciaComprasItemDto>.Decimal("Recebido", x => x.Recebido),
                Coluna<PendenciaComprasItemDto>.Decimal("A receber", x => x.AReceber),
                Coluna<PendenciaComprasItemDto>.Decimal("Preço unit.", x => x.PrecoUnitario),
                Coluna<PendenciaComprasItemDto>.Decimal("Valor pendente", x => x.ValorPendente),
                Coluna<PendenciaComprasItemDto>.Data("Entrega prevista", x => x.DataEntrega),
                Coluna<PendenciaComprasItemDto>.Texto("Responsável", x => x.Responsavel)
            };
            var totais = new object?[] { null, null, "TOTAL", t.QtdPedidos, t.QtdItens, null, null, t.Quantidade, t.Recebido, t.AReceber, null, t.ValorPendente, null, null };
            return RelatorioExcel.Gerar("Pendência de compras", colunas, r.Itens, totais);
        }
    }
}
