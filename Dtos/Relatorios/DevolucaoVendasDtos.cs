namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>Filtros usados: DataInicio, DataFim (emissao da NF de devolucao) e IdCliente. Demais sao ignorados.</summary>
    public class DevolucaoVendasFiltroDto : RelatorioFiltroDto
    {
    }

    public class DevolucaoVendasItemDto
    {
        public long IdNotaFiscal { get; set; }
        public long NumeroNota { get; set; }
        public int Serie { get; set; }
        public DateOnly DataEmissao { get; set; }
        public int? IdCliente { get; set; }
        public string Cliente { get; set; } = "";
        public string Cfop { get; set; } = "";
        /// <summary>NF(s) de venda original(is) referenciada(s) (NotaFiscalReferencia -> chave de acesso), separadas por ", ".</summary>
        public string NfOrigem { get; set; } = "";
        public decimal ValorProdutos { get; set; }
        public decimal ValorIcms { get; set; }
        public decimal ValorIpi { get; set; }
        /// <summary>Total devolvido (legado total_devolvido) = valor total da NF de devolucao.</summary>
        public decimal ValorNota { get; set; }
    }

    public class DevolucaoVendasTotaisDto
    {
        public int QtdNotas { get; set; }
        public int QtdClientes { get; set; }
        public decimal ValorProdutos { get; set; }
        public decimal ValorIcms { get; set; }
        public decimal ValorIpi { get; set; }
        public decimal ValorNota { get; set; }
    }

    public class DevolucaoVendasDto
    {
        public DevolucaoVendasTotaisDto Totais { get; set; } = new();
        public List<DevolucaoVendasItemDto> Itens { get; set; } = new();
    }
}
