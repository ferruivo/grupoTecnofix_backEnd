namespace GrupoTecnofix_Api.Dtos.TituloReceber
{
    public class TituloReceberExcelDto
    {
        public string Cliente { get; set; } = "";
        public string NumeroDocumento { get; set; } = "";
        public DateOnly DataEmissao { get; set; }
        public decimal ValorTotal { get; set; }
        public decimal Saldo { get; set; }
        public string Status { get; set; } = "";
    }
}
