namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>
    /// Filtros de Estoque Valorizado / Lotes por Grupo. Grupo = 2o segmento do codigo (Substring(Codigo,3,3)); opcional.
    /// Saldo = soma de (Lote.Quantidade - Lote.QtdUtilizada) dos lotes com Status A ou C (disponiveis) e saldo &gt; 0.
    /// Custo unitario do lote = PedidosCompraIten.PrecoUnitario do item do pedido de compra do lote
    /// (Lote.PedidoCompra + Lote.ItemPedidoCompra). Lotes sem esse item vao para <see cref="EstoqueValorizadoDto.SemCusto"/>
    /// e NAO entram nos valores/totais.
    /// </summary>
    public class EstoqueValorizadoFiltroDto
    {
        public string? Grupo { get; set; }
        public int? IdProduto { get; set; }
    }

    public class EstoqueValorizadoItemDto
    {
        public int IdProduto { get; set; }
        public string Codigo { get; set; } = "";
        public string Descricao { get; set; } = "";
        public string Grupo { get; set; } = "";
        public int QtdLotes { get; set; }
        /// <summary>Saldo total do produto (com e sem custo).</summary>
        public decimal Saldo { get; set; }
        /// <summary>Parte do saldo cujos lotes tem custo (base do valor).</summary>
        public decimal SaldoComCusto { get; set; }
        /// <summary>Valor / SaldoComCusto (custo medio ponderado dos lotes com custo).</summary>
        public decimal CustoMedio { get; set; }
        public decimal Valor { get; set; }
        /// <summary>Saldo dos lotes sem custo (fora do valor).</summary>
        public decimal SaldoSemCusto { get; set; }
    }

    public class EstoqueValorizadoSemCustoLoteDto
    {
        public int IdLote { get; set; }
        public int IdProduto { get; set; }
        public string Codigo { get; set; } = "";
        public string Descricao { get; set; } = "";
        public int PedidoCompra { get; set; }
        public int ItemPedidoCompra { get; set; }
        public decimal Saldo { get; set; }
    }

    public class EstoqueValorizadoTotaisDto
    {
        public int QtdProdutos { get; set; }
        public int QtdLotes { get; set; }
        public decimal Saldo { get; set; }
        public decimal SaldoComCusto { get; set; }
        public decimal Valor { get; set; }
    }

    public class EstoqueValorizadoSemCustoDto
    {
        public int QtdLotes { get; set; }
        public decimal Saldo { get; set; }
        public List<EstoqueValorizadoSemCustoLoteDto> Itens { get; set; } = new();
    }

    public class EstoqueValorizadoDto
    {
        public List<EstoqueValorizadoItemDto> Itens { get; set; } = new();
        public EstoqueValorizadoTotaisDto Totais { get; set; } = new();
        public EstoqueValorizadoSemCustoDto SemCusto { get; set; } = new();
    }

    /// <summary>Linha interna (repositorio): um lote com saldo.</summary>
    public class LoteSaldoLinhaDto
    {
        public int IdLote { get; set; }
        public int IdProduto { get; set; }
        public string Codigo { get; set; } = "";
        public string Descricao { get; set; } = "";
        public string Status { get; set; } = "";
        public DateOnly DataEntrada { get; set; }
        public int PedidoCompra { get; set; }
        public int ItemPedidoCompra { get; set; }
        public decimal Saldo { get; set; }
        /// <summary>Nulo = lote sem item de pedido de compra correspondente.</summary>
        public decimal? CustoUnitario { get; set; }
    }

    public class LoteGrupoItemDto
    {
        public string Grupo { get; set; } = "";
        public string Codigo { get; set; } = "";
        public string Descricao { get; set; } = "";
        public int IdLote { get; set; }
        public string Status { get; set; } = "";
        public DateOnly DataEntrada { get; set; }
        public int PedidoCompra { get; set; }
        public decimal Saldo { get; set; }
    }

    public class LotesPorGrupoDto
    {
        public List<LoteGrupoItemDto> Itens { get; set; } = new();
        public int QtdLotes { get; set; }
        public decimal SaldoTotal { get; set; }
    }
}
