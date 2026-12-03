namespace GrupoTecnofix_Api.Utils
{
    /// <summary>Decisão local para a resposta (HTTP 2xx ou erro) da NFE API ao emitir uma nota.</summary>
    /// <param name="Status">Status local a gravar.</param>
    /// <param name="TipoEvento">"1" autorizada, "2" rejeitada/denegada; null quando não registra evento (em processamento).</param>
    /// <param name="DisparaContasReceber">true somente quando a SEFAZ autorizou de fato.</param>
    internal sealed record RespostaEmissaoDecisao(string Status, string? TipoEvento, bool DisparaContasReceber);

    /// <summary>
    /// Regra pura (sem I/O): só "autorizado" autoriza a nota e gera contas a receber. "pendente"/ausente/desconhecido
    /// mantém EM_PROCESSAMENTO (reconciliado depois por 'Atualizar situação'); "denegado" vira REJEITADA.
    /// </summary>
    internal static class NotaFiscalRespostaEmissao
    {
        public static RespostaEmissaoDecisao Decidir(bool isError, string? statusRaiz, string? statusAutorizacao)
        {
            if (isError)
                return new("REJEITADA", "2", false);

            if (Is(statusRaiz, "denegado") || Is(statusAutorizacao, "denegado"))
                return new("REJEITADA", "2", false);

            if (Is(statusRaiz, "autorizado") || Is(statusAutorizacao, "autorizado"))
                return new("AUTORIZADA", "1", true);

            return new(NotaFiscalReservaEmissao.StatusEmProcessamento, null, false);
        }

        private static bool Is(string? valor, string esperado) =>
            string.Equals(valor?.Trim(), esperado, StringComparison.OrdinalIgnoreCase);
    }
}
