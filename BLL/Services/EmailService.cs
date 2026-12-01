using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Utils;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguracaoSmtpService _cfg;
        private readonly ILogger<EmailService> _log;

        public EmailService(IConfiguracaoSmtpService cfg, ILogger<EmailService> log)
        {
            _cfg = cfg;
            _log = log;
        }

        public async Task EnviarAsync(string destinatario, string assunto, string html, CancellationToken ct)
        {
            var s = await _cfg.ObterParaEnvioAsync(ct)
                ?? throw new BadRequestException("Configuração SMTP não cadastrada.");

            var msg = new MimeMessage();
            msg.From.Add(new MailboxAddress(s.RemetenteNome ?? s.RemetenteEmail, s.RemetenteEmail));
            msg.To.Add(MailboxAddress.Parse(destinatario));
            msg.Subject = assunto;
            msg.Body = new BodyBuilder { HtmlBody = html }.ToMessageBody();

            var opt = s.Porta == 465 ? SecureSocketOptions.SslOnConnect
                    : s.UsarSsl ? SecureSocketOptions.StartTls
                    : SecureSocketOptions.Auto;

            using var client = new SmtpClient();
            client.Timeout = 20000;
            try
            {
                await client.ConnectAsync(s.Host, s.Porta, opt, ct);
                if (!string.IsNullOrWhiteSpace(s.Usuario))
                    await client.AuthenticateAsync(s.Usuario, s.Senha ?? "", ct);
                await client.SendAsync(msg, ct);
                await client.DisconnectAsync(true, ct);
            }
            catch (OperationCanceledException) { throw; }
            catch (AuthenticationException)
            {
                _log.LogWarning("SMTP: falha de autenticação em {Host}:{Porta}", s.Host, s.Porta);
                throw new BadRequestException("Falha de autenticação no servidor SMTP. Verifique usuário e senha.");
            }
            catch (Exception ex)
            {
                _log.LogWarning("SMTP: falha ao enviar via {Host}:{Porta} ({Tipo})", s.Host, s.Porta, ex.GetType().Name);
                throw new BadRequestException("Falha ao enviar e-mail: " + Sanitizar(ex.Message, s.Senha));
            }
        }

        private static string Sanitizar(string msg, string? senha)
        {
            if (!string.IsNullOrEmpty(senha)) msg = msg.Replace(senha, "***");
            return msg.Length > 300 ? msg[..300] : msg;
        }
    }
}
