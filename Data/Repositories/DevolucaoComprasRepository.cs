using GrupoTecnofix_Api.BLL.Tributacao;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class DevolucaoComprasRepository : IDevolucaoComprasRepository
    {
        private readonly AppDbContext _db;

        public DevolucaoComprasRepository(AppDbContext db) => _db = db;

        // CFOPs completos de devolucao (prefixos 1,2,3,5,6,7 x sufixos de NfeCabecalhoRegras) para uso em Contains no SQL.
        private static readonly string[] CfopsDevolucao =
            Enumerable.Range(1000, 7000).Select(n => n.ToString()).Where(NfeCabecalhoRegras.EhCfopDevolucao).ToArray();

        /// <summary>
        /// ESCOLHA DE MODELO (legado: tabela devolucao_compra; o rotulo "Cliente" do legado na verdade e o fornecedor). Nao existe tabela propria:
        /// devolucao de compra = NotaFiscal emitida (Status AUTORIZADA) de TipoMovimento = SAIDA, destinatario fornecedor
        /// (TipoDestinatario = "F", como em NotaFiscalRepository) e caracterizada como devolucao por QUALQUER um de: Finalidade = 4,
        /// natureza de operacao com Cfop.Devolucao = 'S', ou ao menos um item com CFOP de devolucao (ex.: 5202/6202 - ver NfeCabecalhoRegras).
        /// Valores no nivel da NF (ValorNota = total devolvido). "NF origem" = NF(s) referenciada(s) (NotaFiscalReferencia.ChaveAcesso)
        /// quando a chave existir como NotaFiscal no sistema; NFs de entrada de terceiros nao cadastradas ficam em branco.
        /// </summary>
        public async Task<List<DevolucaoComprasItemDto>> GetItensAsync(DevolucaoComprasFiltroDto f, CancellationToken ct)
        {
            var notas = _db.NotaFiscals.AsNoTracking()
                .Where(n => n.Status == "AUTORIZADA" && (n.TipoMovimento == "SAIDA" || n.TipoMovimento == "S")
                    && n.TipoDestinatario == "F");

            if (f.DataInicio.HasValue) { var ini = DateOnly.FromDateTime(f.DataInicio.Value); notas = notas.Where(n => n.DataEmissao >= ini); }
            if (f.DataFim.HasValue) { var fim = DateOnly.FromDateTime(f.DataFim.Value); notas = notas.Where(n => n.DataEmissao <= fim); }
            if (f.IdFornecedor.HasValue) { var idc = f.IdFornecedor.Value; notas = notas.Where(n => n.IdDestinatario == idc); }

            var q = from n in notas
                    join cf in _db.Cfops.AsNoTracking() on n.IdNaturezaOperacao equals cf.IdCfop into cfj
                    from cf in cfj.DefaultIfEmpty()
                    join c in _db.Fornecedores.AsNoTracking() on n.IdDestinatario equals (int?)c.IdFornecedor into cj
                    from c in cj.DefaultIfEmpty()
                    where n.Finalidade == 4
                        || (cf != null && cf.Devolucao == "S")
                        || n.NotaFiscalItems.Any(i => i.Cfop != null && CfopsDevolucao.Contains(i.Cfop))
                    orderby n.DataEmissao, n.NumeroNota
                    select new DevolucaoComprasItemDto
                    {
                        IdNotaFiscal = n.IdNotaFiscal,
                        NumeroNota = n.NumeroNota,
                        Serie = n.Serie,
                        DataEmissao = n.DataEmissao,
                        IdFornecedor = c == null ? null : c.IdFornecedor,
                        Fornecedor = c == null ? "" : (c.Fantasia ?? c.Razaosocial ?? ""),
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
