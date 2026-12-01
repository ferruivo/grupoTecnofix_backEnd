namespace AcbrApi_integration.Models
{
    /// <summary>
    /// Erro devolvido pela NFE API (ou de configuração da integração).
    /// O handler global do Program.cs repassa o StatusCode ao chamador.
    /// </summary>
    public class AcbrApiException : Exception
    {
        public int StatusCode { get; }
        public string? Body { get; }
        public int? RetryAfterSeconds { get; }

        public AcbrApiException(int statusCode, string message, string? body = null, int? retryAfterSeconds = null)
            : base(message)
        {
            StatusCode = statusCode;
            Body = body;
            RetryAfterSeconds = retryAfterSeconds;
        }
    }
}
