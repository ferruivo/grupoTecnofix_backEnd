using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Configuracoes;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.AspNetCore.DataProtection;
using System.Net.Mail;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class ConfiguracaoSmtpService : IConfiguracaoSmtpService
    {
        private const string Purpose = "GrupoTecnofix.ConfiguracaoSmtp.Senha.v1";

        private readonly IConfiguracaoSmtpRepository _repo;
        private readonly IDataProtector _protector;
        private readonly ICurrentUserService _user;
        private readonly IServiceProvider _sp;
        private readonly ILogger<ConfiguracaoSmtpService> _log;

        // IEmailService é resolvido sob demanda para evitar dependência circular (EmailService -> IConfiguracaoSmtpService).
        public ConfiguracaoSmtpService(
            IConfiguracaoSmtpRepository repo,
            IDataProtectionProvider dp,
            ICurrentUserService user,
            IServiceProvider sp,
            ILogger<ConfiguracaoSmtpService> log)
        {
            _repo = repo;
            _protector = dp.CreateProtector(Purpose);
            _user = user;
            _sp = sp;
            _log = log;
        }

        public async Task<SmtpConfigDto> GetAsync(CancellationToken ct)
            => ToDto(await _repo.GetAsync(ct));

        public async Task<SmtpConfigDto> SalvarAsync(SmtpConfigUpdateDto dto, CancellationToken ct)
        {
            var host = dto.Host?.Trim();
            var remetente = dto.RemetenteEmail?.Trim();
            var url = dto.UrlBaseFront?.Trim();

            if (string.IsNullOrWhiteSpace(host)) throw new BadRequestException("Host é obrigatório.");
            if (host.Length > 200) throw new BadRequestException("Host muito longo.");
            if (dto.Porta < 1 || dto.Porta > 65535) throw new BadRequestException("Porta inválida.");
            if (!EmailValido(remetente)) throw new BadRequestException("E-mail do remetente inválido.");
            if (string.IsNullOrWhiteSpace(url)
                || !Uri.TryCreate(url, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new BadRequestException("URL base do front inválida (use http:// ou https://).");
            if (url.Length > 300) throw new BadRequestException("URL base do front muito longa.");

            var atual = await _repo.GetAsync(ct);

            var senhaCript = string.IsNullOrEmpty(dto.Senha)
                ? atual?.SenhaCript
                : _protector.Protect(dto.Senha);

            var cfg = new ConfiguracaoSmtp
            {
                Host = host,
                Porta = dto.Porta,
                UsarSsl = dto.UsarSsl,
                Usuario = string.IsNullOrWhiteSpace(dto.Usuario) ? null : dto.Usuario.Trim(),
                SenhaCript = senhaCript,
                RemetenteEmail = remetente!,
                RemetenteNome = string.IsNullOrWhiteSpace(dto.RemetenteNome) ? null : dto.RemetenteNome.Trim(),
                UrlBaseFront = url.TrimEnd('/'),
                DataAlteracao = DateTime.UtcNow,
                IdUsuarioAlteracao = _user.GetUsuarioLogadoId()
            };

            await _repo.UpsertAsync(cfg, ct);
            return ToDto(cfg);
        }

        public async Task TestarAsync(string? destinatario, CancellationToken ct)
        {
            var dest = destinatario?.Trim();
            if (!EmailValido(dest))
                throw new BadRequestException("Destinatário inválido.");

            var email = _sp.GetRequiredService<IEmailService>();
            await email.EnviarAsync(
                dest!,
                "Teste de configuração SMTP - Grupo Tecnofix",
                "<p>Este é um e-mail de teste da configuração SMTP do ERP Grupo Tecnofix.</p><p>Se você recebeu esta mensagem, a configuração está funcionando.</p>",
                ct);
        }

        public async Task<SmtpSettings?> ObterParaEnvioAsync(CancellationToken ct)
        {
            var c = await _repo.GetAsync(ct);
            if (c is null || string.IsNullOrWhiteSpace(c.Host)) return null;

            string? senha = null;
            if (!string.IsNullOrEmpty(c.SenhaCript))
            {
                try { senha = _protector.Unprotect(c.SenhaCript); }
                catch (Exception ex)
                {
                    _log.LogError("Falha ao descriptografar a senha SMTP ({Tipo}). Regrave a senha na configuração.", ex.GetType().Name);
                    throw new BadRequestException("Não foi possível ler a senha SMTP salva. Informe a senha novamente na configuração.");
                }
            }

            return new SmtpSettings(c.Host, c.Porta, c.UsarSsl, c.Usuario, senha,
                c.RemetenteEmail, c.RemetenteNome, c.UrlBaseFront);
        }

        private static SmtpConfigDto ToDto(ConfiguracaoSmtp? c)
            => c is null
                ? new SmtpConfigDto("", 587, true, null, false, "", null, "")
                : new SmtpConfigDto(c.Host, c.Porta, c.UsarSsl, c.Usuario,
                    !string.IsNullOrEmpty(c.SenhaCript), c.RemetenteEmail, c.RemetenteNome, c.UrlBaseFront);

        private static bool EmailValido(string? e)
        {
            if (string.IsNullOrWhiteSpace(e) || e.Length > 200) return false;
            return MailAddress.TryCreate(e, out var m) && m.Address == e;
        }
    }
}
