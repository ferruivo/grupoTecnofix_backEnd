using GrupoTecnofix_Api.Dtos.Acbr;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.BLL.Tributacao
{
    /// <summary>
    /// Mapeia para o request da NF-e os valores de IBS/CBS JÁ calculados pelo motor e gravados (NotaFiscalItemTributo).
    /// Não recalcula nada. Nomes conforme o swagger da ACBr (NfeSefazTribNFe, NfeSefazCIBSNFe, NfeSefazTribSN,
    /// NfeSefazIBSCBSMonoTot) e as NT 2025.002 / 2026.005.
    ///  - Regime normal: tributos IBS_UF / IBS_MUN / CBS => gIBSCBS (omitido quando o CST não admite: 400/410).
    ///  - Simples (2027+): tributos IBS_SN / CBS_SN => gTribSN (alíquota efetiva do Simples), sem gIBSCBS.
    /// </summary>
    public static class IbsCbsNfeMapper
    {
        /// <summary>CST com ind_gIBSCBS = 1 na tabela oficial (IT 2025.002 v1.71): exigem o grupo gIBSCBS.</summary>
        private static readonly HashSet<string> CstComGrupoValores = new()
        {
            "000", "010", "011", "200", "220", "221", "222", "510", "515", "550", "830"
        };

        private static decimal R2(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

        private static NotaFiscalItemTributo? Tipo(IEnumerable<NotaFiscalItemTributo> ts, params string[] tipos)
            => ts.FirstOrDefault(t => tipos.Contains((t.TipoTributo ?? string.Empty).Trim().ToUpperInvariant()));

        /// <summary>Grupo IBSCBS do item; null se o item não tem IBS/CBS gravado.</summary>
        public static IbsCbsItem? MapearItem(IEnumerable<NotaFiscalItemTributo>? tributos)
        {
            if (tributos is null) return null;
            var lista = tributos.ToList();

            var ibsSn = Tipo(lista, "IBS_SN");
            var cbsSn = Tipo(lista, "CBS_SN");
            if (ibsSn is not null || cbsSn is not null)
                return MapearSimples(ibsSn, cbsSn);

            var uf = Tipo(lista, "IBS_UF");
            var mun = Tipo(lista, "IBS_MUN", "IBS_MUNICIPIO");
            var cbs = Tipo(lista, "CBS");
            if (uf is null && mun is null && cbs is null) return null;

            var com = new[] { uf, mun, cbs }.Where(t => t is not null).Select(t => t!).ToList();
            var cst = Primeiro(com, t => t.Cst);
            var item = new IbsCbsItem { CST = cst, cClassTrib = Primeiro(com, t => t.CclassTrib) };
            if (cst != null && CstComGrupoValores.Contains(cst))
            {
                item.gIBSCBS = new IbsCbsItemGrupo
                {
                    vBC = com[0].BaseCalculo,
                    gIBSUF = new GIbsUfItem { pIBSUF = uf?.Aliquota ?? 0m, vIBSUF = uf?.Valor ?? 0m },
                    gIBSMun = new GIbsMunItem { pIBSMun = mun?.Aliquota ?? 0m, vIBSMun = mun?.Valor ?? 0m },
                    vIBS = R2((uf?.Valor ?? 0m) + (mun?.Valor ?? 0m)),
                    gCBS = new GCbsItem { pCBS = cbs?.Aliquota ?? 0m, vCBS = cbs?.Valor ?? 0m },
                    gTribRegular = TributacaoRegular(uf, mun, cbs)
                };
            }
            return item;
        }

        /// <summary>
        /// gTribRegular a partir da observação gravada pelo motor (pAliqEfetReg/vTribReg) nos itens ZFM/ALC;
        /// null quando o item não tem tributação regular.
        /// </summary>
        private static TribRegularItem? TributacaoRegular(params NotaFiscalItemTributo?[] ts)
        {
            (decimal P, decimal V)? Ler(NotaFiscalItemTributo? t)
            {
                var obs = NfeImpostoMapper.LerObservacao(t?.Observacao);
                if (!obs.TryGetValue("pAliqEfetReg", out var p) || !obs.TryGetValue("vTribReg", out var v)) return null;
                var ci = System.Globalization.CultureInfo.InvariantCulture;
                return (decimal.Parse(p, ci), decimal.Parse(v, ci));
            }
            var uf = Ler(ts[0]); var mun = Ler(ts[1]); var cbs = Ler(ts[2]);
            if (uf is null && mun is null && cbs is null) return null;
            return new TribRegularItem
            {
                CSTReg = IbsCbsClassificacao.CstRegular,
                cClassTribReg = IbsCbsClassificacao.CClassTribRegular,
                pAliqEfetRegIBSUF = uf?.P ?? 0m, vTribRegIBSUF = uf?.V ?? 0m,
                pAliqEfetRegIBSMun = mun?.P ?? 0m, vTribRegIBSMun = mun?.V ?? 0m,
                pAliqEfetRegCBS = cbs?.P ?? 0m, vTribRegCBS = cbs?.V ?? 0m
            };
        }

        private static IbsCbsItem MapearSimples(NotaFiscalItemTributo? ibs, NotaFiscalItemTributo? cbs)
        {
            var com = new[] { ibs, cbs }.Where(t => t is not null).Select(t => t!).ToList();
            var cst = Primeiro(com, t => t.Cst);
            var item = new IbsCbsItem { CST = cst, cClassTrib = Primeiro(com, t => t.CclassTrib) };
            // NT 2026.005: gTribSN no fornecimento tributado; operações não tributadas (410) só com CST/cClassTrib.
            if (cst != null && CstComGrupoValores.Contains(cst))
            {
                item.gTribSN = new TribSnItem
                {
                    gIBSSN = ibs is null ? null : new GIbsSn { pIBSSN = ibs.Aliquota, vIBSSN = ibs.Valor },
                    gCBSSN = new GCbsSn { pCBSSN = cbs?.Aliquota ?? 0m, vCBSSN = cbs?.Valor ?? 0m }
                };
            }
            return item;
        }

        /// <summary>cAtivSN gravado pelo motor nos tributos do Simples (observação "cAtivSN=01").</summary>
        public static string? AtividadeSimples(IEnumerable<NotaFiscalItemTributo>? tributos)
        {
            var t = tributos == null ? null : Tipo(tributos, "IBS_SN", "CBS_SN");
            var obs = t?.Observacao ?? string.Empty;
            const string chave = "cAtivSN=";
            var i = obs.IndexOf(chave, StringComparison.Ordinal);
            return i < 0 ? null : new string(obs[(i + chave.Length)..].TakeWhile(char.IsDigit).ToArray());
        }

        /// <summary>
        /// IBSCBSTot somado dos grupos enviados nos itens (regras W35/W41/W46/W56 e NT 2026.005 W59h-W59j).
        /// null quando nenhum item tem IBSCBS (W34-10: total informado indevidamente).
        /// </summary>
        public static IbsCbsTot? MapearTotais(IEnumerable<Det> dets)
        {
            var itens = dets.Select(d => d.imposto.IBSCBS).Where(i => i != null).Select(i => i!).ToList();
            if (itens.Count == 0) return null;

            var regulares = itens.Where(i => i.gIBSCBS != null).Select(i => i.gIBSCBS!).ToList();
            var sn = itens.Where(i => i.gTribSN != null).Select(i => i.gTribSN!).ToList();
            var tot = new IbsCbsTot { vBCIBSCBS = R2(regulares.Sum(g => g.vBC)) };

            // Regime normal (inclusive itens só com CST 410): grupos gIBS/gCBS; no Simples só gTribSN.
            if (sn.Count == 0)
            {
                var vUf = R2(regulares.Sum(g => g.gIBSUF.vIBSUF));
                var vMun = R2(regulares.Sum(g => g.gIBSMun.vIBSMun));
                tot.gIBS = new GIbsTot
                {
                    gIBSUF = new GIbsUfTot { vIBSUF = vUf },
                    gIBSMun = new GIbsMunTot { vIBSMun = vMun },
                    vIBS = R2(vUf + vMun)
                };
                tot.gCBS = new GCbsTot { vCBS = R2(regulares.Sum(g => g.gCBS.vCBS)) };
            }
            else
            {
                tot.gTribSN = new TribSnTot
                {
                    vIBSSN = R2(sn.Sum(g => g.gIBSSN?.vIBSSN ?? 0m)),
                    vCBSSN = R2(sn.Sum(g => g.gCBSSN.vCBSSN))
                };
            }
            return tot;
        }

        /// <summary>
        /// vItem (regra VB01-10): vProd - vDesc - vICMSDeson (se indDeduzDeson=1) + vICMSST + vFrete + vSeg + vOutro
        /// + vIPI e, a partir de 2027, + vIBS + vCBS do gIBSCBS (o gTribSN do Simples não soma).
        /// </summary>
        public static decimal ValorItem(Det d, bool somaIbsCbs)
        {
            var p = d.prod;
            var icms = d.imposto.ICMS;
            var deson = icms.ICMS40 is { indDeduzDeson: 1, vICMSDeson: { } v } ? v : 0m;
            var total = p.vProd - (p.vDesc ?? 0m) - deson
                        + (icms.ICMS10?.vICMSST ?? 0m)
                        + (p.vFrete ?? 0m) + (p.vSeg ?? 0m) + (p.vOutro ?? 0m)
                        + (d.imposto.IPI?.IPITrib?.vIPI ?? 0m);
            if (somaIbsCbs && d.imposto.IBSCBS?.gIBSCBS is { } g)
                total += g.vIBS + g.gCBS.vCBS;
            return R2(total);
        }

        private static string? Primeiro(IEnumerable<NotaFiscalItemTributo> ts, Func<NotaFiscalItemTributo, string?> f)
            => ts.Select(f).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))?.Trim();
    }
}
