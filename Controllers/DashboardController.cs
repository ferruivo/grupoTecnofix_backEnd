using GrupoTecnofix_Api.BLL.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrupoTecnofix_Api.Controllers
{
    [ApiController]
    [Route("dashboard")]
    [Authorize]
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService _service;

        public DashboardController(IDashboardService service) => _service = service;

        [HttpGet("resumo")]
        public async Task<IActionResult> Resumo(CancellationToken ct = default)
            => Ok(await _service.GetResumoAsync(ct));
    }
}
