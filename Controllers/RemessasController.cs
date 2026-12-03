using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Controllers.Filters;
using GrupoTecnofix_Api.Dtos.Remessa;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    [ApiController]
    [Route("remessas")]
    [Authorize]
    public class RemessasController : ControllerBase
    {
        private readonly IRemessasService _service;

        public RemessasController(IRemessasService service) => _service = service;

        [Authorize(Policy = "financeiro.cobranca.read")]
        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] int? idContaBancaria = null,
            [FromQuery] string? status = null, [FromQuery] DateOnly? de = null, [FromQuery] DateOnly? ate = null, CancellationToken ct = default)
            => Ok(await _service.GetPagedAsync(page, pageSize, idContaBancaria, status, de, ate, ct));

        [Authorize(Policy = "financeiro.cobranca.read")]
        [HttpGet("elegiveis")]
        public async Task<IActionResult> Elegiveis([FromQuery] int idContaBancaria, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
            => Ok(await _service.GetElegiveisPagedAsync(idContaBancaria, page, pageSize, ct));

        [Authorize(Policy = "financeiro.cobranca.read")]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id, CancellationToken ct)
            => Ok(await _service.GetByIdAsync(id, ct));

        [Authorize(Policy = "financeiro.cobranca.read")]
        [HttpGet("{id:int}/arquivo")]
        public async Task<IActionResult> Arquivo(int id, CancellationToken ct)
        {
            var a = await _service.GetArquivoAsync(id, ct);
            return File(a.Conteudo, "application/octet-stream", a.NomeArquivo);
        }

        [Authorize(Policy = "financeiro.cobranca.create")]
        [NotFoundOnMissing]
        [HttpPost]
        public async Task<IActionResult> Gerar([FromBody] RemessaCreateDto dto, CancellationToken ct)
        {
            var r = await _service.GerarAsync(dto.IdContaBancaria, dto.IdsParcela, ct);
            return CreatedAtAction(nameof(GetById), new { id = r.IdRemessa }, r);
        }

        [Authorize(Policy = "financeiro.cobranca.update")]
        [NotFoundOnMissing]
        [HttpPost("{id:int}/cancelar")]
        public async Task<IActionResult> Cancelar(int id, [FromBody] RemessaCancelarDto dto, CancellationToken ct)
        {
            await _service.CancelarAsync(id, dto.Motivo, ct);
            return NoContent();
        }
    }
}
