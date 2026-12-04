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
        private readonly IVendasSegmentoService _vendasSegmento;
        private readonly IFaturamentoEstadoService _faturamentoEstado;
        private readonly IFaturamentoClienteService _faturamentoCliente;

        public RelatoriosController(IRelatoriosService service, IFechamentoNotaService fechamentoNota, IVendasSegmentoService vendasSegmento,
            IFaturamentoEstadoService faturamentoEstado, IFaturamentoClienteService faturamentoCliente)
        {
            _service = service;
            _fechamentoNota = fechamentoNota;
            _vendasSegmento = vendasSegmento;
            _faturamentoEstado = faturamentoEstado;
            _faturamentoCliente = faturamentoCliente;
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

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("vendas-segmento")]
        public async Task<IActionResult> VendasSegmento([FromQuery] VendasSegmentoFiltroDto filtro, CancellationToken ct)
            => Ok(await _vendasSegmento.GetAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("vendas-segmento/export")]
        public async Task<IActionResult> VendasSegmentoExport([FromQuery] VendasSegmentoFiltroDto filtro, CancellationToken ct)
            => File(await _vendasSegmento.ExportAsync(filtro, ct), Xlsx, "vendas-segmento.xlsx");

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("faturamento-estado")]
        public async Task<IActionResult> FaturamentoEstado([FromQuery] FaturamentoEstadoFiltroDto filtro, CancellationToken ct)
            => Ok(await _faturamentoEstado.GetAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("faturamento-estado/export")]
        public async Task<IActionResult> FaturamentoEstadoExport([FromQuery] FaturamentoEstadoFiltroDto filtro, CancellationToken ct)
            => File(await _faturamentoEstado.ExportAsync(filtro, ct), Xlsx, "faturamento-estado.xlsx");

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("faturamento-cliente")]
        public async Task<IActionResult> FaturamentoCliente([FromQuery] FaturamentoClienteFiltroDto filtro, CancellationToken ct)
            => Ok(await _faturamentoCliente.GetAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("faturamento-cliente/export")]
        public async Task<IActionResult> FaturamentoClienteExport([FromQuery] FaturamentoClienteFiltroDto filtro, CancellationToken ct)
            => File(await _faturamentoCliente.ExportAsync(filtro, ct), Xlsx, "faturamento-cliente.xlsx");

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
