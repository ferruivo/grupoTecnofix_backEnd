using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    /// <summary>Atraso de fornecedores (prefixo "relatorios"; controller proprio para evitar conflito de merge).</summary>
    [ApiController]
    [Route("relatorios")]
    [Authorize]
    public class RelatoriosAtrasoFornecedorController : ControllerBase
    {
        private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        private readonly IAtrasoFornecedorService _service;

        public RelatoriosAtrasoFornecedorController(IAtrasoFornecedorService service) => _service = service;

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("atraso-fornecedor")]
        public async Task<IActionResult> Geral([FromQuery] AtrasoFornecedorFiltroDto filtro, CancellationToken ct)
            => Ok(await _service.GetGeralAsync(filtro, ct));

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("atraso-fornecedor/individual")]
        public async Task<IActionResult> Individual([FromQuery] AtrasoFornecedorFiltroDto filtro, CancellationToken ct)
            => Ok(await _service.GetIndividualAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("atraso-fornecedor/export")]
        public async Task<IActionResult> Export([FromQuery] AtrasoFornecedorFiltroDto filtro, CancellationToken ct)
            => File(await _service.ExportAsync(filtro, ct), Xlsx, filtro.Individual ? "atraso-fornecedor-individual.xlsx" : "atraso-fornecedor.xlsx");
    }
}
