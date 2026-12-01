using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace GrupoTecnofix_Api.Auth
{
    public class PasswordResetService : IPasswordResetService
    {
        private const string PurposeValue = "pwd-reset";
        private const string AudienceSuffix = ":pwd-reset";
        private const int ValidadeMinutos = 30;
        private const string MsgInvalido = "Link inválido ou expirado.";

        private readonly AppDbContext _db;
        private readonly IConfiguration _cfg;
        private readonly IConfiguracaoSmtpService _smtp;
        private readonly IEmailService _email;
        private readonly ILogger<PasswordResetService> _log;

        public PasswordResetService(
            AppDbContext db,
            IConfiguration cfg,
            IConfiguracaoSmtpService smtp,
            IEmailService email,
            ILogger<PasswordResetService> log)
        {
            _db = db;
            _cfg = cfg;
            _smtp = smtp;
            _email = email;
            _log = log;
        }

        public async Task SolicitarAsync(string? identificador, CancellationToken ct)
        {
            try
            {
                var id = identificador?.Trim();
                if (string.IsNullOrEmpty(id) || id.Length > 150) return;

                var u = await _db.Usuarios.AsNoTracking()
                    .Where(x => x.Ativo && x.Email != null && x.Email != "" && (x.Login == id || x.Email == id))
                    .OrderBy(x => x.Login == id ? 0 : 1)
                    .FirstOrDefaultAsync(ct);
                if (u is null) return;

                var smtp = await _smtp.ObterParaEnvioAsync(ct);
                if (smtp is null || string.IsNullOrWhiteSpace(smtp.UrlBaseFront))
                {
                    _log.LogWarning("Esqueci-senha: SMTP não configurado.");
                    return;
                }

                var token = GerarToken(u);
                var link = $"{smtp.UrlBaseFront.TrimEnd('/')}/redefinir-senha?token={Uri.EscapeDataString(token)}";
                var nome = WebUtility.HtmlEncode(u.NomeExibicao ?? u.NomeCompleto);

                var html =
                    $"<div style=\"font-family:Arial,sans-serif;font-size:14px;color:#222\">" +
                    $"<p>Olá, {nome}.</p>" +
                    $"<p>Recebemos uma solicitação para redefinir a sua senha no ERP Grupo Tecnofix.</p>" +
                    $"<p><a href=\"{WebUtility.HtmlEncode(link)}\" style=\"background:#0f62fe;color:#fff;padding:10px 18px;border-radius:4px;text-decoration:none\">Redefinir senha</a></p>" +
                    $"<p>Este link é válido por {ValidadeMinutos} minutos e só pode ser usado uma vez.</p>" +
                    $"<p>Se você não fez esta solicitação, ignore este e-mail.</p>" +
                    $"</div>";

                await _email.EnviarAsync(u.Email, "Redefinição de senha - Grupo Tecnofix", html, ct);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                // Sem dados sensíveis (sem usuário/e-mail/token).
                _log.LogWarning("Esqueci-senha: falha ao processar solicitação ({Tipo}).", ex.GetType().Name);
            }
        }

        public async Task RedefinirAsync(string? token, string? novaSenha, CancellationToken ct)
        {
            var (idUsuario, fp) = ValidarToken(token);

            ValidarSenhaForte(novaSenha);

            var u = await _db.Usuarios.FirstOrDefaultAsync(x => x.IdUsuario == idUsuario && x.Ativo, ct);
            if (u is null || !CryptographicOperations.FixedTimeEquals(
                    Encoding.ASCII.GetBytes(Fingerprint(u.SenhaHash)), Encoding.ASCII.GetBytes(fp)))
                throw new BadRequestException(MsgInvalido);

            var agora = DateTime.UtcNow;
            u.SenhaHash = BCrypt.Net.BCrypt.HashPassword(novaSenha, workFactor: 11);
            u.DataAlteracao = agora;
            u.IdUsuarioAlteracao = u.IdUsuario;

            var tokens = await _db.TokensAtualizacaos
                .Where(t => t.IdUsuario == u.IdUsuario && t.DataRevogacao == null)
                .ToListAsync(ct);
            foreach (var t in tokens) t.DataRevogacao = agora;

            await _db.SaveChangesAsync(ct);
        }

        // Regra mínima: 8+ caracteres, ao menos uma letra e um número.
        // (UsuariosService não possui regra de senha; reset usa a senha fixa "123456".)
        private static void ValidarSenhaForte(string? s)
        {
            if (string.IsNullOrEmpty(s) || s.Length < 8 || s.Length > 128
                || !s.Any(char.IsLetter) || !s.Any(char.IsDigit))
                throw new BadRequestException("A senha deve ter de 8 a 128 caracteres, com ao menos uma letra e um número.");
        }

        private string GerarToken(Usuario u)
        {
            var jwt = _cfg.GetSection("Jwt");
            var creds = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!)),
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: jwt["Issuer"],
                audience: jwt["Audience"] + AudienceSuffix,
                claims: new[]
                {
                    new Claim(JwtRegisteredClaimNames.Sub, u.IdUsuario.ToString()),
                    new Claim("purpose", PurposeValue),
                    new Claim("fp", Fingerprint(u.SenhaHash))
                },
                expires: DateTime.UtcNow.AddMinutes(ValidadeMinutos),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private (int idUsuario, string fp) ValidarToken(string? token)
        {
            if (string.IsNullOrWhiteSpace(token)) throw new BadRequestException(MsgInvalido);

            var jwt = _cfg.GetSection("Jwt");
            var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
            try
            {
                var principal = handler.ValidateToken(token.Trim(), new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt["Issuer"],
                    ValidateAudience = true,
                    ValidAudience = jwt["Audience"] + AudienceSuffix,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!)),
                    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                }, out _);

                var purpose = principal.FindFirstValue("purpose");
                var sub = principal.FindFirstValue("sub");
                var fp = principal.FindFirstValue("fp");

                if (purpose != PurposeValue || !int.TryParse(sub, out var id) || string.IsNullOrEmpty(fp))
                    throw new BadRequestException(MsgInvalido);

                return (id, fp);
            }
            catch (BadRequestException) { throw; }
            catch (Exception)
            {
                throw new BadRequestException(MsgInvalido);
            }
        }

        private static string Fingerprint(string senhaHash)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(senhaHash)))[..16].ToLowerInvariant();
    }
}
