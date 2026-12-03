using GrupoTecnofix_Api.BLL.Financeiro;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    [ApiController]
    [Authorize]
    public class PendenciasFinanceirasController : ControllerBase
    {
        private readonly IReceberGeradorService _gerador;

        public PendenciasFinanceirasController(IReceberGeradorService gerador) => _gerador = gerador;

        [Authorize(Policy = "financeiro.receber.read")]
        [HttpGet("pendencias-financeiras")]
        public async Task<IActionResult> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 20,
            [FromQuery] string? tipo = null, [FromQuery] bool? resolvida = null, CancellationToken ct = default)
            => Ok(await _gerador.GetPendenciasPagedAsync(page, pageSize, tipo, resolvida, ct));

        /// <summary>Gera (ou reprocessa) o contas a receber da NF autorizada. Idempotente.</summary>
        [Authorize(Policy = "financeiro.receber.create")]
        [HttpPost("notas-fiscais/{id:long}/gerar-receber")]
        public async Task<IActionResult> GerarReceber(long id, CancellationToken ct)
        {
            try
            {
                return Ok(await _gerador.GerarDaNotaAsync(id, ct));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }
    }
}
