using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    /// <summary>Movimentacao de estoque (derivada). Controller proprio no prefixo "relatorios" para evitar conflito de merge.</summary>
    [ApiController]
    [Route("relatorios")]
    [Authorize]
    public class RelatoriosMovimentacaoEstoqueController : ControllerBase
    {
        private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        private readonly IMovimentacaoEstoqueService _service;

        public RelatoriosMovimentacaoEstoqueController(IMovimentacaoEstoqueService service) => _service = service;

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("movimentacao-estoque")]
        public async Task<IActionResult> Get([FromQuery] MovimentacaoEstoqueFiltroDto filtro, CancellationToken ct)
            => Ok(await _service.GetAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("movimentacao-estoque/export")]
        public async Task<IActionResult> Export([FromQuery] MovimentacaoEstoqueFiltroDto filtro, CancellationToken ct)
            => File(await _service.ExportAsync(filtro, ct), Xlsx, "movimentacao-estoque.xlsx");
    }
}
