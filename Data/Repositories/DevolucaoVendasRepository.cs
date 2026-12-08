using GrupoTecnofix_Api.BLL.Tributacao;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class DevolucaoVendasRepository : IDevolucaoVendasRepository
    {
        private readonly AppDbContext _db;

        public DevolucaoVendasRepository(AppDbContext db) => _db = db;

        // CFOPs completos de devolucao (prefixos 1,2,3,5,6,7 x sufixos de NfeCabecalhoRegras) para uso em Contains no SQL.
        private static readonly string[] CfopsDevolucao =
            Enumerable.Range(1000, 7000).Select(n => n.ToString()).Where(NfeCabecalhoRegras.EhCfopDevolucao).ToArray();

        /// <summary>
        /// ESCOLHA DE MODELO (legado: tabela devolucao_venda, agrupada por numeronota). No novo sistema nao existe tabela propria:
        /// devolucao de venda = NotaFiscal emitida (Status AUTORIZADA) de TipoMovimento = ENTRADA, destinatario cliente
        /// (TipoDestinatario nulo/C/CLIENTE) e caracterizada como devolucao por QUALQUER um de: Finalidade = 4 (devolucao),
        /// natureza de operacao com Cfop.Devolucao = 'S', ou ao menos um item com CFOP de devolucao (ex.: 1202/2202 — ver NfeCabecalhoRegras).
        /// Valores: total_devolvido -> ValorNota, icms -> ValorIcms, ipi -> ValorIpi (nivel NF, sem soma de itens).
        /// Divergencia: legado listava todos os status; aqui so autorizadas (canceladas/rascunho nao sao devolucao efetiva).
        /// nf_devolucao do legado -> "NF origem": NF(s) de venda referenciadas (NotaFiscalReferencia.ChaveAcesso -> NotaFiscal.ChaveAcesso).
        /// </summary>
        public async Task<List<DevolucaoVendasItemDto>> GetItensAsync(DevolucaoVendasFiltroDto f, CancellationToken ct)
        {
            var notas = _db.NotaFiscals.AsNoTracking()
                .Where(n => n.Status == "AUTORIZADA" && (n.TipoMovimento == "ENTRADA" || n.TipoMovimento == "E")
                    && (n.TipoDestinatario == null || n.TipoDestinatario == "" || n.TipoDestinatario == "C" || n.TipoDestinatario == "CLIENTE"));

            if (f.DataInicio.HasValue) { var ini = DateOnly.FromDateTime(f.DataInicio.Value); notas = notas.Where(n => n.DataEmissao >= ini); }
            if (f.DataFim.HasValue) { var fim = DateOnly.FromDateTime(f.DataFim.Value); notas = notas.Where(n => n.DataEmissao <= fim); }
            if (f.IdCliente.HasValue) { var idc = f.IdCliente.Value; notas = notas.Where(n => n.IdDestinatario == idc); }

            var q = from n in notas
                    join cf in _db.Cfops.AsNoTracking() on n.IdNaturezaOperacao equals cf.IdCfop into cfj
                    from cf in cfj.DefaultIfEmpty()
                    join c in _db.Clientes.AsNoTracking() on n.IdDestinatario equals (int?)c.IdCliente into cj
                    from c in cj.DefaultIfEmpty()
                    where n.Finalidade == 4
                        || (cf != null && cf.Devolucao == "S")
                        || n.NotaFiscalItems.Any(i => i.Cfop != null && CfopsDevolucao.Contains(i.Cfop))
                    orderby n.DataEmissao, n.NumeroNota
                    select new DevolucaoVendasItemDto
                    {
                        IdNotaFiscal = n.IdNotaFiscal,
                        NumeroNota = n.NumeroNota,
                        Serie = n.Serie,
                        DataEmissao = n.DataEmissao,
                        IdCliente = c == null ? null : c.IdCliente,
                        Cliente = c == null ? "" : (c.Nome != "" ? c.Nome : c.Fantasia),
                        Cfop = cf == null ? "" : cf.Cfop1,
                        ValorProdutos = n.ValorProdutos,
                        ValorIcms = n.ValorIcms,
                        ValorIpi = n.ValorIpi,
                        ValorNota = n.ValorNota
                    };

            var itens = await q.ToListAsync(ct);
            if (itens.Count == 0) return itens;

            // NF origem: chaves referenciadas -> numero das NFs de venda emitidas aqui.
            var ids = itens.Select(i => i.IdNotaFiscal).ToList();
            var refs = await _db.NotaFiscals.AsNoTracking().Where(n => ids.Contains(n.IdNotaFiscal)).SelectMany(n => n.NotaFiscalReferencias)
                .Select(r => new { r.IdNotaFiscal, r.ChaveAcesso })
                .ToListAsync(ct);
            if (refs.Count == 0) return itens;

            var chaves = refs.Select(r => r.ChaveAcesso).Distinct().ToList();
            var numeros = (await _db.NotaFiscals.AsNoTracking()
                    .Where(n => n.ChaveAcesso != null && chaves.Contains(n.ChaveAcesso))
                    .Select(n => new { n.ChaveAcesso, n.NumeroNota })
                    .ToListAsync(ct))
                .GroupBy(x => x.ChaveAcesso!).ToDictionary(g => g.Key, g => g.First().NumeroNota);

            foreach (var it in itens)
            {
                var nums = refs.Where(r => r.IdNotaFiscal == it.IdNotaFiscal)
                    .Select(r => numeros.TryGetValue(r.ChaveAcesso, out var num) ? num.ToString() : null)
                    .Where(s => s != null).Distinct();
                it.NfOrigem = string.Join(", ", nums);
            }
            return itens;
        }
    }
}
