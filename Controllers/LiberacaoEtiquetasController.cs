using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Estoque;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/liberacao")]
    public class LiberacaoEtiquetasController : ControllerBase
    {
        private readonly ISeparacaoService _service;

        public LiberacaoEtiquetasController(ISeparacaoService service) => _service = service;

        /// <summary>[Obsolete/alias] Use GET /api/separacao/etiqueta. Mesma lógica.</summary>
        [HttpGet("etiqueta")]
        [Authorize(Policy = "liberacaopedidos.read")]
        public async Task<IActionResult> GetEtiqueta([FromQuery] int idLote, [FromQuery] int etq, [FromQuery] int? idProduto, CancellationToken ct)
        {
            try
            {
                return Ok(await _service.GetEtiquetaAsync(idLote, etq, idProduto, ct));
            }
            catch (InvalidOperationException ex) { return UnprocessableEntity(new { message = ex.Message }); }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        }

        /// <summary>[Obsolete/alias] Use POST /api/separacao/etiquetas/pdf. Mesma lógica.</summary>
        [HttpPost("etiquetas/pdf")]
        [Authorize(Policy = "liberacaopedidos.create")]
        public async Task<IActionResult> Pdf([FromBody] EtiquetasPdfRequestDto dto, CancellationToken ct)
        {
            try
            {
                var pdf = await _service.GerarPdfEtiquetasAsync(dto?.Etiquetas, ct);
                if (pdf is null) return NoContent();
                return File(pdf, "application/pdf", "etiquetas-liberacao.pdf");
            }
            catch (InvalidOperationException ex) { return UnprocessableEntity(new { message = ex.Message }); }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        }
    }
}
