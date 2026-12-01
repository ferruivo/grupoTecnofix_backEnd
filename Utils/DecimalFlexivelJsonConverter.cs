using System.Text.Json;
using System.Text.Json.Serialization;

namespace GrupoTecnofix_Api.Utils
{
    /// <summary>
    /// decimal? como numero JSON na saida; na entrada aceita numero, string numerica ("5.1" / "5,1"), "" e null.
    /// Aplicado apenas via atributo nos DTOs (nao muda o comportamento global).
    /// </summary>
    public class DecimalFlexivelJsonConverter : JsonConverter<decimal?>
    {
        public override decimal? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.Null:
                    return null;
                case JsonTokenType.Number:
                    return reader.GetDecimal();
                case JsonTokenType.String:
                    var s = reader.GetString();
                    if (string.IsNullOrWhiteSpace(s)) return null;
                    var v = DecimalTexto.Parse(s);
                    if (v is null) throw new JsonException("Valor numerico invalido.");
                    return v;
                default:
                    throw new JsonException("Valor numerico invalido.");
            }
        }

        public override void Write(Utf8JsonWriter writer, decimal? value, JsonSerializerOptions options)
        {
            if (value.HasValue) writer.WriteNumberValue(value.Value);
            else writer.WriteNullValue();
        }
    }
}
