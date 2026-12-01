using AcbrApi_integration.Interfaces;
using AcbrApi_integration.Models;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text.Json;

namespace AcbrApi_integration.Services
{
    public class AcbrAuthService : IAcbrAuthService
    {
        private readonly HttpClient _httpClient;
        private readonly AcbrApiOptions _options;
        private readonly SemaphoreSlim _semaphore = new(1, 1);

        // CACHE DE TOKENS POR EMPRESA
        private readonly Dictionary<string, AcbrTokenCache> _tokens = new();

        private class AcbrTokenCache
        {
            public AcbrTokenResponse Token { get; set; } = new();
            public DateTime ExpiresAtUtc { get; set; }
        }

        public AcbrAuthService(
            HttpClient httpClient,
            IOptions<AcbrApiOptions> options)
        {
            _httpClient = httpClient;
            _options = options.Value;
        }

        public async Task<AcbrTokenResponse> AuthenticateAsync(
            string empresaKey,
            CancellationToken cancellationToken = default,
            bool forceRefresh = false)
        {
            await _semaphore.WaitAsync(cancellationToken);

            try
            {
                // BUSCA CONFIGURAÇÃO DA EMPRESA
                if (!_options.Empresas.TryGetValue(empresaKey, out var empresa))
                {
                    throw new AcbrApiException(
                        StatusCodes.Status400BadRequest,
                        $"Empresa '{empresaKey}' não encontrada no appsettings.");
                }

                // VERIFICA CACHE (ignorado quando o chamador recebeu 401 com o token em cache)
                if (!forceRefresh && _tokens.TryGetValue(empresaKey, out var cache))
                {
                    if (DateTime.UtcNow < cache.ExpiresAtUtc)
                    {
                        return cache.Token;
                    }
                }

                var form = new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials",
                    ["client_id"] = empresa.ClientId,
                    ["client_secret"] = empresa.ClientSecret,
                    ["scope"] = empresa.Scopes
                };

                using var content = new FormUrlEncodedContent(form);

                content.Headers.ContentType =
                    new MediaTypeHeaderValue("application/x-www-form-urlencoded");

                // URL absoluta por empresa: não altera o BaseAddress do HttpClient compartilhado
                var tokenUri = new Uri(new Uri(empresa.AuthBaseUrl), empresa.TokenEndpoint);

                var response = await _httpClient.PostAsync(
                    tokenUri,
                    content,
                    cancellationToken);

                var responseBody = await response.Content.ReadAsStringAsync(
                    cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    throw new AcbrApiException(
                        (int)response.StatusCode,
                        $"Erro ao autenticar na NFE API. Status: {(int)response.StatusCode}.",
                        responseBody);
                }

                var token = JsonSerializer.Deserialize<AcbrTokenResponse>(
                    responseBody,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                if (token == null ||
                    string.IsNullOrWhiteSpace(token.AccessToken))
                {
                    throw new AcbrApiException(
                        StatusCodes.Status502BadGateway,
                        "Token inválido retornado pela NFE API.");
                }

                // SALVA CACHE
                _tokens[empresaKey] = new AcbrTokenCache
                {
                    Token = token,

                    // margem de segurança de até 5 min, limitada à metade da validade
                    // (evita token "já expirado" no cache e um pedido de token por requisição)
                    ExpiresAtUtc = DateTime.UtcNow.AddSeconds(
                        token.ExpiresIn - Math.Min(300, token.ExpiresIn / 2))
                };

                return token;
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public async Task<string> GetAccessTokenAsync(
            string empresaKey,
            CancellationToken cancellationToken = default)
        {
            var token = await AuthenticateAsync(
                empresaKey,
                cancellationToken);

            return token.AccessToken;
        }
    }
}