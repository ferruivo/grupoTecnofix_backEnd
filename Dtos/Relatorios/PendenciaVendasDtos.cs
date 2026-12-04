namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>
    /// Filtros usados: DataInicio/DataFim (sobre a data do pedido de venda), IdCliente, IdVendedor (vendedor do pedido),
    /// IdProduto + Analitico/Ordem. IdFornecedor/IdGrupo sao ignorados.
    /// </summary>
    public class PendenciaVendasFiltroDto : RelatorioFiltroDto
    {
        /// <summary>false = sintetico (legado UPendenciadeVendas / Pendencia.rav); true = analitico (uImpPendenciaPedido / Pendencia_analitico.rav):
        /// acrescenta produto do cliente, prazos, preco, valor pendente e saldo de estoque.</summary>
        public bool Analitico { get; set; }

        /// <summary>"cliente" (padrao: cliente, data do pedido, codigo) ou "produto" (codigo do produto, cliente).</summary>
        public string? Ordem { get; set; }
    }

    public class PendenciaVendasItemDto
    {
        public int IdPedidoVenda { get; set; }
        public int Item { get; set; }
        public DateOnly DataPedido { get; set; }
        public int IdCliente { get; set; }
        public string Cliente { get; set; } = "";
        public int IdProduto { get; set; }
        public string CodigoProduto { get; set; } = "";
        public string Descricao { get; set; } = "";
        public decimal Quantidade { get; set; }
        /// <summary>Soma de Consumolote (alocado/faturado) do item do pedido.</summary>
        public decimal Entregue { get; set; }
        public decimal Restante { get; set; }

        // ---- somente analitico (nulos no sintetico)
        public string? ProdutoCliente { get; set; }
        public string? NumeroPedidoCliente { get; set; }
        public string? NossoPrazo { get; set; }
        public string? PrazoCliente { get; set; }
        public decimal? PrecoUnitario { get; set; }
        /// <summary>PrecoUnitario x Restante (legado: preco * (qtd - consumido)).</summary>
        public decimal? ValorPendente { get; set; }
        /// <summary>Saldo disponivel do produto (lotes status A/C: Quantidade - QtdUtilizada).</summary>
        public decimal? Estoque { get; set; }
    }

    public class PendenciaVendasTotaisDto
    {
        public int QtdItens { get; set; }
        public int QtdPedidos { get; set; }
        public int QtdClientes { get; set; }
        public decimal Quantidade { get; set; }
        public decimal Entregue { get; set; }
        public decimal Restante { get; set; }
        public decimal ValorPendente { get; set; }
    }

    public class PendenciaVendasDto
    {
        public bool Analitico { get; set; }
        public PendenciaVendasTotaisDto Totais { get; set; } = new();
        public List<PendenciaVendasItemDto> Itens { get; set; } = new();
    }
}
