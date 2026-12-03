using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Tributacao;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    [ApiController]
    [Route("api/tributacao")]
    [Authorize]
    public class TributacaoController : ControllerBase
    {
        private readonly ITributacaoService _service;
        public TributacaoController(ITributacaoService service) => _service = service;

        [HttpGet("parametros")]
        [Authorize(Policy = "empresa.read")]
        public async Task<IActionResult> GetParametros(CancellationToken ct)
            => Ok(await _service.GetParametrosAsync(ct));

        [HttpPut("excecoes-produto")]
        [Authorize(Policy = "empresa.update")]
        public async Task<IActionResult> PutExcecoesProduto([FromBody] List<ExcecaoProdutoDto> itens, CancellationToken ct)
        {
            await _service.UpdateExcecoesProdutoAsync(itens, ct);
            return NoContent();
        }

        [HttpGet("mva")]
        [Authorize(Policy = "empresa.read")]
        public async Task<IActionResult> GetMva([FromQuery] string? uf, CancellationToken ct)
            => Ok(await _service.ListMvaAsync(uf, ct));

        [HttpPut("mva")]
        [Authorize(Policy = "empresa.update")]
        public async Task<IActionResult> PutMva([FromBody] List<TributacaoMvaDto> itens, CancellationToken ct)
        {
            await _service.UpdateMvaAsync(itens, ct);
            return NoContent();
        }

        [HttpGet("difal-uf")]
        [Authorize(Policy = "empresa.read")]
        public async Task<IActionResult> GetDifalUf(CancellationToken ct)
            => Ok(await _service.ListDifalUfAsync(ct));

        [HttpPut("difal-uf")]
        [Authorize(Policy = "empresa.update")]
        public async Task<IActionResult> PutDifalUf([FromBody] List<TributacaoDifalUfDto> itens, CancellationToken ct)
        {
            await _service.UpdateDifalUfAsync(itens, ct);
            return NoContent();
        }

        [HttpGet("ibscbs-aliquotas")]
        [Authorize(Policy = "empresa.read")]
        public async Task<IActionResult> GetIbsCbsAliquotas(CancellationToken ct)
            => Ok(await _service.ListIbsCbsAliquotasAsync(ct));

        [HttpPut("ibscbs-aliquotas")]
        [Authorize(Policy = "empresa.update")]
        public async Task<IActionResult> PutIbsCbsAliquotas([FromBody] List<TributacaoIbsCbsAliquotaDto> itens, CancellationToken ct)
        {
            await _service.UpdateIbsCbsAliquotasAsync(itens, ct);
            return NoContent();
        }

        [HttpGet("simples-aliquotas")]
        [Authorize(Policy = "empresa.read")]
        public async Task<IActionResult> GetSimplesAliquotas([FromQuery] int? ano, CancellationToken ct)
            => Ok(await _service.ListSimplesAliquotasAsync(ano, ct));

        [HttpPut("simples-aliquotas")]
        [Authorize(Policy = "empresa.update")]
        public async Task<IActionResult> PutSimplesAliquotas([FromBody] List<TributacaoSimplesAliquotaDto> itens, CancellationToken ct)
        {
            await _service.UpdateSimplesAliquotasAsync(itens, ct);
            return NoContent();
        }

        [HttpGet("st-clientes")]
        [Authorize(Policy = "empresa.read")]
        public async Task<IActionResult> GetClientesSt(CancellationToken ct)
            => Ok(await _service.GetClientesStAsync(ct));

        [HttpPut("st-clientes")]
        [Authorize(Policy = "empresa.update")]
        public async Task<IActionResult> PutClientesSt([FromBody] TributacaoClientesStDto dto, CancellationToken ct)
        {
            await _service.UpdateClientesStAsync(dto, ct);
            return NoContent();
        }
    }
}
