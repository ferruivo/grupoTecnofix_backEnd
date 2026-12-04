namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>
    /// Estatistica de prazo de entrega. DataInicio/DataFim obrigatorios (max 24 meses), IdCliente opcional,
    /// Meta = % maximo tolerado de itens entregues com atraso (padrao 0). Detalhe so vale no export:
    /// false = resumo mensal, true = lista de itens atrasados.
    /// </summary>
    public class PrazoEntregaFiltroDto
    {
        public DateTime? DataInicio { get; set; }
        public DateTime? DataFim { get; set; }
        public int? IdCliente { get; set; }
        public decimal Meta { get; set; }
        public bool Detalhe { get; set; }
    }

    /// <summary>Item de NF de venda com o prazo prometido do item do pedido (uso interno repositorio -> servico).</summary>
    public class PrazoEntregaItemBrutoDto
    {
        public long NumeroNota { get; set; }
        public DateOnly Emissao { get; set; }
        public int IdCliente { get; set; }
        public string? Cliente { get; set; }
        public string? CodigoProduto { get; set; }
        public string? DescricaoProduto { get; set; }
        public int? IdPedidoVenda { get; set; }
        public string? NossoPrazo { get; set; }
    }

    public class PrazoEntregaMesDto
    {
        public string Mes { get; set; } = "";       // "MM/yyyy"
        public string Rotulo { get; set; } = "";    // "JAN/2026"
        public int Fornecidos { get; set; }
        public int Atrasados { get; set; }
        /// <summary>Itens fornecidos sem prazo interpretavel (sem pedido vinculado ou prazo vazio/texto livre).</summary>
        public int SemPrazo { get; set; }
        /// <summary>% de itens atrasados sobre os fornecidos (mesma formula do legado).</summary>
        public decimal Indice { get; set; }
        public decimal Meta { get; set; }
        public bool AtingiuMeta { get; set; }
    }

    public class PrazoEntregaDetalheDto
    {
        public string? Codigo { get; set; }
        public string? Descricao { get; set; }
        public long NumeroNota { get; set; }
        public int? IdPedidoVenda { get; set; }
        public int IdCliente { get; set; }
        public string? Cliente { get; set; }
        public DateOnly Emissao { get; set; }
        public DateOnly NossoPrazo { get; set; }
        /// <summary>Dias de atraso = emissao - nosso prazo (sempre &gt; 0 no detalhe).</summary>
        public int Dias { get; set; }
    }

    public class PrazoEntregaDto
    {
        public DateOnly DataInicio { get; set; }
        public DateOnly DataFim { get; set; }
        public int? IdCliente { get; set; }
        public string Cliente { get; set; } = "Todos os clientes";
        public decimal Meta { get; set; }
        public int TotalFornecidos { get; set; }
        public int TotalAtrasados { get; set; }
        public int TotalSemPrazo { get; set; }
        public decimal IndiceGeral { get; set; }
        public bool AtingiuMeta { get; set; }
        public List<PrazoEntregaMesDto> Meses { get; set; } = new();
        public List<PrazoEntregaDetalheDto> Detalhe { get; set; } = new();
    }
}
