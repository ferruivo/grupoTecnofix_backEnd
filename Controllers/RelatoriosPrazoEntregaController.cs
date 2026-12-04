using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    /// <summary>Estatistica de prazo de entrega (prefixo "relatorios"; controller proprio para evitar conflito de merge).</summary>
    [ApiController]
    [Route("relatorios")]
    [Authorize]
    public class RelatoriosPrazoEntregaController : ControllerBase
    {
        private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        private readonly IPrazoEntregaService _service;

        public RelatoriosPrazoEntregaController(IPrazoEntregaService service) => _service = service;

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("prazo-entrega")]
        public async Task<IActionResult> PrazoEntrega([FromQuery] PrazoEntregaFiltroDto filtro, CancellationToken ct)
            => Ok(await _service.GetAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("prazo-entrega/export")]
        public async Task<IActionResult> PrazoEntregaExport([FromQuery] PrazoEntregaFiltroDto filtro, CancellationToken ct)
            => File(await _service.ExportAsync(filtro, ct), Xlsx, filtro.Detalhe ? "prazo-entrega-detalhe.xlsx" : "prazo-entrega.xlsx");
    }
}
