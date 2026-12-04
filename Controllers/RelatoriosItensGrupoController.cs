using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    /// <summary>
    /// Relatorios de itens/grupos de produto. Mesmo prefixo "relatorios" do RelatoriosController (controller proprio
    /// para evitar conflito de merge com os demais relatorios desenvolvidos em paralelo).
    /// </summary>
    [ApiController]
    [Route("relatorios")]
    [Authorize]
    public class RelatoriosItensGrupoController : ControllerBase
    {
        private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        private readonly IItensGrupoService _service;

        public RelatoriosItensGrupoController(IItensGrupoService service) => _service = service;

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("grupos-produto")]
        public async Task<IActionResult> Grupos(CancellationToken ct) => Ok(await _service.GetGruposAsync(ct));

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("fechamento-item")]
        public async Task<IActionResult> FechamentoItem([FromQuery] ItensGrupoFiltroDto filtro, CancellationToken ct)
            => Ok(await _service.GetFechamentoItemAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("fechamento-item/export")]
        public async Task<IActionResult> FechamentoItemExport([FromQuery] ItensGrupoFiltroDto filtro, CancellationToken ct)
            => File(await _service.ExportFechamentoItemAsync(filtro, ct), Xlsx, "fechamento-item.xlsx");

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("fechamento-grupo")]
        public async Task<IActionResult> FechamentoGrupo([FromQuery] ItensGrupoFiltroDto filtro, CancellationToken ct)
            => Ok(await _service.GetFechamentoGrupoAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("fechamento-grupo/export")]
        public async Task<IActionResult> FechamentoGrupoExport([FromQuery] ItensGrupoFiltroDto filtro, CancellationToken ct)
            => File(await _service.ExportFechamentoGrupoAsync(filtro, ct), Xlsx, "fechamento-grupo.xlsx");

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("vendas-grupo")]
        public async Task<IActionResult> VendasGrupo([FromQuery] ItensGrupoFiltroDto filtro, CancellationToken ct)
            => Ok(await _service.GetVendasGrupoAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("vendas-grupo/export")]
        public async Task<IActionResult> VendasGrupoExport([FromQuery] ItensGrupoFiltroDto filtro, CancellationToken ct)
            => File(await _service.ExportVendasGrupoAsync(filtro, ct), Xlsx, "vendas-grupo.xlsx");
    }
}
