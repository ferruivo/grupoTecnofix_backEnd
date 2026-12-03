using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Controllers.Filters;
using GrupoTecnofix_Api.Dtos.TituloReceber;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    [ApiController]
    [Authorize]
    public class TitulosReceberController : ControllerBase
    {
        private readonly ITitulosReceberService _service;

        public TitulosReceberController(ITitulosReceberService service) => _service = service;

        // ---- Titulos ----

        [Authorize(Policy = "financeiro.receber.read")]
        [HttpGet("titulos-receber")]
        public async Task<IActionResult> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] string? status = null, CancellationToken ct = default)
            => Ok(await _service.GetPagedAsync(page, pageSize, search, status, ct));

        [Authorize(Policy = "financeiro.receber.read")]
        [HttpGet("titulos-receber/{id:int}")]
        public async Task<IActionResult> GetById(int id, CancellationToken ct)
            => Ok(await _service.GetByIdAsync(id, ct));

        [Authorize(Policy = "financeiro.receber.create")]
        [NotFoundOnMissing]
        [HttpPost("titulos-receber")]
        public async Task<IActionResult> Create([FromBody] TituloReceberCreateDto dto, CancellationToken ct)
        {
            var id = await _service.CreateAsync(dto, ct);
            return CreatedAtAction(nameof(GetById), new { id }, new { id });
        }

        [Authorize(Policy = "financeiro.receber.update")]
        [NotFoundOnMissing]
        [HttpPut("titulos-receber/{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] TituloReceberUpdateDto dto, CancellationToken ct)
        {
            await _service.UpdateAsync(id, dto, ct);
            return NoContent();
        }

        [Authorize(Policy = "financeiro.receber.delete")]
        [NotFoundOnMissing]
        [HttpDelete("titulos-receber/{id:int}")]
        public async Task<IActionResult> Cancel(int id, CancellationToken ct)
        {
            await _service.CancelAsync(id, ct);
            return NoContent();
        }

        [Authorize(Policy = "financeiro.receber.read")]
        [HttpPost("titulos-receber/export")]
        public async Task<IActionResult> Export([FromQuery] string? search = null, [FromQuery] string? status = null, CancellationToken ct = default)
        {
            var bytes = await _service.ExportListToExcelAsync(search, status, ct);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "titulos-receber.xlsx");
        }

        // ---- Parcelas / baixa ----

        [Authorize(Policy = "financeiro.receber.read")]
        [HttpGet("parcelas-receber")]
        public async Task<IActionResult> GetParcelas([FromQuery] int page = 1, [FromQuery] int pageSize = 20,
            [FromQuery] int? idCliente = null, [FromQuery] string? status = null,
            [FromQuery] DateOnly? vencimentoDe = null, [FromQuery] DateOnly? vencimentoAte = null, CancellationToken ct = default)
            => Ok(await _service.GetParcelasPagedAsync(page, pageSize, idCliente, status, vencimentoDe, vencimentoAte, ct));

        [Authorize(Policy = "financeiro.receber.read")]
        [HttpGet("parcelas-receber/{id:int}/baixas")]
        public async Task<IActionResult> GetBaixas(int id, CancellationToken ct)
            => Ok(await _service.GetBaixasAsync(id, ct));

        [Authorize(Policy = "financeiro.receber.read")]
        [HttpGet("parcelas-receber/{id:int}/sugestao")]
        public async Task<IActionResult> Sugestao(int id, [FromQuery] DateOnly dataPagamento, CancellationToken ct)
            => Ok(new { valorSugerido = await _service.CalcularSugestaoAsync(id, dataPagamento, ct) });

        [Authorize(Policy = "financeiro.baixar")]
        [NotFoundOnMissing]
        [HttpPost("parcelas-receber/{id:int}/baixar")]
        public async Task<IActionResult> Baixar(int id, [FromBody] BaixaReceberDto dto, CancellationToken ct)
        {
            await _service.BaixarAsync(id, dto, ct);
            return NoContent();
        }

        [Authorize(Policy = "financeiro.baixar")]
        [NotFoundOnMissing]
        [HttpPost("parcelas-receber/baixar-lote")]
        public async Task<IActionResult> BaixarLote([FromBody] BaixaLoteDto dto, CancellationToken ct)
        {
            await _service.BaixarLoteAsync(dto.IdsParcela, dto.DataPagamento, dto.IdContaBancaria, ct);
            return NoContent();
        }

        [Authorize(Policy = "financeiro.estornar")]
        [NotFoundOnMissing]
        [HttpPost("baixas-receber/{id:int}/estornar")]
        public async Task<IActionResult> Estornar(int id, [FromBody] EstornoDto dto, CancellationToken ct)
        {
            await _service.EstornarAsync(id, dto.Motivo, ct);
            return NoContent();
        }
    }
}
