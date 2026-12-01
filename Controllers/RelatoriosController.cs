using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    [ApiController]
    [Route("relatorios")]
    [Authorize]
    public class RelatoriosController : ControllerBase
    {
        private readonly IRelatoriosService _service;

        public RelatoriosController(IRelatoriosService service) => _service = service;

        [Authorize(Policy = "pedidosvenda.read")]
        [HttpGet("pedidos-por-cidade")]
        public async Task<IActionResult> PedidosPorCidade([FromQuery] PedidosPorCidadeFiltroDto filtro, CancellationToken ct)
            => Ok(await _service.GetPedidosPorCidadeAsync(filtro, ct));

        [Authorize(Policy = "pedidosvenda.read")]
        [HttpGet("pedidos-por-cidade/{idMunicipio:int}/pedidos")]
        public async Task<IActionResult> PedidosDaCidade(int idMunicipio, [FromQuery] DateTime? dataInicio, [FromQuery] DateTime? dataFim, [FromQuery] int? idVendedor, CancellationToken ct)
        {
            var filtro = new PedidosPorCidadeFiltroDto { DataInicio = dataInicio, DataFim = dataFim, IdVendedor = idVendedor };
            return Ok(await _service.GetPedidosDaCidadeAsync(idMunicipio, filtro, ct));
        }

        [Authorize(Policy = "pedidosvenda.read")]
        [HttpPost("pedidos-por-cidade/export")]
        public async Task<IActionResult> Export([FromQuery] PedidosPorCidadeFiltroDto filtro, CancellationToken ct)
        {
            var bytes = await _service.ExportPedidosPorCidadeAsync(filtro, ct);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "pedidos-por-cidade.xlsx");
        }
    }
}
