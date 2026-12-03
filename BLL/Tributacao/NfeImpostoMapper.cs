using System.Globalization;
using GrupoTecnofix_Api.Dtos.Acbr;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using GrupoTecnofix_Api.Utils.Tributacao;

namespace GrupoTecnofix_Api.BLL.Tributacao
{
    /// <summary>Resultado do mapeamento dos tributos de um item: grupos de imposto + cBenef do produto.</summary>
    public sealed record ImpostoItemNfe(Imposto Imposto, string? CodigoBeneficio);

    /// <summary>
    /// Converte os tributos JÁ calculados pelo <see cref="MotorTributario"/> e gravados em NotaFiscalItemTributo
    /// nos grupos de imposto do request da ACBr API (schemas NfeSefazICMS*, NfeSefazIpi, NfeSefazPIS*, NfeSefazCOFINS*).
    /// Não recalcula nada: o que vai para a SEFAZ é exatamente o que o motor gravou.
    /// CST/CSOSN não suportados nesta etapa lançam <see cref="BadRequestException"/> ANTES da SEFAZ (sem rejeição).
    /// </summary>
    public static class NfeImpostoMapper
    {
        /// <summary>Origem da mercadoria (orig). O cadastro de produto ainda não tem origem: 0 = nacional (como o legado).</summary>
        public const int OrigemNacional = 0;

        private static readonly HashSet<string> CstIpiTributado = new() { "00", "49", "50", "99" };
        private static readonly HashSet<string> CstIpiNaoTributado = new() { "01", "02", "03", "04", "05", "51", "52", "53", "54", "55" };
        private static readonly HashSet<string> CstPisAliq = new() { "01", "02" };
        private static readonly HashSet<string> CstPisNt = new() { "04", "05", "06", "07", "08", "09" };
        private static readonly HashSet<string> CsosnSemCredito = new() { "102", "103", "300", "400" };

        public static ImpostoItemNfe Mapear(int nItem, IEnumerable<NotaFiscalItemTributo>? tributos, bool simples, int orig = OrigemNacional)
        {
            var lista = (tributos ?? Enumerable.Empty<NotaFiscalItemTributo>()).ToList();
            var pre = $"Item {nItem}: ";

            var icms = Tipo(lista, "ICMS")
                ?? throw new BadRequestException(pre + "ICMS não calculado. Recalcule a nota antes de emitir.");

            var imposto = new Imposto
            {
                ICMS = simples
                    ? MapearIcmsSimples(pre, icms, Tipo(lista, "ICMS_CRED_SN"), orig)
                    : MapearIcmsNormal(pre, icms, Tipo(lista, "ICMS_ST"), orig),
                IPI = MapearIpi(pre, Tipo(lista, "IPI")),
                PIS = MapearPis(pre, Tipo(lista, "PIS"), simples),
                COFINS = MapearCofins(pre, Tipo(lista, "COFINS"), simples),
                ICMSUFDest = MapearDifal(pre, Tipo(lista, "ICMS_DIFAL"))
            };

            var cBenef = string.IsNullOrWhiteSpace(icms.CodigoBeneficioFiscal) ? null : icms.CodigoBeneficioFiscal.Trim();
            return new ImpostoItemNfe(imposto, cBenef);
        }

        // ---------------------------------------------------------------- ICMS

