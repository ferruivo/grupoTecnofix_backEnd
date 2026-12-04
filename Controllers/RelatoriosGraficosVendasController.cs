using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    /// <summary>Graficos de vendas (mesmo prefixo "relatorios"; controller proprio para evitar conflito de merge).</summary>
    [ApiController]
    [Route("relatorios")]
    [Authorize]
    public class RelatoriosGraficosVendasController : ControllerBase
    {
        private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        private readonly IGraficosVendasService _service;

        public RelatoriosGraficosVendasController(IGraficosVendasService service) => _service = service;

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("grafico-vendas-mes")]
        public async Task<IActionResult> VendasMes([FromQuery] GraficoVendasMesFiltroDto filtro, CancellationToken ct)
            => Ok(await _service.GetPorMesAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("grafico-vendas-mes/export")]
        public async Task<IActionResult> VendasMesExport([FromQuery] GraficoVendasMesFiltroDto filtro, CancellationToken ct)
            => File(await _service.ExportPorMesAsync(filtro, ct), Xlsx, "grafico-vendas-mes.xlsx");

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("grafico-vendas-cliente")]
        public async Task<IActionResult> VendasCliente([FromQuery] GraficoVendasClienteFiltroDto filtro, CancellationToken ct)
            => Ok(await _service.GetPorClienteAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("grafico-vendas-cliente/export")]
        public async Task<IActionResult> VendasClienteExport([FromQuery] GraficoVendasClienteFiltroDto filtro, CancellationToken ct)
            => File(await _service.ExportPorClienteAsync(filtro, ct), Xlsx, "grafico-vendas-cliente.xlsx");

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("grafico-vendas-cliente-periodos")]
        public async Task<IActionResult> VendasClientePeriodos([FromQuery] GraficoVendasClientePeriodosFiltroDto filtro, CancellationToken ct)
            => Ok(await _service.GetClientePeriodosAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("grafico-vendas-cliente-periodos/export")]
        public async Task<IActionResult> VendasClientePeriodosExport([FromQuery] GraficoVendasClientePeriodosFiltroDto filtro, CancellationToken ct)
            => File(await _service.ExportClientePeriodosAsync(filtro, ct), Xlsx, "grafico-vendas-cliente-periodos.xlsx");
    }
}
