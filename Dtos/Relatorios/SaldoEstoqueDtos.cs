namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>Filtros do Saldo de Estoque: IdProduto, Grupo (SUBSTRING(codigo,4,3), como em ItensGrupo), Busca (codigo/descricao) e SomenteComMovimento.</summary>
    public class SaldoEstoqueFiltroDto
    {
        public int? IdProduto { get; set; }
        public string? Grupo { get; set; }
        public string? Busca { get; set; }
        /// <summary>true (padrao) = oculta produtos sem nenhuma quantidade (disponivel, inspecao, reservado e a receber zerados).</summary>
        public bool SomenteComMovimento { get; set; } = true;
    }

    public class SaldoEstoqueItemDto
    {
        public int IdProduto { get; set; }
        public string Codigo { get; set; } = "";
        public string Descricao { get; set; } = "";
        public string Unidade { get; set; } = "";
        public string Grupo { get; set; } = "";
        public int? Minimo { get; set; }
        /// <summary>Saldo dos lotes com status A/C (Quantidade - QtdUtilizada).</summary>
        public decimal Disponivel { get; set; }
        /// <summary>Saldo dos lotes com status I (aguardando inspecao).</summary>
        public decimal EmInspecao { get; set; }
        /// <summary>Quantidade de itens de pedido de venda ainda nao consumida (lote liberado).</summary>
        public decimal Reservado { get; set; }
        /// <summary>Itens de pedido de compra: quantidade - soma dos lotes recebidos (somente saldo positivo).</summary>
        public decimal AReceber { get; set; }
        /// <summary>Disponivel - Reservado (pode ser negativo = vendido sem estoque).</summary>
        public decimal SaldoLivre { get; set; }
    }

    public class SaldoEstoqueTotaisDto
    {
        public int QtdProdutos { get; set; }
        public decimal Disponivel { get; set; }
        public decimal EmInspecao { get; set; }
        public decimal Reservado { get; set; }
        public decimal AReceber { get; set; }
        public int ProdutosAbaixoMinimo { get; set; }
        public int ProdutosSemEstoque { get; set; }
    }

    public class SaldoEstoqueDto
    {
        public SaldoEstoqueTotaisDto Totais { get; set; } = new();
        public List<SaldoEstoqueItemDto> Itens { get; set; } = new();
    }

    // ---- Consulta de Lote ----
    /// <summary>Filtros: IdProduto, Grupo, IdFornecedor, IdLote, Status (I/A/C/R...), DataInicio/DataFim (data de entrada), SomenteComSaldo.</summary>
    public class ConsultaLoteFiltroDto
    {
        public int? IdLote { get; set; }
        public int? IdProduto { get; set; }
        public string? Grupo { get; set; }
        public int? IdFornecedor { get; set; }
        public string? Status { get; set; }
        public DateTime? DataInicio { get; set; }
        public DateTime? DataFim { get; set; }
        public bool SomenteComSaldo { get; set; }
    }

    public class ConsultaLoteItemDto
    {
        public int IdLote { get; set; }
        public DateOnly DataEntrada { get; set; }
        public int IdProduto { get; set; }
        public string Codigo { get; set; } = "";
        public string Descricao { get; set; } = "";
        public int? IdFornecedor { get; set; }
        public string Fornecedor { get; set; } = "";
        public int PedidoCompra { get; set; }
        public int NfCompra { get; set; }
        public string? Certificado { get; set; }
        public string Status { get; set; } = "";
        public string StatusDescricao { get; set; } = "";
        public decimal Quantidade { get; set; }
        public decimal Utilizada { get; set; }
        public decimal Saldo { get; set; }
        /// <summary>Prateleiras com material alocado do lote (AlocacaoMaterial.Qtd &gt; 0), ex.: "A-01 (10); B-02 (5)".</summary>
        public string Prateleiras { get; set; } = "";
        public int QtdInspecoes { get; set; }
    }

    public class ConsultaLoteTotaisDto
    {
        public int QtdLotes { get; set; }
        public decimal Quantidade { get; set; }
        public decimal Utilizada { get; set; }
        public decimal Saldo { get; set; }
    }

    public class ConsultaLoteDto
    {
        public ConsultaLoteTotaisDto Totais { get; set; } = new();
        public List<ConsultaLoteItemDto> Itens { get; set; } = new();
    }
}
