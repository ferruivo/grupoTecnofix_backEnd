namespace GrupoTecnofix_Api.Dtos.Financeiro
{
    public class PendenciaFinanceiraListDto
    {
        public int IdPendenciaFinanceira { get; set; }
        public long IdNotaFiscal { get; set; }
        public long? NumeroNota { get; set; }
        public int? Serie { get; set; }
        public string Tipo { get; set; } = null!;
        public string Motivo { get; set; } = null!;
        public int Tentativas { get; set; }
        public bool Resolvida { get; set; }
        public DateTime? DataResolucao { get; set; }
        public DateTime DataCadastro { get; set; }
    }
}
