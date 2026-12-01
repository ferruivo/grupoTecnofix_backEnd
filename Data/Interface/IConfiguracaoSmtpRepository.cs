using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Data.Interface
{
    public interface IConfiguracaoSmtpRepository
    {
        Task<ConfiguracaoSmtp?> GetAsync(CancellationToken ct);
        Task UpsertAsync(ConfiguracaoSmtp cfg, CancellationToken ct);
    }
}
