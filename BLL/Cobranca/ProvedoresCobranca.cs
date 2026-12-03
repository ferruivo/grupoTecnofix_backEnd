namespace GrupoTecnofix_Api.BLL.Cobranca
{
    /// <summary>Provedores de cobrança conhecidos (reutilizado pela geração de remessa/retorno).</summary>
    public static class ProvedoresCobranca
    {
        public const string Cnab400Itau = "CNAB400_ITAU";

        public static readonly IReadOnlyList<string> Todos = new[] { Cnab400Itau };

        public static bool IsValido(string? provedor)
            => !string.IsNullOrWhiteSpace(provedor) && Todos.Contains(provedor, StringComparer.Ordinal);
    }
}
