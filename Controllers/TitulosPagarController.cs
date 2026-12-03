using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Controllers.Filters;
using GrupoTecnofix_Api.Dtos.TituloPagar;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    [ApiController]
    [Authorize]
    public class TitulosPagarController : ControllerBase
    {
        private readonly ITitulosPagarService _service;

        public TitulosPagarController(ITitulosPagarService service) => _service = service;

        private static TituloPagarFiltro Filtro(string? search, string? status, int? idFornecedor, bool? foraDoFluxo,
            bool vencidas, int? aVencer, DateOnly? vencimentoDe, DateOnly? vencimentoAte)
            => new()
            {
                Search = search, Status = status, IdFornecedor = idFornecedor, ForaDoFluxo = foraDoFluxo,
                Vencidas = vencidas, AVencerDias = aVencer, VencimentoDe = vencimentoDe, VencimentoAte = vencimentoAte
            };

        // ---- Titulos ----

        [Authorize(Policy = "financeiro.pagar.read")]
        [HttpGet("titulos-pagar")]
        public async Task<IActionResult> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null,
            [FromQuery] string? status = null, [FromQuery] int? idFornecedor = null, [FromQuery] bool? foraDoFluxo = null,
            [FromQuery] bool vencidas = false, [FromQuery] int? aVencer = null,
            [FromQuery] DateOnly? vencimentoDe = null, [FromQuery] DateOnly? vencimentoAte = null, CancellationToken ct = default)
            => Ok(await _service.GetPagedAsync(page, pageSize, Filtro(search, status, idFornecedor, foraDoFluxo, vencidas, aVencer, vencimentoDe, vencimentoAte), ct));

        [Authorize(Policy = "financeiro.pagar.read")]
        [HttpGet("titulos-pagar/{id:int}")]
        public async Task<IActionResult> GetById(int id, CancellationToken ct)
            => Ok(await _service.GetByIdAsync(id, ct));

        [Authorize(Policy = "financeiro.pagar.create")]
        [NotFoundOnMissing]
        [HttpPost("titulos-pagar")]
        public async Task<IActionResult> Create([FromBody] TituloPagarCreateDto dto, CancellationToken ct)
        {
            var id = await _service.CreateAsync(dto, ct);
            return CreatedAtAction(nameof(GetById), new { id }, new { id });
        }

        [Authorize(Policy = "financeiro.pagar.update")]
        [NotFoundOnMissing]
        [HttpPut("titulos-pagar/{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] TituloPagarUpdateDto dto, CancellationToken ct)
        {
            await _service.UpdateAsync(id, dto, ct);
            return NoContent();
        }

        [Authorize(Policy = "financeiro.pagar.delete")]
        [NotFoundOnMissing]
        [HttpDelete("titulos-pagar/{id:int}")]
        public async Task<IActionResult> Cancel(int id, CancellationToken ct)
        {
            await _service.CancelAsync(id, ct);
            return NoContent();
        }

        [Authorize(Policy = "financeiro.pagar.read")]
        [HttpPost("titulos-pagar/export")]
        public async Task<IActionResult> Export([FromQuery] string? search = null, [FromQuery] string? status = null,
            [FromQuery] int? idFornecedor = null, [FromQuery] bool? foraDoFluxo = null,
            [FromQuery] bool vencidas = false, [FromQuery] int? aVencer = null, CancellationToken ct = default)
        {
            var bytes = await _service.ExportListToExcelAsync(Filtro(search, status, idFornecedor, foraDoFluxo, vencidas, aVencer, null, null), ct);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "titulos-pagar.xlsx");
        }

        // ---- Parcelas / baixa ----

        [Authorize(Policy = "financeiro.pagar.read")]
        [HttpGet("parcelas-pagar")]
        public async Task<IActionResult> GetParcelas([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null,
            [FromQuery] string? status = null, [FromQuery] int? idFornecedor = null, [FromQuery] bool? foraDoFluxo = null,
            [FromQuery] bool vencidas = false, [FromQuery] int? aVencer = null,
            [FromQuery] DateOnly? vencimentoDe = null, [FromQuery] DateOnly? vencimentoAte = null, CancellationToken ct = default)
            => Ok(await _service.GetParcelasPagedAsync(page, pageSize, Filtro(search, status, idFornecedor, foraDoFluxo, vencidas, aVencer, vencimentoDe, vencimentoAte), ct));

        [Authorize(Policy = "financeiro.pagar.read")]
        [HttpGet("parcelas-pagar/{id:int}/baixas")]
        public async Task<IActionResult> GetBaixas(int id, CancellationToken ct)
            => Ok(await _service.GetBaixasAsync(id, ct));

        [Authorize(Policy = "financeiro.baixar")]
        [NotFoundOnMissing]
        [HttpPost("parcelas-pagar/{id:int}/baixar")]
        public async Task<IActionResult> Baixar(int id, [FromBody] BaixaPagarDto dto, CancellationToken ct)
        {
            await _service.BaixarAsync(id, dto, ct);
            return NoContent();
        }

        [Authorize(Policy = "financeiro.baixar")]
        [NotFoundOnMissing]
        [HttpPost("parcelas-pagar/baixar-lote")]
        public async Task<IActionResult> BaixarLote([FromBody] BaixaLotePagarDto dto, CancellationToken ct)
        {
            await _service.BaixarLoteAsync(dto.IdsParcela, dto.DataPagamento, dto.IdContaBancaria, ct);
            return NoContent();
        }

        [Authorize(Policy = "financeiro.estornar")]
        [NotFoundOnMissing]
        [HttpPost("baixas-pagar/{id:int}/estornar")]
        public async Task<IActionResult> Estornar(int id, [FromBody] EstornoPagarDto dto, CancellationToken ct)
        {
            await _service.EstornarAsync(id, dto.Motivo, ct);
            return NoContent();
        }
    }
}
