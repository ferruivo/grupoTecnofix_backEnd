using System.Text.Json.Serialization;

namespace AcbrApi_integration.Models
{
    public class SefazStatusResponse
    {
        [JsonPropertyName("autorizador")]
        public string Autorizador { get; set; } = string.Empty;

        [JsonPropertyName("ambiente")]
        public string Ambiente { get; set; } = string.Empty;

        [JsonPropertyName("data_hora_consulta")]
        public DateTime DataHoraConsulta { get; set; }

        [JsonPropertyName("codigo_status")]
        public int CodigoStatus { get; set; }

        [JsonPropertyName("motivo_status")]
        public string MotivoStatus { get; set; } = string.Empty;

        [JsonPropertyName("tempo_medio_resposta")]
        public int? TempoMedioResposta { get; set; }

        [JsonPropertyName("data_hora_retorno")]
        public DateTime? DataHoraRetorno { get; set; }
    }
}
