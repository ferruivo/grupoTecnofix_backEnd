using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    /// <summary>
    /// Movimentacao de Estoque (legado UMovEstoque / tabela mov_estoque), derivada de lotes, consumos de lote e NFs de devolucao.
    /// Periodo obrigatorio; paginado (PageSize max 200); export limitado a 50.000 linhas (BadRequest acima).
    /// Divergencias: legado listava ate 2000 linhas por codigo/descricao do produto, com qtd anterior/atualizada e obs gravadas;
    /// aqui o produto e filtrado por IdProduto e o saldo e recalculado (so para um produto). Ver MovimentacaoEstoqueRepository.
    /// </summary>
    public class MovimentacaoEstoqueService : IMovimentacaoEstoqueService
    {
        private const int MaxExport = 50000;
        private readonly IMovimentacaoEstoqueRepository _repo;

        public MovimentacaoEstoqueService(IMovimentacaoEstoqueRepository repo) => _repo = repo;

        private static void Validar(MovimentacaoEstoqueFiltroDto f)
        {
            if (!f.DataInicio.HasValue || !f.DataFim.HasValue)
                throw new BadRequestException("Informe o período (data inicial e final).");
            if (f.DataInicio.Value.Date > f.DataFim.Value.Date)
                throw new BadRequestException("Data inicial não pode ser maior que a data final.");
            if (!string.IsNullOrWhiteSpace(f.Tipo)
                && !MovimentacaoEstoqueTipos.Todos.Contains(f.Tipo.Trim(), StringComparer.OrdinalIgnoreCase))
                throw new BadRequestException("Tipo inválido. Use ENTRADA, SAIDA ou DEVOLUCAO.");
        }

        public async Task<MovimentacaoEstoqueDto> GetAsync(MovimentacaoEstoqueFiltroDto filtro, CancellationToken ct)
        {
            Validar(filtro);
            if (filtro.Page < 1) filtro.Page = 1;
            if (filtro.PageSize < 1) filtro.PageSize = 50;
            if (filtro.PageSize > 200) filtro.PageSize = 200;

            var (itens, totais) = await _repo.GetAsync(filtro, (filtro.Page - 1) * filtro.PageSize, filtro.PageSize, ct);
            return new MovimentacaoEstoqueDto
            {
                Page = filtro.Page,
                PageSize = filtro.PageSize,
                TotalItems = totais.QtdLinhas,
                Totais = totais,
                Items = itens
            };
        }

        public async Task<byte[]> ExportAsync(MovimentacaoEstoqueFiltroDto filtro, CancellationToken ct)
        {
            Validar(filtro);
            var (itens, totais) = await _repo.GetAsync(filtro, null, MaxExport + 1, ct);
            if (itens.Count > MaxExport)
                throw new BadRequestException($"Resultado maior que {MaxExport} linhas. Refine os filtros.");

            var colunas = new List<Coluna<MovimentacaoEstoqueItemDto>>
            {
                Coluna<MovimentacaoEstoqueItemDto>.Data("Data", x => x.Data),
                Coluna<MovimentacaoEstoqueItemDto>.Texto("Tipo", x => x.Tipo),
                Coluna<MovimentacaoEstoqueItemDto>.Texto("Produto", x => x.CodigoProduto),
                Coluna<MovimentacaoEstoqueItemDto>.Texto("Descrição", x => x.Produto),
                Coluna<MovimentacaoEstoqueItemDto>.Inteiro("Lote", x => x.IdLote),
                Coluna<MovimentacaoEstoqueItemDto>.Decimal("Quantidade", x => x.Quantidade),
                Coluna<MovimentacaoEstoqueItemDto>.Decimal("Saldo", x => x.Saldo),
                Coluna<MovimentacaoEstoqueItemDto>.Texto("Origem", x => x.Origem),
                Coluna<MovimentacaoEstoqueItemDto>.Inteiro("NF", x => x.NumeroNota),
                Coluna<MovimentacaoEstoqueItemDto>.Inteiro("Pedido Compra", x => x.IdPedidoCompra),
                Coluna<MovimentacaoEstoqueItemDto>.Inteiro("Pedido Venda", x => x.IdPedidoVenda),
                Coluna<MovimentacaoEstoqueItemDto>.Inteiro("Item", x => x.ItemPedido),
                Coluna<MovimentacaoEstoqueItemDto>.Texto("Situação", x => x.Situacao),
                Coluna<MovimentacaoEstoqueItemDto>.Texto("Usuário", x => x.Usuario)
            };
            var tot = new object?[] { null, "TOTAL", null, "Entradas / Saídas / Líquido", null, totais.Liquido, null, null, null, null, null, null, null, null };
            return RelatorioExcel.Gerar("Movimentação de Estoque", colunas, itens, tot);
        }
    }
}
