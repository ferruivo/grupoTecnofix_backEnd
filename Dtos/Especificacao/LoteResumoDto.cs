namespace GrupoTecnofix_Api.Dtos.Especificacao
{
    public class LoteResumoDto
    {
        public int IdLote { get; set; }
        public int IdProduto { get; set; }
        public string? ProdutoCodigo { get; set; }
        public string? ProdutoDescricao { get; set; }
        public int IdPedidoCompra { get; set; }
        public DateOnly Data { get; set; }
        public string? Nf { get; set; }
        public string? Certificado { get; set; }
        public decimal QuantidadeRecebida { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Situacao { get; set; } = string.Empty;
        public bool InspecaoConcluida { get; set; }
        public bool Editavel { get; set; }
    }
}
