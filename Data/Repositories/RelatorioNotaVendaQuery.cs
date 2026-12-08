using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    /// <summary>
    /// Regra compartilhada de "NF de venda" para relatorios (mesma do FechamentoNotaRepository / ReceberGeradorService):
    /// Status = AUTORIZADA (legado: status 'N'), TipoMovimento = SAIDA e, quando somenteVendas,
    /// Cfop.Venda = 'S' via NotaFiscal.IdNaturezaOperacao -> Cfop.IdCfop (legado: nat.venda='S').
    /// Periodo inclusivo por DataEmissao.
    /// </summary>
    public static class RelatorioNotaVendaQuery
    {
        public static IQueryable<NotaFiscal> NotasSaida(AppDbContext db, DateTime? inicio, DateTime? fim, bool somenteVendas)
        {
            var notas = db.NotaFiscals.AsNoTracking()
                .Where(n => n.Status == "AUTORIZADA" && (n.TipoMovimento == "SAIDA" || n.TipoMovimento == "S"));

            if (inicio.HasValue)
            {
                var ini = DateOnly.FromDateTime(inicio.Value);
                notas = notas.Where(n => n.DataEmissao >= ini);
            }
            if (fim.HasValue)
            {
                var f = DateOnly.FromDateTime(fim.Value);
                notas = notas.Where(n => n.DataEmissao <= f);
            }
            if (somenteVendas)
                notas = notas.Where(n => db.Cfops.Any(cf => cf.IdCfop == n.IdNaturezaOperacao && cf.Venda == "S"));

            return notas;
        }
    }
}
