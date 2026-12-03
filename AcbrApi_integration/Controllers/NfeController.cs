using AcbrApi_integration.Interfaces;
using AcbrApi_integration.Models;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace AcbrApi_integration.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class NfeController : ControllerBase
    {
        private readonly IAcbrNfeService _acbrNfeService;

        public NfeController(IAcbrNfeService acbrNfeService)
        {
            _acbrNfeService = acbrNfeService;
        }

        [HttpPost("{empresaKey}/previa/pdf")]
        public async Task<IActionResult> ObterPreviaPdf(string empresaKey,[FromBody] JsonObject request,[FromQuery] bool logotipo = false,[FromQuery] bool nomeFantasia = false,[FromQuery] string formato = "padrao",[FromQuery] string mensagemRodape = "",[FromQuery] bool canhoto = true,CancellationToken cancellationToken = default)
        {
            var pdfBytes = await _acbrNfeService.ObterPreviaPdfAsync(
                empresaKey,
                request,
                logotipo,
                nomeFantasia,
                formato,
                mensagemRodape,
                canhoto,
                cancellationToken);

            return File(
                pdfBytes,
                "application/pdf",
                "previa-nfe.pdf");
        }

        [HttpPost("{empresaKey}/emitir")]
        public async Task<IActionResult> EmitirNfe(string empresaKey,[FromBody] JsonObject request,CancellationToken cancellationToken)
        {
            // A referência identifica a nota entre tentativas (idempotência). Quem chama (ERP) deve
            // enviá-la estável; gerar uma nova a cada chamada (ex.: baseada em relógio) permitiria duplicar a emissão.
            if (string.IsNullOrWhiteSpace(Referencia(request)))
            {
                return BadRequest(new { message = "A referência (referencia) da NF-e é obrigatória e deve ser estável entre tentativas." });
            }

            var response = await _acbrNfeService.EmitirNfeAsync(
                empresaKey,
                request,
                cancellationToken);

            // Repassa o status HTTP real da NFE API (antes: 200 com o erro dentro do corpo).
            return StatusCode(response.HttpStatus ?? StatusCodes.Status200OK, response);
        }

        // Rota literal: tem precedência sobre "{empresaKey}/{idNfe}" no roteamento.
        [HttpGet("{empresaKey}/sefaz/status")]
        public async Task<IActionResult> ObterStatusSefaz(string empresaKey,[FromQuery] string cpfCnpj,[FromQuery] string? autorizador,CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(cpfCnpj))
            {
                return BadRequest(new { message = "O parâmetro cpfCnpj é obrigatório." });
            }

            var response = await _acbrNfeService.ObterStatusSefazAsync(
                empresaKey,
                cpfCnpj,
                autorizador,
                cancellationToken);

            return Ok(response);
        }

        [HttpGet("{empresaKey}/{idNfe}")]
        public async Task<IActionResult> ObterNfe(string empresaKey,string idNfe,CancellationToken cancellationToken)
        {
            var response = await _acbrNfeService.ObterNfeAsync(
                empresaKey,
                idNfe,
                cancellationToken);

            return Ok(response);
        }

        [HttpPost("{empresaKey}/listar")]
        public async Task<IActionResult> ListarNfe(string empresaKey, [FromBody] ListarNfeRequest request, CancellationToken cancellationToken)
        {
            var result = await _acbrNfeService.ListarNfeAsync(
                empresaKey,
                request,
                cancellationToken);

            return Ok(result);
        }

        [HttpGet("{empresaKey}/{idNfe}/pdf")]
        public async Task<IActionResult> ObterPdf(string empresaKey,string idNfe,CancellationToken cancellationToken)
        {
            var pdfBytes = await _acbrNfeService.ObterPdfAsync(
                empresaKey,
                idNfe,
                logotipo: false,
                nomeFantasia: false,
                formato: "padrao",
                mensagemRodape: "",
                canhoto: true,
                cancellationToken: cancellationToken);

            return File(
                pdfBytes,
                "application/pdf",
                $"{idNfe}.pdf");
        }

        [HttpGet("{empresaKey}/{idNfe}/xml")]
        public async Task<IActionResult> ObterXml(string empresaKey,string idNfe,CancellationToken cancellationToken)
        {
            var xml = await _acbrNfeService.ObterXmlAsync(
                empresaKey,
                idNfe,
                cancellationToken);

            return Content(xml, "application/xml");
        }

        [HttpGet("{empresaKey}/{idNfe}/xml/download")]
        public async Task<IActionResult> DownloadXml(string empresaKey,string idNfe,CancellationToken cancellationToken)
        {
            var xml = await _acbrNfeService.ObterXmlAsync(
                empresaKey,
                idNfe,
                cancellationToken);

            var bytes = Encoding.UTF8.GetBytes(xml);

            return File(
                bytes,
                "application/xml",
                $"{idNfe}.xml");
        }

        [HttpPost("{empresaKey}/{idNfe}/carta-correcao")]
        public async Task<IActionResult> CartaCorrecao(string empresaKey,string idNfe,[FromBody] CartaCorrecaoRequest request,CancellationToken cancellationToken)
        {
            var response = await _acbrNfeService.CartaCorrecaoAsync(
                empresaKey,
                idNfe,
                request,
                cancellationToken);

            return Ok(response);
        }

        [HttpGet("{empresaKey}/{idNfe}/carta-correcao")]
        public async Task<IActionResult> ObterCartaCorrecao(string empresaKey,string idNfe,CancellationToken cancellationToken)
        {
            var response = await _acbrNfeService.ObterCartaCorrecaoAsync(
                empresaKey,
                idNfe,
                cancellationToken);

            return Ok(response);
        }

        [HttpGet("{empresaKey}/{idNfe}/carta-correcao/pdf")]
        public async Task<IActionResult> ObterCartaCorrecaoPdf(string empresaKey,string idNfe,CancellationToken cancellationToken)
        {
            var pdfBytes = await _acbrNfeService.ObterCartaCorrecaoPdfAsync(
                empresaKey,
                idNfe,
                cancellationToken);

            return File(
                pdfBytes,
                "application/pdf",
                $"{idNfe}-carta-correcao.pdf");
        }

        [HttpPost("{empresaKey}/{idNfe}/cancelamento")]
        public async Task<IActionResult> CancelarNfe(string empresaKey,string idNfe,[FromBody] CancelamentoNfeRequest request,CancellationToken cancellationToken)
        {
            var response = await _acbrNfeService.CancelarNfeAsync(
                empresaKey,
                idNfe,
                request,
                cancellationToken);

            return StatusCode(response.HttpStatus ?? StatusCodes.Status200OK, response);
        }

        [HttpGet("{empresaKey}/{idNfe}/cancelamento")]
        public async Task<IActionResult> ObterCancelamento(string empresaKey,string idNfe,CancellationToken cancellationToken)
        {
            var response = await _acbrNfeService.ObterCancelamentoAsync(
                empresaKey,
                idNfe,
                cancellationToken);

            return Ok(response);
        }

        [HttpGet("{empresaKey}/{idNfe}/cancelamento/pdf")]
        public async Task<IActionResult> ObterCancelamentoPdf(string empresaKey,string idNfe,CancellationToken cancellationToken)
        {
            var pdfBytes = await _acbrNfeService.ObterCancelamentoPdfAsync(
                empresaKey,
                idNfe,
                cancellationToken);

            return File(
                pdfBytes,
                "application/pdf",
                $"{idNfe}-cancelamento.pdf");
        }

        [HttpPost("{empresaKey}/eventos")]
        public async Task<IActionResult> ListarEventosNfe(string empresaKey,[FromBody] ListarEventosNfeRequest request,CancellationToken cancellationToken)
        {
            var response = await _acbrNfeService.ListarEventosNfeAsync(
                empresaKey,
                request,
                cancellationToken);

            return Ok(response);
        }

        /// <summary>
        /// "referencia" do corpo. O corpo da emissão é repassado sem alteração à ACBr API (JsonObject): o ERP é a fonte
        /// única do contrato e grupos novos (ICMS00, PISAliq, transp...) não são descartados por um modelo intermediário.
        /// </summary>
        private static string? Referencia(JsonObject request)
            => request.TryGetPropertyValue("referencia", out var r) && r is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
    }
}
