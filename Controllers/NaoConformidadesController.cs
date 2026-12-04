using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.NaoConformidade;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    [ApiController]
    [Route("nao-conformidades")]
    [Authorize]
    public class NaoConformidadesController : ControllerBase
    {
        private readonly INaoConformidadeService _service;

        public NaoConformidadesController(INaoConformidadeService service) => _service = service;

        [Authorize(Policy = "naoconformidades.read")]
        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] NaoConformidadeFiltro? filtro = null, CancellationToken ct = default)
            => Ok(await _service.GetPagedAsync(page, pageSize, filtro ?? new NaoConformidadeFiltro(), ct));

        [Authorize(Policy = "naoconformidades.read")]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id, CancellationToken ct)
            => Ok(await _service.GetByIdAsync(id, ct));

        [Authorize(Policy = "naoconformidades.create")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] NaoConformidadeCreateDto dto, CancellationToken ct)
        {
            var id = await _service.CreateAsync(dto, ct);
            return CreatedAtAction(nameof(GetById), new { id }, new { id });
        }

        [Authorize(Policy = "naoconformidades.update")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] NaoConformidadeUpdateDto dto, CancellationToken ct)
        {
            await _service.UpdateAsync(id, dto, ct);
            return NoContent();
        }

        [Authorize(Policy = "naoconformidades.delete")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            await _service.DeleteAsync(id, ct);
            return NoContent();
        }

        /// <summary>PDF da ficha (mesmo padrão dos demais PDFs: { base64 }).</summary>
        [Authorize(Policy = "naoconformidades.read")]
        [HttpGet("{id:int}/pdf")]
        public async Task<IActionResult> Pdf(int id, CancellationToken ct)
        {
            var bytes = await _service.GeneratePdfAsync(id, ct);
            return Ok(new { base64 = Convert.ToBase64String(bytes) });
        }

        [Authorize(Policy = "naoconformidades.read")]
        [HttpPost("export")]
        public async Task<IActionResult> Export([FromQuery] NaoConformidadeFiltro? filtro = null, CancellationToken ct = default)
        {
            var bytes = await _service.ExportListToExcelAsync(filtro ?? new NaoConformidadeFiltro(), ct);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "nao-conformidades.xlsx");
        }
    }
}
