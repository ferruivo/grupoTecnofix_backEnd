using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    /// <summary>Markup (periodo/anual) e Clientes por Localidade. Controller proprio no prefixo "relatorios" (evita conflito com os demais).</summary>
    [ApiController]
    [Route("relatorios")]
    [Authorize]
    public class RelatoriosMarkupLocalidadeController : ControllerBase
    {
        private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        private readonly IMarkupService _markup;
        private readonly IClientesLocalidadeService _localidade;

        public RelatoriosMarkupLocalidadeController(IMarkupService markup, IClientesLocalidadeService localidade)
        {
            _markup = markup;
            _localidade = localidade;
        }

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("markup")]
        public async Task<IActionResult> Markup([FromQuery] MarkupFiltroDto filtro, CancellationToken ct)
            => Ok(await _markup.GetPeriodoAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("markup/export")]
        public async Task<IActionResult> MarkupExport([FromQuery] MarkupFiltroDto filtro, CancellationToken ct)
            => File(await _markup.ExportPeriodoAsync(filtro, ct), Xlsx, "markup.xlsx");

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("markup-anual")]
        public async Task<IActionResult> MarkupAnual([FromQuery] MarkupAnualFiltroDto filtro, CancellationToken ct)
            => Ok(await _markup.GetAnualAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("markup-anual/export")]
        public async Task<IActionResult> MarkupAnualExport([FromQuery] MarkupAnualFiltroDto filtro, CancellationToken ct)
            => File(await _markup.ExportAnualAsync(filtro, ct), Xlsx, "markup-anual.xlsx");

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("clientes-localidade")]
        public async Task<IActionResult> ClientesLocalidade([FromQuery] ClientesLocalidadeFiltroDto filtro, CancellationToken ct)
            => Ok(await _localidade.GetAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("clientes-localidade/export")]
        public async Task<IActionResult> ClientesLocalidadeExport([FromQuery] ClientesLocalidadeFiltroDto filtro, CancellationToken ct)
            => File(await _localidade.ExportAsync(filtro, ct), Xlsx, "clientes-localidade.xlsx");
    }
}
