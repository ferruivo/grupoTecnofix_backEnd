namespace GrupoTecnofix_Api.Dtos.NotaFiscal
{
    public class NotaFiscalPreviewResponseDto
    {
        public List<NotaFiscalPreviewItemResponseDto> Itens { get; set; } = new();

        public decimal ValorProdutos { get; set; }
        public decimal ValorDesconto { get; set; }
        public decimal ValorFrete { get; set; }
        public decimal ValorSeguro { get; set; }
        public decimal ValorDespesasAcessorias { get; set; }

        public decimal BaseIcms { get; set; }
        public decimal ValorIcms { get; set; }
        public decimal BaseIcmsSt { get; set; }
        public decimal ValorIcmsSt { get; set; }

        public decimal ValorIpi { get; set; }
        public decimal ValorPis { get; set; }
        public decimal ValorCofins { get; set; }

        public decimal BaseCbs { get; set; }
        public decimal ValorCbs { get; set; }
        public decimal BaseIbsUf { get; set; }
        public decimal ValorIbsUf { get; set; }
        public decimal BaseIbsMunicipio { get; set; }
        public decimal ValorIbsMunicipio { get; set; }
        public decimal ValorIs { get; set; }

        public decimal ValorNota { get; set; }

        // Soma do vICMSDeson (SUFRAMA). Ja deduzido em ValorNota (vNF = total - vICMSDeson).
        public decimal ValorDesoneracaoIcms { get; set; }

        // Destinatario SUFRAMA (mesmo flag do motor: Cliente.Suframa preenchido).
        public bool Suframa { get; set; }

        // Informa se IBS/CBS/IS foram somados em ValorNota (false em 2026).
        public bool IbsCbsCompoeTotal { get; set; }

        /// <summary>Nota de importação (itens com valores da planilha): vNF = Σ base do ICMS.</summary>
        public bool Importacao { get; set; }
        public decimal ValorImportacao { get; set; }

        public List<string> Alertas { get; set; } = new();

        // Avisos do motor de tributação (parâmetros ausentes, regras a confirmar etc.).
        public List<string> Avisos { get; set; } = new();

        // SIMPLES | PRESUMIDO | REAL (regime efetivamente aplicado).
        public string? RegimeTributario { get; set; }
    }

    public class NotaFiscalPreviewItemResponseDto
    {
        public int Item { get; set; }

        public string OrigemItem { get; set; } = string.Empty;

        public int IdProduto { get; set; }
        public string? CodigoProduto { get; set; }
        public string? DescricaoProduto { get; set; }
        public string? Ncm { get; set; }
        public string? Cfop { get; set; }

        public decimal Quantidade { get; set; }
        public decimal PrecoUnitario { get; set; }

        public decimal PercentualIcms { get; set; }
        public decimal PercentualIpi { get; set; }

        public decimal ValorProduto { get; set; }
        public decimal ValorDesconto { get; set; }
        public decimal ValorTotal { get; set; }

        // Frete/seguro/despesas do item já com o rateio do cabeçalho.
        public decimal ValorFrete { get; set; }
        public decimal ValorSeguro { get; set; }
        public decimal ValorOutrasDespesas { get; set; }

        // vICMSDeson (Suframa). Sem coluna no Model: também vai em Observacao do tributo ICMS.
        public decimal ValorDesoneracaoIcms { get; set; }

        public List<NotaFiscalPreviewTributoDto> Tributos { get; set; } = new();
    }

    public class NotaFiscalPreviewTributoDto
    {
        public string TipoTributo { get; set; } = string.Empty;
        public string? Cst { get; set; }
        public string? Csosn { get; set; }
        public string? CClassTrib { get; set; }
        public string? CodigoBeneficioFiscal { get; set; }
        public string? Observacao { get; set; }

        public decimal BaseCalculo { get; set; }
        public decimal Aliquota { get; set; }
        public decimal Valor { get; set; }
    }
}
