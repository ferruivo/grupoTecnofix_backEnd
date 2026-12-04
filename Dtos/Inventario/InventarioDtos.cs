namespace GrupoTecnofix_Api.Dtos.Inventario
{
    public class InventarioFiltro
    {
        public string? Status { get; set; }
        public DateTime? DataIni { get; set; }
        public DateTime? DataFim { get; set; }
        /// <summary>Numero do inventario.</summary>
        public string? Search { get; set; }
    }

    /// <summary>Abertura: ao menos um filtro (produto, lote ou prateleira) e obrigatorio.</summary>
    public class InventarioCreateDto
    {
        public int? IdProduto { get; set; }
        public int? IdLote { get; set; }
        /// <summary>Descricao da prateleira (ALOCACAO_MATERIAL.ID_PRATELEIRA).</summary>
        public string? Prateleira { get; set; }
        public string? Observacao { get; set; }
    }

    public class InventarioContagemItemDto
    {
        public int IdInventarioItem { get; set; }
        /// <summary>null = limpa a contagem (item volta a "nao contado").</summary>
        public decimal? SaldoContado { get; set; }
    }

    public class InventarioContagemDto
    {
        public List<InventarioContagemItemDto> Itens { get; set; } = new();
    }

    public class InventarioAbandonarDto
    {
        public string? Motivo { get; set; }
    }

    public class InventarioListDto
    {
        public int IdInventario { get; set; }
        public DateTime DataAbertura { get; set; }
        public string? UsuarioAbertura { get; set; }
        public string Status { get; set; } = "";
        public string? Observacao { get; set; }
        public int QtdItens { get; set; }
        public int QtdContados { get; set; }
        public int QtdDivergentes { get; set; }
        public DateTime? DataFechamento { get; set; }
    }

    public class InventarioItemDto
    {
        public int IdInventarioItem { get; set; }
        public int IdLote { get; set; }
        public int IdProduto { get; set; }
        public string? CodigoProduto { get; set; }
        public string? DescricaoProduto { get; set; }
        public DateOnly? DataEntrada { get; set; }
        public string? Fornecedor { get; set; }
        public string? Prateleiras { get; set; }
        public decimal SaldoSistema { get; set; }
        public decimal? SaldoContado { get; set; }
        public decimal? Diferenca { get; set; }
        /// <summary>Saldo atual do lote (ao vivo, so enquanto ABERTO). Diferente de SaldoSistema = houve movimentacao desde a abertura.</summary>
        public decimal? SaldoAtual { get; set; }
        public decimal? AjusteAplicado { get; set; }
        public decimal? QuantidadeLoteAnterior { get; set; }
        public decimal? QuantidadeLoteNova { get; set; }
    }

    public class InventarioDto
    {
        public int IdInventario { get; set; }
        public DateTime DataAbertura { get; set; }
        public int? IdUsuarioAbertura { get; set; }
        public string? UsuarioAbertura { get; set; }
        public string Status { get; set; } = "";
        public string? Observacao { get; set; }
        public int? FiltroIdProduto { get; set; }
        public int? FiltroIdLote { get; set; }
        public string? FiltroPrateleira { get; set; }
        public DateTime? DataFechamento { get; set; }
        public string? UsuarioFechamento { get; set; }
        public List<InventarioItemDto> Itens { get; set; } = new();
    }

    public class InventarioConfirmarResultDto
    {
        public int IdInventario { get; set; }
        public int ItensAjustados { get; set; }
        public int ItensSemDiferenca { get; set; }
        public int ItensNaoContados { get; set; }
    }

    /// <summary>Linha do Excel de divergencias (somente tipos simples).</summary>
    public class InventarioExcelDto
    {
        public int Inventario { get; set; }
        public string Status { get; set; } = "";
        public int Lote { get; set; }
        public string? Produto { get; set; }
        public string? Descricao { get; set; }
        public string? Fornecedor { get; set; }
        public string? Prateleiras { get; set; }
        public decimal SaldoSistema { get; set; }
        public decimal? SaldoContado { get; set; }
        public decimal? Diferenca { get; set; }
        public decimal? AjusteAplicado { get; set; }
    }
}
