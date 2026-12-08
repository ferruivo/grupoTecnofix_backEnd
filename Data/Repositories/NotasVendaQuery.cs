using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    /// <summary>
    /// Base comum dos relatorios de vendas (segmento / estado / cliente). Mesma regra de "NF de venda" do
    /// FechamentoNotaRepository: Status = AUTORIZADA (legado: status 'N'), TipoMovimento = SAIDA,
    /// destinatario do tipo cliente (nulo/""/C/CLIENTE) e, quando somenteVendas, Cfop.Venda = 'S' via
    /// NotaFiscal.IdNaturezaOperacao -> Cfop.IdCfop (legado: nat.venda='S').
    /// </summary>
    internal static class NotasVendaQuery
    {
        public static IQueryable<NotaFiscal> Notas(AppDbContext db, bool somenteVendas, DateOnly? ini, DateOnly? fim)
        {
            var q = db.NotaFiscals.AsNoTracking()
                .Where(n => n.Status == "AUTORIZADA" && (n.TipoMovimento == "SAIDA" || n.TipoMovimento == "S") && n.IdDestinatario != null
                    && (n.TipoDestinatario == null || n.TipoDestinatario == "" || n.TipoDestinatario == "C" || n.TipoDestinatario == "CLIENTE"));
            if (ini.HasValue) q = q.Where(n => n.DataEmissao >= ini.Value);
            if (fim.HasValue) q = q.Where(n => n.DataEmissao <= fim.Value);
            if (somenteVendas)
                q = q.Where(n => db.Cfops.Any(cf => cf.IdCfop == n.IdNaturezaOperacao && cf.Venda == "S"));
            return q;
        }

        public static DateOnly? Dia(DateTime? d) => d.HasValue ? DateOnly.FromDateTime(d.Value) : null;
    }
}
