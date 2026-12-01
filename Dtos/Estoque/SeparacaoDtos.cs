namespace GrupoTecnofix_Api.Dtos.Estoque
{
    public class SeparacaoItemDto
    {
        public int IdConsumolote { get; set; }
        public int IdPedidoVenda { get; set; }
        public int Item { get; set; }
        public int IdLote { get; set; }
        public int IdProduto { get; set; }
        public string ProdutoCodigo { get; set; } = string.Empty;
        public string ProdutoDescricao { get; set; } = string.Empty;
        public decimal Quantidade { get; set; }
        public string FornecedorNome { get; set; } = string.Empty;
        public string Localizacao { get; set; } = string.Empty;
        /// <summary>Preenchido apenas em /separacao/realizadas.</summary>
        public List<SeparacaoEtiquetaQtdDto>? Etiquetas { get; set; }
    }

    public class SeparacaoItensResponseDto
    {
        public List<SeparacaoItemDto> Items { get; set; } = new();
    }

    public class SeparacaoEtiquetaQtdDto
    {
        public int Etq { get; set; }
        public decimal Quantidade { get; set; }
    }

    public class SeparacaoConfirmarRequestDto
    {
        public List<SeparacaoLinhaDto> Linhas { get; set; } = new();
    }

    public class SeparacaoLinhaDto
    {
        public int IdConsumolote { get; set; }
        public List<SeparacaoEtiquetaQtdDto> Etiquetas { get; set; } = new();
    }

    public class SeparacaoConfirmarResponseDto
    {
        public List<int> Separadas { get; set; } = new();
        public List<EtiquetaReimpressaoDto> EtiquetasParaReimprimir { get; set; } = new();
    }

    public class SeparacaoEstornarRequestDto
    {
        public int IdConsumolote { get; set; }
    }

    public class SeparacaoEstornarResponseDto
    {
        public int IdConsumolote { get; set; }
        public string Status { get; set; } = "L";
        public List<EtiquetaReimpressaoDto> EtiquetasParaReimprimir { get; set; } = new();
    }
}
