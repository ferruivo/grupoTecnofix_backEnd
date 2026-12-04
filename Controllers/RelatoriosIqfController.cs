using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    /// <summary>IQF - Indice de Qualidade de Fornecedor (geral e individual).</summary>
    [ApiController]
    [Route("relatorios")]
    [Authorize]
    public class RelatoriosIqfController : ControllerBase
    {
        private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        private readonly IIqfService _service;

        public RelatoriosIqfController(IIqfService service) => _service = service;

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("iqf")]
        public async Task<IActionResult> Geral([FromQuery] IqfFiltroDto filtro, CancellationToken ct)
            => Ok(await _service.GetGeralAsync(filtro, ct));

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("iqf/individual")]
        public async Task<IActionResult> Individual([FromQuery] IqfFiltroDto filtro, CancellationToken ct)
            => Ok(await _service.GetIndividualAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("iqf/export")]
        public async Task<IActionResult> ExportGeral([FromQuery] IqfFiltroDto filtro, CancellationToken ct)
            => File(await _service.ExportGeralAsync(filtro, ct), Xlsx, "iqf-geral.xlsx");

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("iqf/individual/export")]
        public async Task<IActionResult> ExportIndividual([FromQuery] IqfFiltroDto filtro, CancellationToken ct)
            => File(await _service.ExportIndividualAsync(filtro, ct), Xlsx, "iqf-individual.xlsx");
    }
}
