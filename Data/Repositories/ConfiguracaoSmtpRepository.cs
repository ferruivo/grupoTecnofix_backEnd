using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class ConfiguracaoSmtpRepository : IConfiguracaoSmtpRepository
    {
        public const int IdUnico = 1;
        private readonly AppDbContext _db;

        public ConfiguracaoSmtpRepository(AppDbContext db) => _db = db;

        public Task<ConfiguracaoSmtp?> GetAsync(CancellationToken ct)
            => _db.ConfiguracaoSmtps.AsNoTracking()
                .FirstOrDefaultAsync(x => x.IdConfiguracaoSmtp == IdUnico, ct);

        public async Task UpsertAsync(ConfiguracaoSmtp cfg, CancellationToken ct)
        {
            var atual = await _db.ConfiguracaoSmtps.FirstOrDefaultAsync(x => x.IdConfiguracaoSmtp == IdUnico, ct);
            if (atual is null)
            {
                cfg.IdConfiguracaoSmtp = IdUnico;
                _db.ConfiguracaoSmtps.Add(cfg);
            }
            else
            {
                atual.Host = cfg.Host;
                atual.Porta = cfg.Porta;
                atual.UsarSsl = cfg.UsarSsl;
                atual.Usuario = cfg.Usuario;
                atual.SenhaCript = cfg.SenhaCript;
                atual.RemetenteEmail = cfg.RemetenteEmail;
                atual.RemetenteNome = cfg.RemetenteNome;
                atual.UrlBaseFront = cfg.UrlBaseFront;
                atual.DataAlteracao = cfg.DataAlteracao;
                atual.IdUsuarioAlteracao = cfg.IdUsuarioAlteracao;
            }
            await _db.SaveChangesAsync(ct);
        }
    }
}
