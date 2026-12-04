using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    /// <summary>
    /// Kardex de Venda (legado UKardex / rav KardexVenda): rastro NF x lote x pedido (cliente) x usuario/data do pedido.
    /// Regras: exige ao menos um filtro (periodo, cliente, produto ou cod. produto do cliente) como no legado;
    /// paginado (PageSize max 200) e export sem paginacao limitado a 50.000 linhas.
    /// Divergencias: legado nao filtrava status da NF/CFOP (aqui AUTORIZADA+SAIDA; CFOP venda opcional); filtro de produto
    /// por IdProduto (legado: codigo digitado); legado exibia c.credito do cliente (nao portado).
    /// </summary>
    public class KardexVendaService : IKardexVendaService
    {
        private const int MaxExport = 50000;
        private readonly IKardexVendaRepository _repo;

        public KardexVendaService(IKardexVendaRepository repo) => _repo = repo;

        private static void Validar(KardexVendaFiltroDto f)
        {
            if (f.DataInicio.HasValue && f.DataFim.HasValue && f.DataInicio.Value.Date > f.DataFim.Value.Date)
                throw new BadRequestException("Data inicial não pode ser maior que a data final.");
            var temFiltro = f.DataInicio.HasValue || f.DataFim.HasValue || f.IdCliente.HasValue || f.IdProduto.HasValue
                            || !string.IsNullOrWhiteSpace(f.CodProdutoCliente);
            if (!temFiltro)
                throw new BadRequestException("Escolha uma das formas de pesquisa (período, cliente, produto ou cód. produto do cliente).");
        }

        public async Task<KardexVendaDto> GetAsync(KardexVendaFiltroDto filtro, CancellationToken ct)
        {
            Validar(filtro);
            if (filtro.Page < 1) filtro.Page = 1;
            if (filtro.PageSize < 1) filtro.PageSize = 50;
            if (filtro.PageSize > 200) filtro.PageSize = 200;

            var (itens, totais) = await _repo.GetAsync(filtro, (filtro.Page - 1) * filtro.PageSize, filtro.PageSize, ct);
            return new KardexVendaDto
            {
                Page = filtro.Page,
                PageSize = filtro.PageSize,
                TotalItems = totais.QtdLinhas,
                Totais = totais,
                Items = itens
            };
        }

        public async Task<byte[]> ExportAsync(KardexVendaFiltroDto filtro, CancellationToken ct)
        {
            Validar(filtro);
            var (itens, totais) = await _repo.GetAsync(filtro, null, MaxExport + 1, ct);
            if (itens.Count > MaxExport)
                throw new BadRequestException($"Resultado maior que {MaxExport} linhas. Refine os filtros.");

            var colunas = new List<Coluna<KardexVendaItemDto>>
            {
                Coluna<KardexVendaItemDto>.Inteiro("NF", x => x.NumeroNota),
                Coluna<KardexVendaItemDto>.Data("Emissão", x => x.DataEmissao),
                Coluna<KardexVendaItemDto>.Inteiro("Cód. Cliente", x => x.IdCliente),
                Coluna<KardexVendaItemDto>.Texto("Cliente", x => x.Cliente),
                Coluna<KardexVendaItemDto>.Texto("Produto", x => x.CodigoProduto),
                Coluna<KardexVendaItemDto>.Texto("Descrição", x => x.Produto),
                Coluna<KardexVendaItemDto>.Texto("Cód. Prod. Cliente", x => x.CodProdutoCliente),
                Coluna<KardexVendaItemDto>.Decimal("Quantidade", x => x.Quantidade),
                Coluna<KardexVendaItemDto>.Decimal("Preço", x => x.PrecoUnitario),
                Coluna<KardexVendaItemDto>.Decimal("Total", x => x.ValorTotal),
                Coluna<KardexVendaItemDto>.Inteiro("Lote", x => x.IdLote),
                Coluna<KardexVendaItemDto>.Texto("Pedido Compra Cliente", x => x.PedidoCompraCliente),
                Coluna<KardexVendaItemDto>.Inteiro("Pedido Venda", x => x.IdPedidoVenda),
                Coluna<KardexVendaItemDto>.Inteiro("Item", x => x.ItemPedidoVenda),
                Coluna<KardexVendaItemDto>.Texto("Usuário Pedido", x => x.UsuarioPedido),
                Coluna<KardexVendaItemDto>.Data("Data Pedido", x => x.DataPedido.HasValue ? DateOnly.FromDateTime(x.DataPedido.Value) : null)
            };
            var tot = new object?[] { totais.QtdLinhas, null, null, "TOTAL", null, null, null, totais.Quantidade, null, totais.ValorTotal, null, null, null, null, null, null };
            return RelatorioExcel.Gerar("Kardex de Venda", colunas, itens, tot);
        }
    }
}
