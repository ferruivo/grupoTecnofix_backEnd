using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    /// <summary>Estoque Valorizado e Lotes por Grupo. Controller proprio no prefixo "relatorios".</summary>
    [ApiController]
    [Route("relatorios")]
    [Authorize]
    public class RelatoriosEstoqueValorizadoController : ControllerBase
    {
        private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        private readonly IEstoqueValorizadoService _service;

        public RelatoriosEstoqueValorizadoController(IEstoqueValorizadoService service) => _service = service;

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("estoque-valorizado")]
        public async Task<IActionResult> Valorizado([FromQuery] EstoqueValorizadoFiltroDto filtro, CancellationToken ct)
            => Ok(await _service.GetValorizadoAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("estoque-valorizado/export")]
        public async Task<IActionResult> ValorizadoExport([FromQuery] EstoqueValorizadoFiltroDto filtro, CancellationToken ct)
            => File(await _service.ExportValorizadoAsync(filtro, ct), Xlsx, "estoque-valorizado.xlsx");

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("lotes-por-grupo")]
        public async Task<IActionResult> LotesPorGrupo([FromQuery] string? grupo, CancellationToken ct)
            => Ok(await _service.GetLotesPorGrupoAsync(grupo, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("lotes-por-grupo/export")]
        public async Task<IActionResult> LotesPorGrupoExport([FromQuery] string? grupo, CancellationToken ct)
            => File(await _service.ExportLotesPorGrupoAsync(grupo, ct), Xlsx, "lotes-por-grupo.xlsx");
    }
}
