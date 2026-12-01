using GrupoTecnofix_Api.Auth;
using GrupoTecnofix_Api.Dtos.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using LoginRequestDto = GrupoTecnofix_Api.Dtos.Auth.LoginRequestDto;
using RefreshRequestDto = GrupoTecnofix_Api.Dtos.Auth.RefreshRequestDto;

namespace GrupoTecnofix_Api.Controllers
{
    [ApiController]
    [Route("auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _auth;
        private readonly IPasswordResetService _reset;
        public AuthController(IAuthService auth, IPasswordResetService reset)
        {
            _auth = auth;
            _reset = reset;
        }

        [AllowAnonymous]
        [EnableRateLimiting("esqueci-senha")]
        [HttpPost("esqueci-senha")]
        public async Task<IActionResult> EsqueciSenha([FromBody] EsqueciSenhaRequestDto req, CancellationToken ct)
        {
            await _reset.SolicitarAsync(req.Identificador, ct);
            return Ok(new { message = "Se o cadastro existir, enviaremos as instruções por e-mail." });
        }

        [AllowAnonymous]
        [HttpPost("redefinir-senha")]
        public async Task<IActionResult> RedefinirSenha([FromBody] RedefinirSenhaRequestDto req, CancellationToken ct)
        {
            await _reset.RedefinirAsync(req.Token, req.NovaSenha, ct);
            return Ok(new { message = "Senha redefinida com sucesso." });
        }

        [HttpPost("login")]
        public async Task<ActionResult<TokenResponseDto>> Login([FromBody] LoginRequestDto req)
            => Ok(await _auth.LoginAsync(req.Login, req.Senha, HttpContext));

        [HttpPost("refresh")]
        public async Task<ActionResult<TokenResponseDto>> Refresh([FromBody] RefreshRequestDto req)
            => Ok(await _auth.RefreshAsync(req.RefreshToken, HttpContext));

        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromBody] RefreshRequestDto req)
        {
            await _auth.LogoutAsync(req.RefreshToken);
            return NoContent();
        }
    }

}
