namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>
    /// Atraso de fornecedores. DataInicio/DataFim (data de entrada do lote) obrigatorios; Tolerancia em dias (&gt;= 1, padrao 1);
    /// IdFornecedor opcional na visao geral e obrigatorio na individual. Individual so vale no export
    /// (false = geral, true = individual).
    /// </summary>
    public class AtrasoFornecedorFiltroDto
    {
        public DateTime? DataInicio { get; set; }
        public DateTime? DataFim { get; set; }
        public int Tolerancia { get; set; } = 1;
        public int? IdFornecedor { get; set; }
        public bool Individual { get; set; }
    }

    /// <summary>Entrega (item do pedido de compra) com o 1o recebimento no periodo (uso interno repositorio -> servico).</summary>
    public class AtrasoFornecedorEntregaBrutaDto
    {
        public int IdFornecedor { get; set; }
        public string? Fornecedor { get; set; }
        public int IdPedidoCompra { get; set; }
        public int Item { get; set; }
        public DateOnly? Previsao { get; set; }
        public DateOnly Entregue { get; set; }
    }

    public class AtrasoFornecedorItemDto
    {
        public int IdFornecedor { get; set; }
        public string Fornecedor { get; set; } = "";
        public int IdPedidoCompra { get; set; }
        public int Item { get; set; }
        public DateOnly Previsao { get; set; }
        public DateOnly Entregue { get; set; }
        /// <summary>Entregue - Previsao em dias (negativo = antecipado).</summary>
        public int DiasAtraso { get; set; }
        public bool ForaPrazo { get; set; }
    }

    public class AtrasoFornecedorResumoDto
    {
        public int IdFornecedor { get; set; }
        public string Fornecedor { get; set; } = "";
        public int Total { get; set; }
        public int NoPrazo { get; set; }
        public int ForaPrazo { get; set; }
        /// <summary>% de entregas no prazo = NoPrazo / Total * 100 (campo "Media" do legado).</summary>
        public decimal PercNoPrazo { get; set; }
        public decimal MediaDiasAtraso { get; set; }
    }

    public class AtrasoFornecedorMesDto
    {
        public string Mes { get; set; } = "";     // MM/yyyy
        public string Rotulo { get; set; } = "";  // JAN/2026
        public int NoPrazo { get; set; }
        public int ForaPrazo { get; set; }
    }

    /// <summary>Analise geral: itens fora do prazo (dias &gt;= tolerancia) + resumo por fornecedor.</summary>
    public class AtrasoFornecedorGeralDto
    {
        public DateOnly DataInicio { get; set; }
        public DateOnly DataFim { get; set; }
        public int Tolerancia { get; set; }
        public int TotalEntregas { get; set; }
        public int TotalForaPrazo { get; set; }
        /// <summary>Entregas do periodo sem data prevista no item do pedido (nao entram nas contagens).</summary>
        public int SemPrevisao { get; set; }
        public List<AtrasoFornecedorItemDto> Itens { get; set; } = new();
        public List<AtrasoFornecedorResumoDto> Fornecedores { get; set; } = new();
    }

    /// <summary>Analise individual de um fornecedor: totais, grafico por mes e todas as entregas.</summary>
    public class AtrasoFornecedorIndividualDto
    {
        public DateOnly DataInicio { get; set; }
        public DateOnly DataFim { get; set; }
        public int Tolerancia { get; set; }
        public int IdFornecedor { get; set; }
        public string Fornecedor { get; set; } = "";
        public int Total { get; set; }
        public int NoPrazo { get; set; }
        public int ForaPrazo { get; set; }
        public decimal PercNoPrazo { get; set; }
        public decimal MediaDiasAtraso { get; set; }
        public int SemPrevisao { get; set; }
        public List<AtrasoFornecedorMesDto> Meses { get; set; } = new();
        public List<AtrasoFornecedorItemDto> Itens { get; set; } = new();
    }
}
