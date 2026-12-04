namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>Filtros usados: DataInicio, DataFim (emissao da NF de devolucao) e IdFornecedor. Demais sao ignorados.</summary>
    public class DevolucaoComprasFiltroDto : RelatorioFiltroDto
    {
    }

    public class DevolucaoComprasItemDto
    {
        public long IdNotaFiscal { get; set; }
        public long NumeroNota { get; set; }
        public int Serie { get; set; }
        public DateOnly DataEmissao { get; set; }
        public int? IdFornecedor { get; set; }
        public string Fornecedor { get; set; } = "";
        public string Cfop { get; set; } = "";
        /// <summary>NF(s) de entrada original(is) referenciada(s) (chave de acesso -> NF emitida/recebida), separadas por ", ".</summary>
        public string NfOrigem { get; set; } = "";
        public decimal ValorProdutos { get; set; }
        public decimal ValorIcms { get; set; }
        public decimal ValorIpi { get; set; }
        public decimal ValorNota { get; set; }
    }

    public class DevolucaoComprasTotaisDto
    {
        public int QtdNotas { get; set; }
        public int QtdFornecedores { get; set; }
        public decimal ValorProdutos { get; set; }
        public decimal ValorIcms { get; set; }
        public decimal ValorIpi { get; set; }
        public decimal ValorNota { get; set; }
    }

    public class DevolucaoComprasDto
    {
        public DevolucaoComprasTotaisDto Totais { get; set; } = new();
        public List<DevolucaoComprasItemDto> Itens { get; set; } = new();
    }
}
