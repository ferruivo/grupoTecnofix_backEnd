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
        private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        private readonly IRelatoriosService _service;
        private readonly IFechamentoNotaService _fechamentoNota;
        private readonly IEstatisticasVendaService _estatisticas;

        public RelatoriosController(IRelatoriosService service, IFechamentoNotaService fechamentoNota, IEstatisticasVendaService estatisticas)
        {
            _service = service;
            _fechamentoNota = fechamentoNota;
            _estatisticas = estatisticas;
        }

        // Padrao dos novos relatorios: GET (json) com [Authorize(Policy="relatorios.read")] e
        // POST .../export (xlsx) com "relatorios.export"; filtro herda RelatorioFiltroDto via [FromQuery].
        [Authorize(Policy = "relatorios.read")]
        [HttpGet("fechamento-nota")]
        public async Task<IActionResult> FechamentoNota([FromQuery] FechamentoNotaFiltroDto filtro, CancellationToken ct)
            => Ok(await _fechamentoNota.GetAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("fechamento-nota/export")]
        public async Task<IActionResult> FechamentoNotaExport([FromQuery] FechamentoNotaFiltroDto filtro, CancellationToken ct)
            => File(await _fechamentoNota.ExportAsync(filtro, ct), Xlsx, "fechamento-nota.xlsx");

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

        // ---- Estatisticas de vendas (slug: estatisticas) ----
        [Authorize(Policy = "relatorios.read")]
        [HttpGet("estatistica-cliente")]
        public async Task<IActionResult> EstatisticaCliente([FromQuery] EstatisticaClientesFiltroDto filtro, CancellationToken ct)
            => Ok(await _estatisticas.GetPorClienteAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("estatistica-cliente/export")]
        public async Task<IActionResult> EstatisticaClienteExport([FromQuery] EstatisticaClientesFiltroDto filtro, CancellationToken ct)
            => File(await _estatisticas.ExportPorClienteAsync(filtro, ct), Xlsx, "estatistica-cliente.xlsx");

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("estatistica-vendedor")]
        public async Task<IActionResult> EstatisticaVendedor([FromQuery] EstatisticaClientesFiltroDto filtro, CancellationToken ct)
            => Ok(await _estatisticas.GetPorVendedorAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("estatistica-vendedor/export")]
        public async Task<IActionResult> EstatisticaVendedorExport([FromQuery] EstatisticaClientesFiltroDto filtro, CancellationToken ct)
            => File(await _estatisticas.ExportPorVendedorAsync(filtro, ct), Xlsx, "estatistica-vendedor.xlsx");

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("estatistica-periodo")]
        public async Task<IActionResult> EstatisticaPeriodo([FromQuery] EstatisticaPeriodoFiltroDto filtro, CancellationToken ct)
            => Ok(await _estatisticas.GetPorPeriodoAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("estatistica-periodo/export")]
        public async Task<IActionResult> EstatisticaPeriodoExport([FromQuery] EstatisticaPeriodoFiltroDto filtro, CancellationToken ct)
            => File(await _estatisticas.ExportPorPeriodoAsync(filtro, ct), Xlsx, "estatistica-periodo.xlsx");
    }
}
