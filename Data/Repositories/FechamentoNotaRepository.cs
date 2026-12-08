using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class FechamentoNotaRepository : IFechamentoNotaRepository
    {
        private readonly AppDbContext _db;

        public FechamentoNotaRepository(AppDbContext db) => _db = db;

        /// <summary>
        /// Regra de "NF de venda" (mesma do ReceberGeradorService): Status = AUTORIZADA (legado: status 'N')
        /// e, quando SomenteVendas, Cfop.Venda = 'S' via NotaFiscal.IdNaturezaOperacao -> Cfop.IdCfop (legado: nat.venda='S').
        /// Sempre restrito a TipoMovimento = SAIDA (NF de saida). Cliente so e resolvido quando TipoDestinatario e cliente (nulo/C/CLIENTE).
        /// </summary>
        public async Task<List<FechamentoNotaItemDto>> GetNotasAsync(FechamentoNotaFiltroDto f, CancellationToken ct)
        {
            var notas = _db.NotaFiscals.AsNoTracking()
                .Where(n => n.Status == "AUTORIZADA" && (n.TipoMovimento == "SAIDA" || n.TipoMovimento == "S"));

            if (f.DataInicio.HasValue)
            {
                var ini = DateOnly.FromDateTime(f.DataInicio.Value);
                notas = notas.Where(n => n.DataEmissao >= ini);
            }
            if (f.DataFim.HasValue)
            {
                var fim = DateOnly.FromDateTime(f.DataFim.Value);
                notas = notas.Where(n => n.DataEmissao <= fim);
            }
            if (f.IdCliente.HasValue)
            {
                var idc = f.IdCliente.Value;
                notas = notas.Where(n => n.IdDestinatario == idc
                    && (n.TipoDestinatario == null || n.TipoDestinatario == "" || n.TipoDestinatario == "C" || n.TipoDestinatario == "CLIENTE"));
            }
            if (f.IdProduto.HasValue)
            {
                var idp = f.IdProduto.Value;
                notas = notas.Where(n => n.NotaFiscalItems.Any(i => i.IdProduto == idp));
            }

            var q = from n in notas
                    join cf in _db.Cfops.AsNoTracking() on n.IdNaturezaOperacao equals cf.IdCfop into cfj
                    from cf in cfj.DefaultIfEmpty()
                    join c in _db.Clientes.AsNoTracking() on n.IdDestinatario equals (int?)c.IdCliente into cj
                    from c in cj.DefaultIfEmpty()
                    select new { n, cf, c };

            if (f.SomenteVendas)
                q = q.Where(x => x.cf != null && x.cf.Venda == "S");

            return await q
                .OrderBy(x => x.n.DataEmissao).ThenBy(x => x.n.NumeroNota)
                .Select(x => new FechamentoNotaItemDto
                {
                    IdNotaFiscal = x.n.IdNotaFiscal,
                    NumeroNota = x.n.NumeroNota,
                    Serie = x.n.Serie,
                    DataEmissao = x.n.DataEmissao,
                    IdCliente = x.c == null ? null : x.c.IdCliente,
                    Cliente = x.c == null ? "" : (x.c.Nome != "" ? x.c.Nome : x.c.Fantasia),
                    Cfop = x.cf == null ? "" : x.cf.Cfop1,
                    ValorProdutos = x.n.ValorProdutos,
                    ValorFrete = x.n.ValorFrete,
                    ValorIcms = x.n.ValorIcms,
                    ValorIcmsSt = x.n.ValorIcmsSt,
                    ValorIpi = x.n.ValorIpi,
                    ValorPis = x.n.ValorPis,
                    ValorCofins = x.n.ValorCofins,
                    ValorNota = x.n.ValorNota
                })
                .ToListAsync(ct);
        }
    }
}
