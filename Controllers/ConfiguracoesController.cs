using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Dtos.Configuracoes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    [ApiController]
    [Route("configuracoes/smtp")]
    [Authorize]
    public class ConfiguracoesController : ControllerBase
    {
        private readonly IConfiguracaoSmtpService _service;
        public ConfiguracoesController(IConfiguracaoSmtpService service) => _service = service;

        [Authorize(Policy = "acl.manage")]
        [HttpGet]
        public async Task<IActionResult> Get(CancellationToken ct)
            => Ok(await _service.GetAsync(ct));

        [Authorize(Policy = "acl.manage")]
        [HttpPut]
        public async Task<IActionResult> Put([FromBody] SmtpConfigUpdateDto dto, CancellationToken ct)
            => Ok(await _service.SalvarAsync(dto, ct));

        [Authorize(Policy = "acl.manage")]
        [HttpPost("testar")]
        public async Task<IActionResult> Testar([FromBody] SmtpTestarDto dto, CancellationToken ct)
        {
            await _service.TestarAsync(dto.Destinatario, ct);
            return Ok(new { message = "E-mail de teste enviado." });
        }
    }
}
