using System.Text.Json.Serialization;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.Dtos.Especificacao
{
    public class EspecificacaoListDto
    {
        public int IdEspecificacao { get; set; }
        public string Descricao { get; set; } = "";
        [JsonConverter(typeof(DecimalFlexivelJsonConverter))]
        public decimal? Minimo { get; set; }
        [JsonConverter(typeof(DecimalFlexivelJsonConverter))]
        public decimal? Maximo { get; set; }
        [JsonConverter(typeof(DecimalFlexivelJsonConverter))]
        public decimal? Aproximado { get; set; }
        public string Observacao { get; set; } = "";

    }
}
