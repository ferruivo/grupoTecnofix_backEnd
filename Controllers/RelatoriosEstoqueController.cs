using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    /// <summary>Relatorios de estoque: saldo por produto e consulta de lotes (prefixo "relatorios"; controller proprio).</summary>
    [ApiController]
    [Route("relatorios")]
    [Authorize]
    public class RelatoriosEstoqueController : ControllerBase
    {
        private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        private readonly ISaldoEstoqueService _service;

        public RelatoriosEstoqueController(ISaldoEstoqueService service) => _service = service;

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("saldo-estoque")]
        public async Task<IActionResult> Saldo([FromQuery] SaldoEstoqueFiltroDto filtro, CancellationToken ct)
            => Ok(await _service.GetSaldoAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("saldo-estoque/export")]
        public async Task<IActionResult> SaldoExport([FromQuery] SaldoEstoqueFiltroDto filtro, CancellationToken ct)
            => File(await _service.ExportSaldoAsync(filtro, ct), Xlsx, "saldo-estoque.xlsx");

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("consulta-lotes")]
        public async Task<IActionResult> Lotes([FromQuery] ConsultaLoteFiltroDto filtro, CancellationToken ct)
            => Ok(await _service.GetLotesAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("consulta-lotes/export")]
        public async Task<IActionResult> LotesExport([FromQuery] ConsultaLoteFiltroDto filtro, CancellationToken ct)
            => File(await _service.ExportLotesAsync(filtro, ct), Xlsx, "consulta-lotes.xlsx");
    }
}
