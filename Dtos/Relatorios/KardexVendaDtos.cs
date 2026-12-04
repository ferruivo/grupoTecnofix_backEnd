namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>
    /// Filtros usados: DataInicio/DataFim (emissao da NF), IdCliente, IdProduto, CodProdutoCliente.
    /// Legado (UKardex) exige ao menos um filtro; mantido (BadRequest). Paginado (PageSize max 200).
    /// </summary>
    public class KardexVendaFiltroDto : RelatorioFiltroDto
    {
        /// <summary>Codigo do produto no cliente (ipedidovenda.prodcli) - igualdade exata, como no legado.</summary>
        public string? CodProdutoCliente { get; set; }
        /// <summary>true = so NF com CFOP venda = 'S'. Legado do Kardex NAO filtrava (default false).</summary>
        public bool SomenteVendas { get; set; }
        /// <summary>"data" (emissao, produto) = padrao | "produto" (produto, emissao).</summary>
        public string? OrdenarPor { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }

    public class KardexVendaItemDto
    {
        public long IdNotaFiscalItem { get; set; }
        public long NumeroNota { get; set; }
        public int Serie { get; set; }
        public DateOnly DataEmissao { get; set; }
        public int? IdCliente { get; set; }
        public string Cliente { get; set; } = "";
        public string CodigoProduto { get; set; } = "";
        public string Produto { get; set; } = "";
        public decimal Quantidade { get; set; }
        public decimal PrecoUnitario { get; set; }
        public decimal ValorTotal { get; set; }
        /// <summary>Lote consumido (consumolote.idlote); nulo se o item nao veio de consumo de lote.</summary>
        public int? IdLote { get; set; }
        /// <summary>Codigo do produto no cliente (ipedidovenda.prodcli).</summary>
        public string? CodProdutoCliente { get; set; }
        /// <summary>Numero do pedido de compra DO CLIENTE (legado ipedidovenda.pedidocompra), nao o PC interno.</summary>
        public string? PedidoCompraCliente { get; set; }
        public string? ItemPedidoCliente { get; set; }
        public int? IdPedidoVenda { get; set; }
        public int? ItemPedidoVenda { get; set; }
        /// <summary>Usuario que emitiu o pedido de venda (legado pd.usu_emissao).</summary>
        public string? UsuarioPedido { get; set; }
        /// <summary>Data do pedido de venda (legado pd.emissao).</summary>
        public DateTime? DataPedido { get; set; }
    }

    public class KardexVendaTotaisDto
    {
        public int QtdLinhas { get; set; }
        public decimal Quantidade { get; set; }
        public decimal ValorTotal { get; set; }
    }

    public class KardexVendaDto
    {
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalItems { get; set; }
        public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalItems / PageSize);
        /// <summary>Totais sobre TODO o filtro (nao so a pagina).</summary>
        public KardexVendaTotaisDto Totais { get; set; } = new();
        public List<KardexVendaItemDto> Items { get; set; } = new();
    }
}
