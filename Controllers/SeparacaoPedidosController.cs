using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Estoque;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    /// <summary>Separação de material por etiqueta (expedição).</summary>
    [ApiController]
    [Authorize]
    [Route("api/separacao")]
    public class SeparacaoPedidosController : ControllerBase
    {
        private readonly ISeparacaoService _service;

        public SeparacaoPedidosController(ISeparacaoService service) => _service = service;

        /// <summary>Consumos liberados do cliente, aguardando separação.</summary>
        [HttpGet("itens")]
        [Authorize(Policy = "separacaopedidos.read")]
        public async Task<IActionResult> GetItens([FromQuery] int idCliente, CancellationToken ct)
        {
            try { return Ok(await _service.GetItensAsync(idCliente, ct)); }
            catch (InvalidOperationException ex) { return UnprocessableEntity(new { message = ex.Message }); }
        }

        /// <summary>Lê uma etiqueta alocada (saldo = Qtd atual).</summary>
        [HttpGet("etiqueta")]
        [Authorize(Policy = "separacaopedidos.read")]
        public async Task<IActionResult> GetEtiqueta([FromQuery] int idLote, [FromQuery] int etq, [FromQuery] int? idProduto, CancellationToken ct)
        {
            try { return Ok(await _service.GetEtiquetaAsync(idLote, etq, idProduto, ct)); }
            catch (InvalidOperationException ex) { return UnprocessableEntity(new { message = ex.Message }); }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        }

        /// <summary>Confirma a separação (atômico): baixa as etiquetas e marca os consumos como Separado.</summary>
        [HttpPost("confirmar")]
        [Authorize(Policy = "separacaopedidos.create")]
        public async Task<IActionResult> Confirmar([FromBody] SeparacaoConfirmarRequestDto dto, CancellationToken ct)
        {
            try { return Ok(await _service.ConfirmarAsync(dto, ct)); }
            catch (InvalidOperationException ex) { return UnprocessableEntity(new { message = ex.Message }); }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        }

        /// <summary>Linhas separadas e ainda não faturadas, com as etiquetas usadas.</summary>
        [HttpGet("realizadas")]
        [Authorize(Policy = "separacaopedidos.read")]
        public async Task<IActionResult> GetRealizadas([FromQuery] int idCliente, CancellationToken ct)
        {
            try { return Ok(await _service.GetRealizadasAsync(idCliente, ct)); }
            catch (InvalidOperationException ex) { return UnprocessableEntity(new { message = ex.Message }); }
        }

        /// <summary>Estorna a separação: devolve o saldo das etiquetas e volta o consumo para Liberado.</summary>
        [HttpPost("estornar")]
        [Authorize(Policy = "separacaopedidos.create")]
        public async Task<IActionResult> Estornar([FromBody] SeparacaoEstornarRequestDto dto, CancellationToken ct)
        {
            try { return Ok(await _service.EstornarAsync(dto, ct)); }
            catch (InvalidOperationException ex) { return UnprocessableEntity(new { message = ex.Message }); }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        }

        /// <summary>PDF das etiquetas no saldo atual (Qtd atual). 200 PDF / 204 se nenhuma tiver saldo.</summary>
        [HttpPost("etiquetas/pdf")]
        [Authorize(Policy = "separacaopedidos.create")]
        public async Task<IActionResult> Pdf([FromBody] EtiquetasPdfRequestDto dto, CancellationToken ct)
        {
            try
            {
                var pdf = await _service.GerarPdfEtiquetasAsync(dto?.Etiquetas, ct);
                if (pdf is null) return NoContent();
                return File(pdf, "application/pdf", "etiquetas-separacao.pdf");
            }
            catch (InvalidOperationException ex) { return UnprocessableEntity(new { message = ex.Message }); }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        }
    }
}
