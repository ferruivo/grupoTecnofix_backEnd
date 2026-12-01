namespace GrupoTecnofix_Api.Dtos.Produto
{
    public class PrecoCompraReajusteGeralDto
    {
        // JSON: "idFornecedor"
        public int IdFornecedor { get; set; }

        // Percentual: 10 = +10%, -5 = -5%. Se 0, usa a query ?indiceReajuste=
        public decimal Porcentagem { get; set; }

        public string? Obs { get; set; }
    }
}
