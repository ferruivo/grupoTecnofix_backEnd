using AcbrApi_integration.Interfaces;
using AcbrApi_integration.Models;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AcbrApi_integration.Services
{
    public class AcbrNfeService : IAcbrNfeService
    {
        private static readonly JsonSerializerOptions ReadOptions = new() { PropertyNameCaseInsensitive = true };

        private static readonly JsonSerializerOptions WriteOptions = new()
        {
            PropertyNamingPolicy = null,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        private readonly HttpClient _httpClient;
        private readonly IAcbrAuthService _authService;
        private readonly AcbrApiOptions _options;

        public AcbrNfeService(
            HttpClient httpClient,
            IAcbrAuthService authService,
            IOptions<AcbrApiOptions> options)
        {
            _httpClient = httpClient;
            _authService = authService;
            _options = options.Value;
        }

        // Resolve a URL absoluta por empresa. Não altera o BaseAddress do HttpClient injetado,
        // que é compartilhado entre requisições concorrentes e empresas diferentes.
        private Uri ResolveUri(string empresaKey, string relativeUrl)
        {
            if (!_options.Empresas.TryGetValue(empresaKey, out var empresa))
                throw new AcbrApiException(
                    StatusCodes.Status400BadRequest,
                    $"Empresa '{empresaKey}' não encontrada no appsettings.");

            return new Uri(new Uri(empresa.ApiBaseUrl), relativeUrl);
        }

        public async Task<byte[]> ObterPreviaPdfAsync(
            string empresaKey,
            JsonObject request,
            bool logotipo = false,
            bool nomeFantasia = false,
            string formato = "padrao",
            string mensagemRodape = "",
            bool canhoto = true,
            CancellationToken cancellationToken = default)
        {
            var url = QueryHelpers.AddQueryString("/nfe/previa/pdf", new Dictionary<string, string?>
            {
                ["logotipo"] = logotipo.ToString().ToLower(),
                ["nome_fantasia"] = nomeFantasia.ToString().ToLower(),
                ["formato"] = formato,
                ["mensagem_rodape"] = mensagemRodape,
                ["canhoto"] = canhoto.ToString().ToLower()
            });

            var response = await SendJsonWithRetryAsync(
                empresaKey,
                HttpMethod.Post,
                url,
                request,
                "*/*",
                cancellationToken);

            using (response)
            {
                var pdfBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                    throw ErroAcbr(response, "Erro ao gerar pré-visualização do PDF da NFe", System.Text.Encoding.UTF8.GetString(pdfBytes));

                return pdfBytes;
            }
        }

        public async Task<EmitirNfeResponse> EmitirNfeAsync(
            string empresaKey,
            JsonObject request,
            CancellationToken cancellationToken = default)
        {
            var response = await SendJsonWithRetryAsync(
                empresaKey,
                HttpMethod.Post,
                "/nfe",
                request,
                "application/json",
                cancellationToken);

            using (response)
            {
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
                var httpStatus = (int)response.StatusCode;

                // Sucesso HTTP: devolve o objeto da NFE API (a rejeição da SEFAZ vem no corpo, em "status").
                if (response.IsSuccessStatusCode)
                {
                    var ok = TryDeserialize<EmitirNfeResponse>(responseBody)
                             ?? new EmitirNfeResponse
                             {
                                 DadosExtras = new Dictionary<string, object> { ["raw"] = responseBody }
                             };

                    ok.HttpStatus = httpStatus;
                    ok.IsError = false;
                    return ok;
                }

                // Falha HTTP: o status real é repassado pelo controller (não mais 200 com erro no corpo).
                return new EmitirNfeResponse
                {
                    HttpStatus = httpStatus,
                    IsError = true,
                    DadosExtras = BuildErrorExtras(response, responseBody)
                };
            }
        }

        public async Task<NfeItemResponse> ObterNfeAsync(
            string empresaKey,
            string idNfe,
            CancellationToken cancellationToken = default)
        {
            var response = await SendWithRetryAsync(
                empresaKey,
                HttpMethod.Get,
                $"/nfe/{idNfe}",
                "application/json",
                cancellationToken);

            using (response)
            {
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                    throw ErroAcbr(response, "Erro ao consultar NFe", responseBody);

                return DeserializeOrThrow<NfeItemResponse>(responseBody, "Resposta inválida da NFE API.");
            }
        }

        public async Task<ListarNfeResponse> ListarNfeAsync(
            string empresaKey,
            ListarNfeRequest filtro,
            CancellationToken cancellationToken = default)
        {
            var queryParams = new Dictionary<string, string?>
            {
                ["$top"] = filtro.Top.ToString(),
                ["$skip"] = filtro.Skip.ToString(),
                ["$inlinecount"] = filtro.InlineCount.ToString().ToLower(),
                ["cpf_cnpj"] = filtro.CpfCnpj,
                ["ambiente"] = filtro.Ambiente
            };

            var url = QueryHelpers.AddQueryString("/nfe", queryParams);

            var response = await SendWithRetryAsync(
                empresaKey,
                HttpMethod.Get,
                url,
                "application/json",
                cancellationToken);

            using (response)
            {
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                    throw ErroAcbr(response, "Erro ao listar NFe", responseBody);

                return DeserializeOrThrow<ListarNfeResponse>(responseBody, "Resposta inválida da NFE API.");
            }
        }

        public async Task<byte[]> ObterPdfAsync(
            string empresaKey,
            string idNfe,
            bool logotipo = false,
            bool nomeFantasia = false,
            string formato = "padrao",
            string mensagemRodape = "",
            bool canhoto = true,
            CancellationToken cancellationToken = default)
        {
            var url = QueryHelpers.AddQueryString($"/nfe/{idNfe}/pdf", new Dictionary<string, string?>
            {
                ["logotipo"] = logotipo.ToString().ToLower(),
                ["nome_fantasia"] = nomeFantasia.ToString().ToLower(),
                ["formato"] = formato,
                ["mensagem_rodape"] = mensagemRodape,
                ["canhoto"] = canhoto.ToString().ToLower()
            });

            var response = await SendWithRetryAsync(
                empresaKey,
                HttpMethod.Get,
                url,
                "*/*",
                cancellationToken);

            using (response)
            {
                var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                    throw ErroAcbr(response, "Erro ao obter PDF da NFe", System.Text.Encoding.UTF8.GetString(content));

                return content;
            }
        }

        public async Task<string> ObterXmlAsync(
            string empresaKey,
            string idNfe,
            CancellationToken cancellationToken = default)
        {
            var response = await SendWithRetryAsync(
                empresaKey,
                HttpMethod.Get,
                $"/nfe/{idNfe}/xml/nota",
                "*/*",
                cancellationToken);

            using (response)
            {
                var xml = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                    throw ErroAcbr(response, "Erro ao obter XML da NFe", xml);

                return xml;
            }
        }

        public async Task<CartaCorrecaoResponse> CartaCorrecaoAsync(
            string empresaKey,
            string idNfe,
            CartaCorrecaoRequest request,
            CancellationToken cancellationToken = default)
        {
            var response = await SendJsonWithRetryAsync(
                empresaKey,
                HttpMethod.Post,
                $"/nfe/{idNfe}/carta-correcao",
                request,
                "application/json",
                cancellationToken);

            using (response)
            {
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                    throw ErroAcbr(response, "Erro ao emitir Carta de Correção", responseBody);

                return DeserializeOrThrow<CartaCorrecaoResponse>(responseBody, "Resposta inválida da NFE API.");
            }
        }

        public async Task<CartaCorrecaoResponse> ObterCartaCorrecaoAsync(
            string empresaKey,
            string idNfe,
            CancellationToken cancellationToken = default)
        {
            var response = await SendWithRetryAsync(
                empresaKey,
                HttpMethod.Get,
                $"/nfe/{idNfe}/carta-correcao",
                "application/json",
                cancellationToken);

            using (response)
            {
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                    throw ErroAcbr(response, "Erro ao obter Carta de Correção", responseBody);

                return DeserializeOrThrow<CartaCorrecaoResponse>(responseBody, "Resposta inválida da NFE API.");
            }
        }

        public async Task<byte[]> ObterCartaCorrecaoPdfAsync(
            string empresaKey,
            string idNfe,
            CancellationToken cancellationToken = default)
        {
            var response = await SendWithRetryAsync(
                empresaKey,
                HttpMethod.Get,
                $"/nfe/{idNfe}/carta-correcao/pdf",
                "*/*",
                cancellationToken);

            using (response)
            {
                var pdfBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                    throw ErroAcbr(response, "Erro ao obter PDF da Carta de Correção", System.Text.Encoding.UTF8.GetString(pdfBytes));

                return pdfBytes;
            }
        }

        public async Task<CancelamentoNfeResponse> CancelarNfeAsync(
            string empresaKey,
            string idNfe,
            CancelamentoNfeRequest request,
            CancellationToken cancellationToken = default)
        {
            var response = await SendJsonWithRetryAsync(
                empresaKey,
                HttpMethod.Post,
                $"/nfe/{idNfe}/cancelamento",
                request,
                "application/json",
                cancellationToken);

            using (response)
            {
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
                var httpStatus = (int)response.StatusCode;

                if (response.IsSuccessStatusCode)
                {
                    var ok = TryDeserialize<CancelamentoNfeResponse>(responseBody)
                             ?? new CancelamentoNfeResponse
                             {
                                 DadosExtras = new Dictionary<string, object> { ["raw"] = responseBody }
                             };

                    ok.HttpStatus = httpStatus;
                    ok.IsError = false;
                    return ok;
                }

                return new CancelamentoNfeResponse
                {
                    HttpStatus = httpStatus,
                    IsError = true,
                    DadosExtras = BuildErrorExtras(response, responseBody)
                };
            }
        }

        public async Task<CancelamentoNfeResponse> ObterCancelamentoAsync(
            string empresaKey,
            string idNfe,
            CancellationToken cancellationToken = default)
        {
            var response = await SendWithRetryAsync(
                empresaKey,
                HttpMethod.Get,
                $"/nfe/{idNfe}/cancelamento",
                "application/json",
                cancellationToken);

            using (response)
            {
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                    throw ErroAcbr(response, "Erro ao obter cancelamento da NFe", responseBody);

                return DeserializeOrThrow<CancelamentoNfeResponse>(responseBody, "Resposta inválida da NFE API.");
            }
        }

        public async Task<byte[]> ObterCancelamentoPdfAsync(
            string empresaKey,
            string idNfe,
            CancellationToken cancellationToken = default)
        {
            var response = await SendWithRetryAsync(
                empresaKey,
                HttpMethod.Get,
                $"/nfe/{idNfe}/cancelamento/pdf",
                "*/*",
                cancellationToken);

            using (response)
            {
                var pdfBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                    throw ErroAcbr(response, "Erro ao obter PDF do cancelamento", System.Text.Encoding.UTF8.GetString(pdfBytes));

                return pdfBytes;
            }
        }

        public async Task<ListarEventosNfeResponse> ListarEventosNfeAsync(
            string empresaKey,
            ListarEventosNfeRequest filtro,
            CancellationToken cancellationToken = default)
        {
            var queryParams = new Dictionary<string, string?>
            {
                ["$top"] = filtro.Top.ToString(),
                ["$skip"] = filtro.Skip.ToString(),
                ["$inlinecount"] = filtro.InlineCount.ToString().ToLower(),
                ["dfe_id"] = filtro.DfeId
            };

            var url = QueryHelpers.AddQueryString("/nfe/eventos", queryParams);

            var response = await SendWithRetryAsync(
                empresaKey,
                HttpMethod.Get,
                url,
                "application/json",
                cancellationToken);

            using (response)
            {
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                    throw ErroAcbr(response, "Erro ao listar eventos da NFe", responseBody);

                return DeserializeOrThrow<ListarEventosNfeResponse>(responseBody, "Resposta inválida da NFE API.");
            }
        }

        public async Task<SefazStatusResponse> ObterStatusSefazAsync(
            string empresaKey,
            string cpfCnpj,
            string? autorizador = null,
            CancellationToken cancellationToken = default)
        {
            var queryParams = new Dictionary<string, string?>
            {
                ["cpf_cnpj"] = cpfCnpj,
                ["autorizador"] = string.IsNullOrWhiteSpace(autorizador) ? null : autorizador
            };

            var url = QueryHelpers.AddQueryString("/nfe/sefaz/status", queryParams);

            var response = await SendWithRetryAsync(
                empresaKey,
                HttpMethod.Get,
                url,
                "application/json",
                cancellationToken);

            using (response)
            {
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                    throw ErroAcbr(response, "Erro ao consultar status da SEFAZ", responseBody);

                return DeserializeOrThrow<SefazStatusResponse>(responseBody, "Resposta inválida da NFE API.");
            }
        }

        private Task<HttpResponseMessage> SendWithRetryAsync(
            string empresaKey,
            HttpMethod method,
            string url,
            string accept,
            CancellationToken cancellationToken)
            => SendCoreAsync(empresaKey, method, url, accept, null, cancellationToken);

        private Task<HttpResponseMessage> SendJsonWithRetryAsync<TRequest>(
            string empresaKey,
            HttpMethod method,
            string url,
            TRequest body,
            string accept,
            CancellationToken cancellationToken)
            => SendCoreAsync(empresaKey, method, url, accept, () => JsonContent.Create(body, options: WriteOptions), cancellationToken);

        // Envia a requisição; em 401 renova o token UMA vez (forçando nova autenticação, pois o token
        // em cache foi rejeitado) e reenvia. Não há outra retentativa: POST de emissão nunca é repetido às cegas.
        private async Task<HttpResponseMessage> SendCoreAsync(
            string empresaKey,
            HttpMethod method,
            string url,
            string accept,
            Func<HttpContent>? contentFactory,
            CancellationToken cancellationToken)
        {
            var uri = ResolveUri(empresaKey, url);
            var token = await _authService.GetAccessTokenAsync(empresaKey, cancellationToken);

            var response = await SendOnceAsync(method, uri, accept, token, contentFactory, cancellationToken);

            if (response.StatusCode != HttpStatusCode.Unauthorized)
                return response;

            response.Dispose();

            var novoToken = await _authService.AuthenticateAsync(empresaKey, cancellationToken, forceRefresh: true);

            return await SendOnceAsync(method, uri, accept, novoToken.AccessToken, contentFactory, cancellationToken);
        }

        private async Task<HttpResponseMessage> SendOnceAsync(
            HttpMethod method,
            Uri uri,
            string accept,
            string token,
            Func<HttpContent>? contentFactory,
            CancellationToken cancellationToken)
        {
            // Uma HttpRequestMessage só pode ser enviada uma vez: cada tentativa monta a sua.
            using var request = new HttpRequestMessage(method, uri);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(accept));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            if (contentFactory != null)
                request.Content = contentFactory();

            return await _httpClient.SendAsync(request, cancellationToken);
        }

        private static AcbrApiException ErroAcbr(HttpResponseMessage response, string mensagem, string? body)
        {
            var status = (int)response.StatusCode;
            return new AcbrApiException(status, $"{mensagem}. Status: {status}.", body, GetRetryAfterSeconds(response));
        }

        private static int? GetRetryAfterSeconds(HttpResponseMessage response)
        {
            // 429: a doc pede para respeitar Retry-After / X-Retry-In
            if (response.Headers.RetryAfter?.Delta is { } delta)
                return (int)Math.Ceiling(delta.TotalSeconds);

            if (response.Headers.TryGetValues("X-Retry-In", out var values)
                && double.TryParse(values.FirstOrDefault(), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var seconds))
                return (int)Math.Ceiling(seconds);

            return null;
        }

        // Mantém o formato lido por NotaFiscalService: "raw" + "error" (flatten via JsonExtensionData).
        private static Dictionary<string, object> BuildErrorExtras(HttpResponseMessage response, string responseBody)
        {
            var extras = new Dictionary<string, object> { ["raw"] = responseBody };

            var retryAfter = GetRetryAfterSeconds(response);
            if (retryAfter.HasValue)
                extras["retry_after"] = retryAfter.Value;

            try
            {
                using var doc = JsonDocument.Parse(responseBody);
                var root = doc.RootElement;
                var errorElement = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("error", out var err)
                    ? err
                    : root;

                extras["error"] = JsonSerializer.Deserialize<object>(errorElement.GetRawText(), ReadOptions)
                                  ?? errorElement.GetRawText();
            }
            catch (JsonException)
            {
                extras["error"] = responseBody;
            }

            return extras;
        }

        private static T? TryDeserialize<T>(string json) where T : class
        {
            try
            {
                return JsonSerializer.Deserialize<T>(json, ReadOptions);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static T DeserializeOrThrow<T>(
            string json,
            string errorMessage)
        {
            T? result;

            try
            {
                result = JsonSerializer.Deserialize<T>(json, ReadOptions);
            }
            catch (JsonException)
            {
                throw new AcbrApiException(StatusCodes.Status502BadGateway, errorMessage, json);
            }

            if (result == null)
                throw new AcbrApiException(StatusCodes.Status502BadGateway, errorMessage, json);

            return result;
        }
    }
}
