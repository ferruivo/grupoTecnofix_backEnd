namespace GrupoTecnofix_Api.Dtos.Estoque
{
    public class LiberarPendenteResponseDto
    {
        public int IdPedidoVenda { get; set; }
        public int Item { get; set; }
        public decimal Quantidade { get; set; }
        /// <summary>Total liberado do item (já liberado + esta liberação).</summary>
        public decimal Liberado { get; set; }
        public string Status { get; set; } = "L";
        public List<LiberarPendenteAlocacaoResponseDto> Alocacoes { get; set; } = new();
    }

    public class LiberarPendenteAlocacaoResponseDto
    {
        public int IdConsumolote { get; set; }
        public int IdLote { get; set; }
        public string NumeroLote { get; set; } = string.Empty;
        public decimal Quantidade { get; set; }
    }

    /// <summary>Etiqueta com saldo > 0 a reimprimir (quantidadeAtual = Qtd).</summary>
    public class EtiquetaReimpressaoDto
    {
        public int IdLote { get; set; }
        public int Etq { get; set; }
        public int QuantidadeAtual { get; set; }
        public string ProdutoCodigo { get; set; } = string.Empty;
        public string ProdutoDescricao { get; set; } = string.Empty;
        public string Prateleira { get; set; } = string.Empty;
        public string CodigoBarras { get; set; } = string.Empty;
    }

    public class EtiquetaLiberacaoInfoDto
    {
        public int IdLote { get; set; }
        public int Etq { get; set; }
        public int IdProduto { get; set; }
        public string ProdutoCodigo { get; set; } = string.Empty;
        public string ProdutoDescricao { get; set; } = string.Empty;
        public int IdPrateleira { get; set; }
        public string Prateleira { get; set; } = string.Empty;
        public int QuantidadeAlocada { get; set; }
        public int Reservado { get; set; }
        public int Saldo { get; set; }
        public string StatusLote { get; set; } = string.Empty;
        public string FornecedorNome { get; set; } = string.Empty;
    }

    public class EtiquetasPdfRequestDto
    {
        public List<EtiquetaRefDto>? Etiquetas { get; set; }
    }

    public class EtiquetaRefDto
    {
        public int IdLote { get; set; }
        public int Etq { get; set; }
    }
}
