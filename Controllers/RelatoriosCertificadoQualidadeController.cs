using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    /// <summary>Certificado de Qualidade por Nota Fiscal (prefixo "relatorios"; controller proprio para evitar conflito de merge).</summary>
    [ApiController]
    [Route("relatorios")]
    [Authorize]
    public class RelatoriosCertificadoQualidadeController : ControllerBase
    {
        private readonly ICertificadoQualidadeService _service;

        public RelatoriosCertificadoQualidadeController(ICertificadoQualidadeService service) => _service = service;

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("certificado-qualidade")]
        public async Task<IActionResult> Get([FromQuery] CertificadoQualidadeFiltroDto filtro, CancellationToken ct)
            => Ok(await _service.GetAsync(filtro, ct));

        [Authorize(Policy = "relatorios.read")]
        [HttpGet("certificado-qualidade/pdf")]
        public async Task<IActionResult> Pdf([FromQuery] CertificadoQualidadeFiltroDto filtro, CancellationToken ct)
        {
            var bytes = await _service.GetPdfAsync(filtro, ct);
            return File(bytes, "application/pdf", "certificado-qualidade.pdf");
        }
    }
}
