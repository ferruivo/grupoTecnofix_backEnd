using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    /// <summary>Relatorios de compras: pendencia de compras e devolucoes de compra (prefixo "relatorios"; controller proprio).</summary>
    [ApiController]
    [Route("relatorios")]
    [Authorize]
    public class RelatoriosComprasController : ControllerBase
    {
        private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        private readonly IPendenciaComprasService _pendencia;
        private readonly IDevolucaoComprasService _devolucao;

        public RelatoriosComprasController(IPendenciaComprasService pendencia, IDevolucaoComprasService devolucao)
        {
            _pendencia = pendencia;
            _devolucao = devolucao;
        }

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("pendencia-compras")]
        public async Task<IActionResult> PendenciaCompras([FromQuery] PendenciaComprasFiltroDto filtro, CancellationToken ct)
            => Ok(await _pendencia.GetAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("pendencia-compras/export")]
        public async Task<IActionResult> PendenciaComprasExport([FromQuery] PendenciaComprasFiltroDto filtro, CancellationToken ct)
            => File(await _pendencia.ExportAsync(filtro, ct), Xlsx, "pendencia-compras.xlsx");

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("devolucao-compras")]
        public async Task<IActionResult> DevolucaoCompras([FromQuery] DevolucaoComprasFiltroDto filtro, CancellationToken ct)
            => Ok(await _devolucao.GetAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("devolucao-compras/export")]
        public async Task<IActionResult> DevolucaoComprasExport([FromQuery] DevolucaoComprasFiltroDto filtro, CancellationToken ct)
            => File(await _devolucao.ExportAsync(filtro, ct), Xlsx, "devolucao-compras.xlsx");
    }
}
