using GrupoTecnofix_Api.Dtos.Acbr;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.BLL.Tributacao
{
    /// <summary>
    /// Mapeia para o request da NF-e os valores de IBS/CBS JA calculados pelo motor e gravados (NotaFiscal/NotaFiscalItemTributo).
    /// Nao recalcula nada. Nomes/tipos conforme o swagger da ACBr (NfeSefazTribNFe, NfeSefazCIBSNFe, NfeSefazIBSCBSMonoTot).
    /// RISCO CONHECIDO (decisao: fora de escopo, depende do contador): a base do IBS/CBS vem do motor (valor do item) e
    /// NAO exclui o ICMS; a LC 214/25 pode exigir essa exclusao. Simples e SUFRAMA/ZFM nao chegam aqui (emissao bloqueada).
    /// </summary>
    public static class IbsCbsNfeMapper
    {
        private static decimal R2(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

        private static NotaFiscalItemTributo? Tipo(IEnumerable<NotaFiscalItemTributo> ts, params string[] tipos)
            => ts.FirstOrDefault(t => tipos.Contains((t.TipoTributo ?? string.Empty).Trim().ToUpperInvariant()));

        /// <summary>Grupo IBSCBS do item; null se o item nao tem tributos IBS/CBS gravados.</summary>
        public static IbsCbsItem? MapearItem(IEnumerable<NotaFiscalItemTributo>? tributos)
        {
            if (tributos is null) return null;
            var lista = tributos.ToList();
            var uf = Tipo(lista, "IBS_UF");
            var mun = Tipo(lista, "IBS_MUN", "IBS_MUNICIPIO");
            var cbs = Tipo(lista, "CBS");
            if (uf is null && mun is null && cbs is null) return null;

            var com = new[] { uf, mun, cbs }.Where(t => t is not null).Select(t => t!).ToList();
            string? Primeiro(Func<NotaFiscalItemTributo, string?> f)
                => com.Select(f).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))?.Trim();

            return new IbsCbsItem
            {
                CST = Primeiro(t => t.Cst),
                cClassTrib = Primeiro(t => t.CclassTrib),
                gIBSCBS = new IbsCbsItemGrupo
                {
                    vBC = com[0].BaseCalculo,
                    gIBSUF = new GIbsUfItem { pIBSUF = uf?.Aliquota ?? 0m, vIBSUF = uf?.Valor ?? 0m },
                    gIBSMun = new GIbsMunItem { pIBSMun = mun?.Aliquota ?? 0m, vIBSMun = mun?.Valor ?? 0m },
                    vIBS = R2((uf?.Valor ?? 0m) + (mun?.Valor ?? 0m)),
                    gCBS = new GCbsItem { pCBS = cbs?.Aliquota ?? 0m, vCBS = cbs?.Valor ?? 0m }
                }
            };
        }

        /// <summary>IBSCBSTot a partir dos totais gravados na NF (BaseCbs/ValorCbs/ValorIbsUf/ValorIbsMunicipio).</summary>
        public static IbsCbsTot MapearTotais(NotaFiscal nota) => new()
        {
            vBCIBSCBS = nota.BaseCbs,
            gIBS = new GIbsTot
            {
                gIBSUF = new GIbsUfTot { vIBSUF = nota.ValorIbsUf },
                gIBSMun = new GIbsMunTot { vIBSMun = nota.ValorIbsMunicipio },
                vIBS = R2(nota.ValorIbsUf + nota.ValorIbsMunicipio)
            },
            gCBS = new GCbsTot { vCBS = nota.ValorCbs }
        };
    }
}
