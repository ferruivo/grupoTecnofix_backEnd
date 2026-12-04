namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>
    /// Markup por periodo (legado UMarkup): DataInicio e DataFim obrigatorios; IdVendedor = vendedor interno do cliente.
    /// Regra do custo (legado): item da NF -> Consumolote (IdConsumo) -> Lote -> item do pedido de compra do lote
    /// (Lote.PedidoCompra + ItemPedidoCompra); custo unitario = PedidosCompraIten.PrecoUnitario.
    /// Itens sem essa cadeia NAO entram nos totais/indice e vao para <see cref="MarkupDto.SemCusto"/>.
    /// </summary>
    public class MarkupFiltroDto : RelatorioFiltroDto { }

    /// <summary>Markup anual (legado UMarkupAnual): Ano obrigatorio; IdVendedor opcional (extensao).</summary>
    public class MarkupAnualFiltroDto
    {
        public int Ano { get; set; }
        public int? IdVendedor { get; set; }
    }

    public class MarkupItemDto
    {
        public long IdNotaFiscal { get; set; }
        public long NumeroNota { get; set; }
        public DateOnly Emissao { get; set; }
        public int Item { get; set; }
        public int IdCliente { get; set; }
        public string Cliente { get; set; } = "";
        public string Produto { get; set; } = "";
        public string Descricao { get; set; } = "";
        public decimal Quantidade { get; set; }
        public decimal VendaUnitario { get; set; }
        public decimal Ipi { get; set; }
        /// <summary>preco*qtd*(1+ipi/100).</summary>
        public decimal TotalVenda { get; set; }
        /// <summary>Nulo quando nao ha cadeia de custo.</summary>
        public decimal? CustoUnitario { get; set; }
        public decimal? TotalCusto { get; set; }
        public decimal? Indice { get; set; }
        public int IdVendedor { get; set; }
        public string Vendedor { get; set; } = "";
    }

    public class MarkupTotaisDto
    {
        /// <summary>Itens com custo (entram no indice).</summary>
        public int QtdItens { get; set; }
        public decimal TotalVenda { get; set; }
        public decimal TotalCusto { get; set; }
        /// <summary>TotalVenda / TotalCusto (0 se custo = 0).</summary>
        public decimal Indice { get; set; }
    }

    public class MarkupSemCustoDto
    {
        public int Qtd { get; set; }
        public decimal TotalVenda { get; set; }
        public List<MarkupItemDto> Itens { get; set; } = new();
    }

    public class MarkupDto
    {
        public List<MarkupItemDto> Itens { get; set; } = new();
        public MarkupTotaisDto Totais { get; set; } = new();
        public MarkupSemCustoDto SemCusto { get; set; } = new();
    }

    public class MarkupMesDto
    {
        public int Mes { get; set; }
        public int QtdItens { get; set; }
        public decimal TotalVenda { get; set; }
        public decimal TotalCusto { get; set; }
        public decimal Indice { get; set; }
        public int QtdSemCusto { get; set; }
        public decimal VendaSemCusto { get; set; }
    }

    public class MarkupAnualDto
    {
        public int Ano { get; set; }
        public List<MarkupMesDto> Meses { get; set; } = new();
        public MarkupTotaisDto Totais { get; set; } = new();
        public MarkupSemCustoDto SemCusto { get; set; } = new();
    }
}
