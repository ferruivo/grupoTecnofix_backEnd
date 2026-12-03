using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Controllers.Filters;
using GrupoTecnofix_Api.BLL.Services;
using GrupoTecnofix_Api.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    [ApiController]
    [Route("retornos")]
    [Authorize]
    public class RetornosController : ControllerBase
    {
        private readonly IRetornosService _service;

        public RetornosController(IRetornosService service) => _service = service;

        [Authorize(Policy = "financeiro.cobranca.read")]
        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] int? idContaBancaria = null,
            [FromQuery] DateOnly? de = null, [FromQuery] DateOnly? ate = null, CancellationToken ct = default)
            => Ok(await _service.GetPagedAsync(page, pageSize, idContaBancaria, de, ate, ct));

        [Authorize(Policy = "financeiro.cobranca.read")]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id, CancellationToken ct)
            => Ok(await _service.GetByIdAsync(id, ct));

        /// <summary>Upload multipart (campos: arquivo, idContaBancaria). Limite 2 MB (+ folga do multipart).</summary>
        [Authorize(Policy = "financeiro.cobranca.create")]
        [NotFoundOnMissing]
        [HttpPost]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(RetornosService.MaxBytes + 64 * 1024)]
        public async Task<IActionResult> Processar([FromForm] int idContaBancaria, IFormFile arquivo, CancellationToken ct)
        {
            if (arquivo == null || arquivo.Length == 0) throw new BadRequestException("Arquivo de retorno vazio.");
            if (arquivo.Length > RetornosService.MaxBytes) throw new BadRequestException("Arquivo de retorno excede o limite de 2 MB.");
            await using var stream = arquivo.OpenReadStream();
            var r = await _service.ProcessarAsync(idContaBancaria, arquivo.FileName, stream, ct);
            return CreatedAtAction(nameof(GetById), new { id = r.IdRetorno }, r);
        }
    }
}
