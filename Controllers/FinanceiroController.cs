using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Financeiro;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("financeiro")]
    public class FinanceiroController : ControllerBase
    {
        private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        private readonly IFluxoFinanceiroService _service;

        public FinanceiroController(IFluxoFinanceiroService service) => _service = service;

        private static FluxoFiltro Fluxo(DateOnly de, DateOnly ate, int? idEmpresa, int? idContaBancaria, bool incluirForaDoFluxo)
            => new() { De = de, Ate = ate, IdEmpresa = idEmpresa, IdContaBancaria = idContaBancaria, IncluirForaDoFluxo = incluirForaDoFluxo };

        private static ResumoTitulosFiltro Resumo(DateOnly? de, DateOnly? ate, int? idParceiro, int? idEmpresa, string? status, bool somenteEmAberto)
            => new() { De = de, Ate = ate, IdParceiro = idParceiro, IdEmpresa = idEmpresa, Status = status, SomenteEmAberto = somenteEmAberto };

        // Fluxo exige as duas permissoes (mostra receber e pagar).
        [Authorize(Policy = "financeiro.receber.read")]
        [Authorize(Policy = "financeiro.pagar.read")]
        [HttpGet("fluxo")]
        public async Task<IActionResult> GetFluxo([FromQuery] DateOnly de, [FromQuery] DateOnly ate, [FromQuery] int? idEmpresa = null,
            [FromQuery] int? idContaBancaria = null, [FromQuery] bool incluirForaDoFluxo = false, CancellationToken ct = default)
            => Ok(await _service.GetAsync(Fluxo(de, ate, idEmpresa, idContaBancaria, incluirForaDoFluxo), ct));

        [Authorize(Policy = "financeiro.receber.read")]
        [Authorize(Policy = "financeiro.pagar.read")]
        [HttpPost("fluxo/export")]
        public async Task<IActionResult> ExportFluxo([FromQuery] DateOnly de, [FromQuery] DateOnly ate, [FromQuery] int? idEmpresa = null,
            [FromQuery] int? idContaBancaria = null, [FromQuery] bool incluirForaDoFluxo = false, CancellationToken ct = default)
            => File(await _service.ExportFluxoToExcelAsync(Fluxo(de, ate, idEmpresa, idContaBancaria, incluirForaDoFluxo), ct), Xlsx, "fluxo-caixa.xlsx");

        // ---- Resumo contas a receber ----

        [Authorize(Policy = "financeiro.receber.read")]
        [HttpGet("resumo-receber/pdf")]
        public async Task<IActionResult> ResumoReceberPdf([FromQuery] DateOnly? de = null, [FromQuery] DateOnly? ate = null, [FromQuery] int? idCliente = null,
            [FromQuery] int? idEmpresa = null, [FromQuery] string? status = null, [FromQuery] bool somenteEmAberto = false, CancellationToken ct = default)
            => File(await _service.ResumoPdfAsync(true, Resumo(de, ate, idCliente, idEmpresa, status, somenteEmAberto), ct), "application/pdf", "resumo-contas-receber.pdf");

        [Authorize(Policy = "financeiro.receber.read")]
        [HttpPost("resumo-receber/export")]
        public async Task<IActionResult> ResumoReceberExport([FromQuery] DateOnly? de = null, [FromQuery] DateOnly? ate = null, [FromQuery] int? idCliente = null,
            [FromQuery] int? idEmpresa = null, [FromQuery] string? status = null, [FromQuery] bool somenteEmAberto = false, CancellationToken ct = default)
            => File(await _service.ResumoExcelAsync(true, Resumo(de, ate, idCliente, idEmpresa, status, somenteEmAberto), ct), Xlsx, "resumo-contas-receber.xlsx");

        // ---- Resumo contas a pagar ----

        [Authorize(Policy = "financeiro.pagar.read")]
        [HttpGet("resumo-pagar/pdf")]
        public async Task<IActionResult> ResumoPagarPdf([FromQuery] DateOnly? de = null, [FromQuery] DateOnly? ate = null, [FromQuery] int? idFornecedor = null,
            [FromQuery] int? idEmpresa = null, [FromQuery] string? status = null, [FromQuery] bool somenteEmAberto = false, CancellationToken ct = default)
            => File(await _service.ResumoPdfAsync(false, Resumo(de, ate, idFornecedor, idEmpresa, status, somenteEmAberto), ct), "application/pdf", "resumo-contas-pagar.pdf");

        [Authorize(Policy = "financeiro.pagar.read")]
        [HttpPost("resumo-pagar/export")]
        public async Task<IActionResult> ResumoPagarExport([FromQuery] DateOnly? de = null, [FromQuery] DateOnly? ate = null, [FromQuery] int? idFornecedor = null,
            [FromQuery] int? idEmpresa = null, [FromQuery] string? status = null, [FromQuery] bool somenteEmAberto = false, CancellationToken ct = default)
            => File(await _service.ResumoExcelAsync(false, Resumo(de, ate, idFornecedor, idEmpresa, status, somenteEmAberto), ct), Xlsx, "resumo-contas-pagar.xlsx");
    }
}
