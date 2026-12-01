using System.Text.Json.Serialization;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.Dtos.Especificacao
{
    public class LoteInspecaoDto
    {
        public int IdLoteInspecao { get; set; }
        public int IdLote { get; set; }
        public int IdEspecificacao { get; set; }

        [JsonConverter(typeof(DecimalFlexivelJsonConverter))]
        public decimal? Minimo { get; set; }
        [JsonConverter(typeof(DecimalFlexivelJsonConverter))]
        public decimal? Maximo { get; set; }
        [JsonConverter(typeof(DecimalFlexivelJsonConverter))]
        public decimal? Aproximado { get; set; }
        public string? Observacao { get; set; }

        public DateTime DataCadastro { get; set; }
    }
}
