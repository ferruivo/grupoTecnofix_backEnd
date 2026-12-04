using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.Utils
{
    /// <summary>
    /// Lista fixa de segmentos do cliente (legado: combo dbcbSegmento de UClientes.dfm).
    /// </summary>
    public static class SegmentosCliente
    {
        public static readonly IReadOnlyList<string> Lista = new[]
        {
            "AGRICOLA", "AUTOMOTIVO", "COLAS", "ELETOELETRONICOS", "ELETRODOMESTICOS", "MECANICA", "SIDERURGIA"
        };

        /// <summary>Normaliza (trim + maiusculas); vazio vira null. Lanca BadRequestException se fora da lista.</summary>
        public static string? Normalizar(string? segmento)
        {
            if (string.IsNullOrWhiteSpace(segmento)) return null;
            var s = segmento.Trim().ToUpperInvariant();
            if (!Lista.Contains(s))
                throw new BadRequestException($"Segmento inválido. Valores aceitos: {string.Join(", ", Lista)}.");
            return s;
        }
    }
}
