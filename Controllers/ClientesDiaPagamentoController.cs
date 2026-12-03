using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Controllers.Filters;
using GrupoTecnofix_Api.Dtos.ClienteDiaPagamento;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    [ApiController]
    [Route("clientes-dia-pagamento")]
    [Authorize]
    public class ClientesDiaPagamentoController : ControllerBase
    {
        private readonly IClientesDiaPagamentoService _service;

        public ClientesDiaPagamentoController(IClientesDiaPagamentoService service) => _service = service;

        /// <summary>200 com o dia cadastrado ou 204 quando o cliente nao tem dia de pagamento.</summary>
        [Authorize(Policy = "financeiro.cadastros.read")]
        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] int idCliente, CancellationToken ct)
        {
            var dto = await _service.GetAsync(idCliente, ct);
            return dto is null ? NoContent() : Ok(dto);
        }

        [Authorize(Policy = "financeiro.cadastros.update")]
        [NotFoundOnMissing]
        [HttpPut("{idCliente:int}")]
        public async Task<IActionResult> Put(int idCliente, [FromBody] ClienteDiaPagamentoUpdateDto dto, CancellationToken ct)
        {
            await _service.UpsertAsync(idCliente, dto, ct);
            return NoContent();
        }

        [Authorize(Policy = "financeiro.cadastros.update")]
        [NotFoundOnMissing]
        [HttpDelete("{idCliente:int}")]
        public async Task<IActionResult> Delete(int idCliente, CancellationToken ct)
        {
            await _service.DeleteAsync(idCliente, ct);
            return NoContent();
        }
    }
}
