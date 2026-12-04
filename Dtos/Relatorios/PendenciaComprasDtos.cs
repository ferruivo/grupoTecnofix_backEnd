namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>Filtros usados: IdFornecedor, DataInicio/DataFim (emissao do pedido de compra) e IdProduto. Demais sao ignorados.</summary>
    public class PendenciaComprasFiltroDto : RelatorioFiltroDto
    {
    }

    public class PendenciaComprasItemDto
    {
        public int IdPedidoCompra { get; set; }
        public int Item { get; set; }
        public DateOnly DataEmissao { get; set; }
        public int IdFornecedor { get; set; }
        public string Fornecedor { get; set; } = "";
        public int IdProduto { get; set; }
        public string CodigoProduto { get; set; } = "";
        public string Descricao { get; set; } = "";
        public decimal Quantidade { get; set; }
        public decimal Recebido { get; set; }
        public decimal AReceber { get; set; }
        public decimal PrecoUnitario { get; set; }
        public decimal ValorPendente { get; set; }
        public DateOnly? DataEntrega { get; set; }
        /// <summary>Responsavel = usuario que cadastrou o item do pedido (legado usu_inclusao).</summary>
        public string Responsavel { get; set; } = "";
    }

    public class PendenciaComprasTotaisDto
    {
        public int QtdItens { get; set; }
        public int QtdPedidos { get; set; }
        public int QtdFornecedores { get; set; }
        public decimal Quantidade { get; set; }
        public decimal Recebido { get; set; }
        public decimal AReceber { get; set; }
        public decimal ValorPendente { get; set; }
    }

    public class PendenciaComprasDto
    {
        public PendenciaComprasTotaisDto Totais { get; set; } = new();
        public List<PendenciaComprasItemDto> Itens { get; set; } = new();
    }
}
