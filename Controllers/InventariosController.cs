using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Inventario;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    [ApiController]
    [Route("inventarios")]
    [Authorize]
    public class InventariosController : ControllerBase
    {
        private readonly IInventarioService _service;

        public InventariosController(IInventarioService service) => _service = service;

        [Authorize(Policy = "inventario.read")]
        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] InventarioFiltro? filtro = null, CancellationToken ct = default)
            => Ok(await _service.GetPagedAsync(page, pageSize, filtro ?? new InventarioFiltro(), ct));

        [Authorize(Policy = "inventario.read")]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id, CancellationToken ct)
            => Ok(await _service.GetByIdAsync(id, ct));

        /// <summary>Abre o inventário e fotografa o saldo dos lotes filtrados. Não altera nenhum lote.</summary>
        [Authorize(Policy = "inventario.create")]
        [HttpPost]
        public async Task<IActionResult> Abrir([FromBody] InventarioCreateDto dto, CancellationToken ct)
        {
            var id = await _service.AbrirAsync(dto, ct);
            return CreatedAtAction(nameof(GetById), new { id }, new { id });
        }

        /// <summary>Grava as contagens (não altera lotes).</summary>
        [Authorize(Policy = "inventario.update")]
        [HttpPut("{id:int}/itens")]
        public async Task<IActionResult> GravarContagem(int id, [FromBody] InventarioContagemDto dto, CancellationToken ct)
        {
            await _service.GravarContagemAsync(id, dto, ct);
            return NoContent();
        }

        /// <summary>Confirma: aplica as diferenças nos lotes (transação única) e fecha o inventário.</summary>
        [Authorize(Policy = "inventario.update")]
        [HttpPost("{id:int}/confirmar")]
        public async Task<IActionResult> Confirmar(int id, CancellationToken ct)
            => Ok(await _service.ConfirmarAsync(id, ct));

        [Authorize(Policy = "inventario.update")]
        [HttpPost("{id:int}/abandonar")]
        public async Task<IActionResult> Abandonar(int id, [FromBody] InventarioAbandonarDto? dto, CancellationToken ct)
        {
            await _service.AbandonarAsync(id, dto, ct);
            return NoContent();
        }

        /// <summary>Excel das divergências (contados com diferença).</summary>
        [Authorize(Policy = "inventario.read")]
        [HttpPost("{id:int}/export")]
        public async Task<IActionResult> Export(int id, CancellationToken ct)
        {
            var bytes = await _service.ExportDivergenciasAsync(id, ct);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"inventario-{id}-divergencias.xlsx");
        }
    }
}
