using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Controllers.Filters;
using GrupoTecnofix_Api.Dtos.ContaBancaria;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    [ApiController]
    [Route("contas-bancarias")]
    [Authorize]
    public class ContasBancariasController : ControllerBase
    {
        private readonly IContasBancariasService _service;

        public ContasBancariasController(IContasBancariasService service) => _service = service;

        [Authorize(Policy = "financeiro.cadastros.read")]
        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, CancellationToken ct = default)
            => Ok(await _service.GetPagedAsync(page, pageSize, search, ct));

        [Authorize(Policy = "financeiro.cadastros.read")]
        [HttpGet("lookup")]
        public async Task<IActionResult> Lookup([FromQuery] string? search = null, CancellationToken ct = default)
            => Ok(await _service.GetListAsync(search, ct));

        [Authorize(Policy = "financeiro.cadastros.read")]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id, CancellationToken ct)
            => Ok(await _service.GetByIdAsync(id, ct));

        [Authorize(Policy = "financeiro.cadastros.create")]
        [NotFoundOnMissing]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ContaBancariaCreateDto dto, CancellationToken ct)
        {
            var id = await _service.CreateAsync(dto, ct);
            return CreatedAtAction(nameof(GetById), new { id }, new { id });
        }

        [Authorize(Policy = "financeiro.cadastros.update")]
        [NotFoundOnMissing]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] ContaBancariaUpdateDto dto, CancellationToken ct)
        {
            await _service.UpdateAsync(id, dto, ct);
            return NoContent();
        }

        [Authorize(Policy = "financeiro.cobranca.update")]
        [NotFoundOnMissing]
        [HttpPut("{id:int}/sequencia")]
        public async Task<IActionResult> UpdateSequencia(int id, [FromBody] ContaBancariaSequenciaDto dto, CancellationToken ct)
        {
            await _service.UpdateSequenciaRemessaAsync(id, dto.ProximaSequenciaRemessa, ct);
            return NoContent();
        }

        [Authorize(Policy = "financeiro.cadastros.read")]
        [HttpPost("export")]
        public async Task<IActionResult> Export([FromQuery] string? search = null, CancellationToken ct = default)
        {
            var bytes = await _service.ExportListToExcelAsync(search, ct);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "contas-bancarias.xlsx");
        }
    }
}