        private static ICMS MapearIcmsNormal(string pre, NotaFiscalItemTributo t, NotaFiscalItemTributo? st, int orig)
        {
            var cst = Codigo(t.Cst);
            if (st != null && cst != "10")
                throw new BadRequestException(pre + $"ICMS-ST calculado com CST de ICMS {cst}: o CST deve ser 10.");
            switch (cst)
            {
                case "10":
                    if (st is null)
                        throw new BadRequestException(pre + "CST 10 sem ICMS-ST calculado (verifique a MVA da UF/NCM e o cliente sujeito a ST).");
                    return new ICMS
                    {
                        ICMS10 = new ICMS10
                        {
                            orig = orig, vBC = R2(t.BaseCalculo), pICMS = R4(t.Aliquota), vICMS = R2(t.Valor),
                            pMVAST = LerObservacao(st.Observacao).TryGetValue("MVA", out var mvaTxt) && Dec(mvaTxt) is { } pMva ? R4(pMva) : null,
                            vBCST = R2(st.BaseCalculo), pICMSST = R4(st.Aliquota), vICMSST = R2(st.Valor)
                        }
                    };
                case "00":
                    return new ICMS { ICMS00 = new ICMS00 { orig = orig, vBC = R2(t.BaseCalculo), pICMS = R4(t.Aliquota), vICMS = R2(t.Valor) } };
                case "40":
                case "41":
                case "50":
                    var g = new ICMS40 { orig = orig, CST = cst };
                    var obs = LerObservacao(t.Observacao);
                    if (obs.TryGetValue("vICMSDeson", out var deson) && Dec(deson) is { } vDeson && vDeson > 0m)
                    {
                        g.vICMSDeson = R2(vDeson);
                        g.motDesICMS = obs.TryGetValue("motDesICMS", out var mot) && int.TryParse(PrimeiroToken(mot), out var m) ? m : null;
                        g.indDeduzDeson = obs.TryGetValue("indDeduzDeson", out var ded) && int.TryParse(PrimeiroToken(ded), out var d) ? d : null;
                        if (g.motDesICMS is null)
                            throw new BadRequestException(pre + "ICMS desonerado sem motivo da desoneração (motDesICMS).");
                    }
                    return new ICMS { ICMS40 = g };
                case "90":
                    return new ICMS { ICMS90 = new ICMS90 { orig = orig, vBC = R2(t.BaseCalculo), pICMS = R4(t.Aliquota), vICMS = R2(t.Valor) } };
                case "":
                    throw new BadRequestException(pre + "CST de ICMS não informado (verifique o cadastro do produto).");
                default:
                    throw new BadRequestException(pre + $"CST de ICMS {cst} ainda não suportado na emissão.");
            }
        }

        private static ICMS MapearIcmsSimples(string pre, NotaFiscalItemTributo t, NotaFiscalItemTributo? credito, int orig)
        {
            var csosn = Codigo(t.Csosn);
            if (csosn == "101")
            {
                if (credito is null)
                    throw new BadRequestException(pre + "CSOSN 101 sem o crédito do Simples calculado. Recalcule a nota antes de emitir.");
                return new ICMS
                {
                    ICMSSN101 = new ICMSSN101 { orig = orig, pCredSN = R4(credito.Aliquota), vCredICMSSN = R2(credito.Valor) }
                };
            }
            if (CsosnSemCredito.Contains(csosn))
                return new ICMS { ICMSSN102 = new ICMSSN102 { orig = orig, CSOSN = csosn } };
            if (csosn == "900")
                return new ICMS { ICMSSN900 = new ICMSSN900 { orig = orig, vBC = R2(t.BaseCalculo), pICMS = R4(t.Aliquota), vICMS = R2(t.Valor) } };
            if (csosn.Length == 0)
                throw new BadRequestException(pre + "CSOSN não informado para empresa do Simples Nacional.");
            throw new BadRequestException(pre + $"CSOSN {csosn} ainda não suportado na emissão.");
        }

        // ---------------------------------------------------------------- DIFAL

        private static readonly HashSet<decimal> AliquotasInterestaduais = new() { 4m, 7m, 12m };

