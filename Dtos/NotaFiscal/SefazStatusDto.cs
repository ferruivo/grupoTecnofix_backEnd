namespace GrupoTecnofix_Api.Dtos.NotaFiscal
{
    public class SefazStatusDto
    {
        public string Autorizador { get; set; } = string.Empty;
        public string Ambiente { get; set; } = string.Empty;
        public int CodigoStatus { get; set; }
        public string MotivoStatus { get; set; } = string.Empty;
        public DateTime? DataHoraConsulta { get; set; }
        public int? TempoMedioResposta { get; set; }
    }
}
