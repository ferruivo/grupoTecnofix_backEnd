namespace GrupoTecnofix_Api.Utils
{
    /// <summary>
    /// Estados do consumo de lote (<c>Consumolote.Notafiscal</c>), compatíveis com o sistema Delphi legado.
    /// Qualquer valor maior que zero e diferente de <see cref="Liberado"/> é o número da NF (faturado).
    /// </summary>
    public static class ConsumoLoteStatus
    {
        /// <summary>Vendedor liberou os lotes; aguardando separação (Delphi: 1234567890).</summary>
        public const long Liberado = 1234567890;

        /// <summary>Expedição separou as etiquetas; pronto para faturar.</summary>
        public const long Separado = 0;

        public static bool IsFaturado(long? notaFiscal) => notaFiscal.HasValue && notaFiscal.Value > 0 && notaFiscal.Value != Liberado;
    }
}