        private static ICMSUFDest? MapearDifal(string pre, NotaFiscalItemTributo? t)
        {
            if (t is null) return null;
            var obs = LerObservacao(t.Observacao);
            var pInter = obs.TryGetValue("pICMSInter", out var pi) ? Dec(pi) : null;
            if (pInter is null || !AliquotasInterestaduais.Contains(pInter.Value))
                throw new BadRequestException(pre + $"DIFAL exige alíquota interestadual de 4%, 7% ou 12% no ICMS do item (informada: {pInter?.ToString("0.##", CultureInfo.InvariantCulture) ?? "nenhuma"}).");
            var pFcp = obs.TryGetValue("pFCPUFDest", out var pf) ? Dec(pf) ?? 0m : 0m;
            var vFcp = obs.TryGetValue("vFCPUFDest", out var vf) ? Dec(vf) ?? 0m : 0m;
            return new ICMSUFDest
            {
                vBCUFDest = R2(t.BaseCalculo),
                vBCFCPUFDest = pFcp > 0m ? R2(t.BaseCalculo) : null,
                pFCPUFDest = pFcp > 0m ? R4(pFcp) : null,
                pICMSUFDest = R4(t.Aliquota),
                pICMSInter = R2(pInter.Value),
                pICMSInterPart = 100m,
                vFCPUFDest = pFcp > 0m ? R2(vFcp) : null,
                vICMSUFDest = R2(t.Valor),
                vICMSUFRemet = 0m
            };
        }

        // ---------------------------------------------------------------- IPI

        private static IPI? MapearIpi(string pre, NotaFiscalItemTributo? t)
        {
            if (t is null) return null;
            var cst = Codigo(t.Cst);
            if (cst.Length == 0)
                throw new BadRequestException(pre + "CST de IPI não informado (verifique o cadastro do produto).");

            var cEnq = LerObservacao(t.Observacao).TryGetValue("cEnq", out var e) && !string.IsNullOrWhiteSpace(e)
                ? PrimeiroToken(e)
                : TributacaoDefaults.CodigoEnquadramentoIpiPadrao;

            if (CstIpiTributado.Contains(cst))
                return new IPI { cEnq = cEnq, IPITrib = new IPITrib { CST = cst, vBC = R2(t.BaseCalculo), pIPI = R4(t.Aliquota), vIPI = R2(t.Valor) } };
            if (CstIpiNaoTributado.Contains(cst))
            {
                if (t.Valor != 0m)
                    throw new BadRequestException(pre + $"IPI com CST {cst} (não tributado) não pode ter valor.");
                return new IPI { cEnq = cEnq, IPINT = new IPINT { CST = cst } };
            }
            throw new BadRequestException(pre + $"CST de IPI {cst} inválido para saída.");
        }

        // ---------------------------------------------------------------- PIS / COFINS

        private static PIS MapearPis(string pre, NotaFiscalItemTributo? t, bool simples)
        {
            if (t is null)
            {
                // Simples: o motor não calcula PIS/COFINS (recolhidos no DAS); o leiaute exige o grupo.
                if (simples)
                    return new PIS { PISOutr = new PISOutr { CST = TributacaoDefaults.CstPisCofinsSimples } };
                throw new BadRequestException(pre + "PIS não calculado. Recalcule a nota antes de emitir.");
            }
            var cst = Codigo(t.Cst);
            if (CstPisAliq.Contains(cst))
                return new PIS { PISAliq = new PISAliq { CST = cst, vBC = R2(t.BaseCalculo), pPIS = R4(t.Aliquota), vPIS = R2(t.Valor) } };
            if (CstPisNt.Contains(cst))
                return new PIS { PISNT = new PISNT { CST = cst } };
            if (EhOutras(cst))
                return new PIS { PISOutr = new PISOutr { CST = cst, vBC = R2(t.BaseCalculo), pPIS = R4(t.Aliquota), vPIS = R2(t.Valor) } };
            throw new BadRequestException(pre + $"CST de PIS {(cst.Length == 0 ? "não informado" : cst)} não suportado na emissão.");
        }

        private static COFINS MapearCofins(string pre, NotaFiscalItemTributo? t, bool simples)
        {
            if (t is null)
            {
                if (simples)
                    return new COFINS { COFINSOutr = new COFINSOutr { CST = TributacaoDefaults.CstPisCofinsSimples } };
                throw new BadRequestException(pre + "COFINS não calculado. Recalcule a nota antes de emitir.");
            }
            var cst = Codigo(t.Cst);
            if (CstPisAliq.Contains(cst))
                return new COFINS { COFINSAliq = new COFINSAliq { CST = cst, vBC = R2(t.BaseCalculo), pCOFINS = R4(t.Aliquota), vCOFINS = R2(t.Valor) } };
            if (CstPisNt.Contains(cst))
                return new COFINS { COFINSNT = new COFINSNT { CST = cst } };
            if (EhOutras(cst))
                return new COFINS { COFINSOutr = new COFINSOutr { CST = cst, vBC = R2(t.BaseCalculo), pCOFINS = R4(t.Aliquota), vCOFINS = R2(t.Valor) } };
            throw new BadRequestException(pre + $"CST de COFINS {(cst.Length == 0 ? "não informado" : cst)} não suportado na emissão.");
        }

        // ---------------------------------------------------------------- Totais

        /// <summary>
        /// Totais de ICMS/PIS/COFINS/desoneração somados dos grupos efetivamente enviados nos itens.
        /// A SEFAZ confere ICMSTot contra a soma dos itens (ex.: Simples com CSOSN 101 => vBC/vICMS = 0).
        /// </summary>
        public static void PreencherTotais(ICMSTot tot, IEnumerable<Det> dets)
        {
            decimal vBC = 0, vICMS = 0, vDeson = 0, vPIS = 0, vCOFINS = 0, vBCST = 0, vST = 0, vUfDest = 0, vFcpUfDest = 0;
            var temDifal = false;
            foreach (var d in dets)
            {
                var i = d.imposto.ICMS;
                if (i.ICMS00 != null) { vBC += i.ICMS00.vBC; vICMS += i.ICMS00.vICMS; }
                if (i.ICMS10 != null)
                {
                    vBC += i.ICMS10.vBC; vICMS += i.ICMS10.vICMS;
                    vBCST += i.ICMS10.vBCST; vST += i.ICMS10.vICMSST;
                }
                if (d.imposto.ICMSUFDest is { } dif)
                {
                    temDifal = true;
                    vUfDest += dif.vICMSUFDest;
                    vFcpUfDest += dif.vFCPUFDest ?? 0m;
                }
                if (i.ICMS90 != null) { vBC += i.ICMS90.vBC; vICMS += i.ICMS90.vICMS; }
                if (i.ICMSSN900 != null) { vBC += i.ICMSSN900.vBC; vICMS += i.ICMSSN900.vICMS; }
                if (i.ICMS40?.vICMSDeson is { } de) vDeson += de;

                vPIS += d.imposto.PIS.PISAliq?.vPIS ?? d.imposto.PIS.PISOutr?.vPIS ?? 0m;
                vCOFINS += d.imposto.COFINS.COFINSAliq?.vCOFINS ?? d.imposto.COFINS.COFINSOutr?.vCOFINS ?? 0m;
            }
            tot.vBC = R2(vBC);
            tot.vICMS = R2(vICMS);
            tot.vICMSDeson = R2(vDeson);
            tot.vPIS = R2(vPIS);
            tot.vCOFINS = R2(vCOFINS);
            tot.vBCST = R2(vBCST);
            tot.vST = R2(vST);
            if (temDifal)
            {
                tot.vICMSUFDest = R2(vUfDest);
                tot.vFCPUFDest = R2(vFcpUfDest);
                tot.vICMSUFRemet = 0m;
            }
        }

        /// <summary>Soma do vIPI enviado nos itens (IPITrib).</summary>
        public static decimal SomarIpi(IEnumerable<Det> dets)
            => R2(dets.Sum(d => d.imposto.IPI?.IPITrib?.vIPI ?? 0m));

        // ---------------------------------------------------------------- helpers

        private static NotaFiscalItemTributo? Tipo(IEnumerable<NotaFiscalItemTributo> ts, string tipo)
            => ts.FirstOrDefault(t => string.Equals((t.TipoTributo ?? string.Empty).Trim(), tipo, StringComparison.OrdinalIgnoreCase));

        private static string Codigo(string? s) => (s ?? string.Empty).Trim();

        private static bool EhOutras(string cst)
            => int.TryParse(cst, out var n) && n >= 49 && n <= 99 && cst.Length == 2;

        /// <summary>Observação do motor no formato "chave=valor;chave=valor (comentário)".</summary>
        internal static Dictionary<string, string> LerObservacao(string? obs)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(obs)) return d;
            foreach (var parte in obs.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = parte.Split('=', 2);
                if (kv.Length == 2) d[kv[0].Trim()] = kv[1].Trim();
            }
            return d;
        }

        private static string PrimeiroToken(string s) => s.Trim().Split(' ', 2)[0];

        private static decimal? Dec(string s)
            => decimal.TryParse(PrimeiroToken(s), NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : null;

        private static decimal R2(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
        private static decimal R4(decimal v) => Math.Round(v, 4, MidpointRounding.AwayFromZero);
    }
}
