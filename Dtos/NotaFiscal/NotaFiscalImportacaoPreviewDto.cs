namespace GrupoTecnofix_Api.Dtos.NotaFiscal
{
    /// <summary>Resultado da leitura da planilha de importação (POST /notas-fiscais/importar-itens-preview).</summary>
    public class NotaFiscalImportacaoPreviewDto
    {
        public List<NotaFiscalItemCreateDto> ItensValidos { get; set; } = new();
        public List<NotaFiscalImportacaoErroDto> Erros { get; set; } = new();
        public NotaFiscalImportacaoResumoDto Resumo { get; set; } = new();
    }

    public class NotaFiscalImportacaoErroDto
    {
        public int Linha { get; set; }
        public string Mensagem { get; set; } = string.Empty;
    }

    /// <summary>Totais da planilha para o cabeçalho da nota (como o leitor legado gravava).</summary>
    public class NotaFiscalImportacaoResumoDto
    {
        public List<string> NumerosDi { get; set; } = new();
        public decimal PesoBruto { get; set; }
        public decimal PesoLiquido { get; set; }
        public decimal ValorFrete { get; set; }
        public decimal ValorSeguro { get; set; }
        public decimal ValorProdutos { get; set; }
        public decimal ValorIpi { get; set; }
        public decimal BaseIcms { get; set; }
        public decimal ValorIcms { get; set; }
        /// <summary>vNF da nota de importação (Σ base do ICMS, como o legado).</summary>
        public decimal ValorNota { get; set; }
    }
}
