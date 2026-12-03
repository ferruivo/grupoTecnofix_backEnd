namespace GrupoTecnofix_Api.Dtos.Retorno
{
    public class RetornoItemDto
    {
        public int IdRetornoItem { get; set; }
        public int? IdParcelaReceber { get; set; }
        public string? NossoNumero { get; set; }
        public string Ocorrencia { get; set; } = "";
        public decimal? ValorPago { get; set; }
        public decimal? Juros { get; set; }
        public decimal? Desconto { get; set; }
        public DateOnly? DataOcorrencia { get; set; }
        /// <summary>PROCESSADO | DIVERGENCIA | ERRO | IGNORADO</summary>
        public string Resultado { get; set; } = "";
        public string? Erro { get; set; }
    }

    public class RetornoListDto
    {
        public int IdRetorno { get; set; }
        public int IdContaBancaria { get; set; }
        public string? ContaDescricao { get; set; }
        public string? NomeArquivo { get; set; }
        public DateTime ProcessadoEm { get; set; }
        public int TotalItens { get; set; }
        public int TotalBaixados { get; set; }
        /// <summary>Itens com resultado DIVERGENCIA ou ERRO (exigem atenção).</summary>
        public int TotalDivergencias { get; set; }
    }

    /// <summary>Resumo + itens (resultado do processamento e detalhe).</summary>
    public class RetornoDetalheDto : RetornoListDto
    {
        public string HashArquivo { get; set; } = "";
        public int? IdUsuario { get; set; }
        public List<RetornoItemDto> Itens { get; set; } = new();
    }
}
