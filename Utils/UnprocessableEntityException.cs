namespace GrupoTecnofix_Api.Utils
{
    /// <summary>Dados de entrada inválidos para regra de negócio (→ HTTP 422).</summary>
    public class UnprocessableEntityException : Exception
    {
        public UnprocessableEntityException(string message) : base(message) { }
    }
}
