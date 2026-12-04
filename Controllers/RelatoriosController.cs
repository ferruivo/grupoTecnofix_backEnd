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

        public RelatoriosController(IRelatoriosService service, IFechamentoNotaService fechamentoNota)
        {
            _service = service;
            _fechamentoNota = fechamentoNota;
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
        // ---- Faturamento por Fornecedor / Kardex de Venda (services via [FromServices]: sem alterar o construtor) ----
        [Authorize(Policy = "relatorios.read")]
        [HttpGet("faturamento-fornecedor")]
        public async Task<IActionResult> FaturamentoFornecedor([FromQuery] FaturamentoFornecedorFiltroDto filtro, [FromServices] IFaturamentoFornecedorService svc, CancellationToken ct)
            => Ok(await svc.GetAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("faturamento-fornecedor/export")]
        public async Task<IActionResult> FaturamentoFornecedorExport([FromQuery] FaturamentoFornecedorFiltroDto filtro, [FromServices] IFaturamentoFornecedorService svc, CancellationToken ct)
            => File(await svc.ExportAsync(filtro, ct), Xlsx, "faturamento-fornecedor.xlsx");

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("kardex-venda")]
        public async Task<IActionResult> KardexVenda([FromQuery] KardexVendaFiltroDto filtro, [FromServices] IKardexVendaService svc, CancellationToken ct)
            => Ok(await svc.GetAsync(filtro, ct));

        [Authorize(Policy = "relatorios.export")]
        [HttpPost("kardex-venda/export")]
        public async Task<IActionResult> KardexVendaExport([FromQuery] KardexVendaFiltroDto filtro, [FromServices] IKardexVendaService svc, CancellationToken ct)
            => File(await svc.ExportAsync(filtro, ct), Xlsx, "kardex-venda.xlsx");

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
