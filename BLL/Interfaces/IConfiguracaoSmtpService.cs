using GrupoTecnofix_Api.Dtos.Configuracoes;

namespace GrupoTecnofix_Api.BLL.Interfaces
{
    public interface IConfiguracaoSmtpService
    {
        Task<SmtpConfigDto> GetAsync(CancellationToken ct);
        Task<SmtpConfigDto> SalvarAsync(SmtpConfigUpdateDto dto, CancellationToken ct);
        Task TestarAsync(string? destinatario, CancellationToken ct);
        /// <summary>Config com senha descriptografada (uso interno). Null se não configurada.</summary>
        Task<SmtpSettings?> ObterParaEnvioAsync(CancellationToken ct);
    }

    public interface IEmailService
    {
        /// <summary>Envia e-mail HTML com a config SMTP salva. Lança BadRequestException em falha.</summary>
        Task EnviarAsync(string destinatario, string assunto, string html, CancellationToken ct);
    }
}
