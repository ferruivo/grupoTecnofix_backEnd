namespace GrupoTecnofix_Api.Dtos.TituloPagar
{
    public class TituloPagarExcelDto
    {
        public string Fornecedor { get; set; } = "";
        public string? NumeroDocumento { get; set; }
        public DateOnly DataEmissao { get; set; }
        public decimal ValorTotal { get; set; }
        public decimal Saldo { get; set; }
        public bool ForaDoFluxo { get; set; }
        public string Status { get; set; } = "";
    }
}
