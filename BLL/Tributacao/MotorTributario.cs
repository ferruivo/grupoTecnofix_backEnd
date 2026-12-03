using GrupoTecnofix_Api.Dtos.NotaFiscal;
using GrupoTecnofix_Api.Utils;
using GrupoTecnofix_Api.Utils.Tributacao;

namespace GrupoTecnofix_Api.BLL.Tributacao
{
    /// <summary>
    /// Motor ÚNICO de tributação da NF de saída (Simples, Lucro Presumido, Lucro Real).
    /// Puro: recebe <see cref="EntradaTributacao"/> e devolve o DTO de preview. Usado por preview, gravação e recálculo.
    /// Base legal/legado: UComunicaSefaz.pas (~1128-1720), calculaST (UNotaFiscalVenda.pas ~662).
    ///
    /// Decisões:
    ///  - Rateio: frete/seguro/despesas/desconto do cabeçalho que excedem a soma já informada nos itens são
    ///    rateados proporcionalmente ao valor do produto (qtd x preço), resíduo no último item. Idempotente:
    ///    se os itens já somam o cabeçalho (nota já gravada), nada é rateado. (O Delphi lançava o frete só no item 1.)
    ///  - Base do ICMS = qtd x preço - desconto + frete + seguro + despesas (+ IPI se Cliente.IpiBc).
    ///  - IPI = qtd x preço x % (sem frete, como o Delphi).
    ///  - PIS/COFINS: base = qtd x preço - desconto - vICMS do item (se PisCofinsExcluiIcmsBase).
    /// </summary>
    public static class MotorTributario
    {
        private const string SimplesNote = "Simples Nacional: IBS/CBS no documento só a partir de 2027 (Ato Conjunto RFB/CGIBS 4, art. 1º §1º), com as alíquotas efetivas do mês (gTribSN).";

        public static NotaFiscalPreviewResponseDto Calcular(EntradaTributacao e)
        {
            Validar(e);

            var p = e.Parametros;
            var simples = p.Regime == RegimeTributario.Simples;
            var n = e.Itens.Count;

            var res = new NotaFiscalPreviewResponseDto
            {
                RegimeTributario = p.Regime.ToString().ToUpperInvariant(),
                IbsCbsCompoeTotal = ReformaTributaria.IbsCbsCompoeTotal(e.DataEmissao)
            };
            res.Avisos.AddRange(e.Avisos);

            var importados = e.Itens.Count(i => i.Importacao != null);
            if (importados > 0 && importados < e.Itens.Count)
                throw new UnprocessableEntityException("A nota mistura itens da planilha de importação com outros itens: emita notas separadas.");
            // Importação: vProd = BASE IPI da planilha (aduaneiro + II), como o legado.
            var vProd = e.Itens.Select(i => i.Importacao?.BaseIpi ?? R2(i.Quantidade * i.PrecoUnitario)).ToArray();
            var desc = Ratear(e.ValorDesconto, e.Itens.Select(i => R2(i.ValorDesconto)).ToArray(), vProd);
            var frete = Ratear(e.ValorFrete, e.Itens.Select(i => R2(i.ValorFrete)).ToArray(), vProd);
            var seguro = Ratear(e.ValorSeguro, e.Itens.Select(i => R2(i.ValorSeguro)).ToArray(), vProd);
            var desp = Ratear(e.ValorDespesasAcessorias, e.Itens.Select(i => R2(i.ValorOutrasDespesas)).ToArray(), vProd);

            for (var k = 0; k < n; k++)
            {
                if (desc[k] > vProd[k])
                    throw new UnprocessableEntityException($"Item {k + 1}: desconto ({desc[k]:N2}) maior que o valor do produto ({vProd[k]:N2}).");

                var it = e.Itens[k];
                var item = new NotaFiscalPreviewItemResponseDto
                {
                    Item = k + 1,
                    OrigemItem = it.OrigemItem,
                    IdProduto = it.IdProduto,
                    CodigoProduto = it.CodigoProduto,
                    DescricaoProduto = it.DescricaoProduto,
                    Ncm = it.Ncm,
                    Cfop = it.Cfop,
                    Quantidade = it.Quantidade,
                    PrecoUnitario = it.PrecoUnitario,
                    ValorProduto = vProd[k],
                    ValorDesconto = desc[k],
                    ValorFrete = frete[k],
                    ValorSeguro = seguro[k],
                    ValorOutrasDespesas = desp[k]
                };
                item.ValorTotal = R2(vProd[k] - desc[k] + frete[k] + seguro[k] + desp[k]);

                CalcularItem(e, it, item, res);

                res.Itens.Add(item);
                Somar(res, item);
            }

            // Total de ICMS (vBC/vICMS): Simples zera, exceto naturezas 1 e 5 (Delphi).
            if (simples && !TributacaoDefaults.NaturezasSimplesMantemTotalIcms.Contains(e.IdNaturezaOperacao))
            {
                res.BaseIcms = 0m;
                res.ValorIcms = 0m;
            }

            res.ValorFrete = R2(frete.Sum());
            res.ValorSeguro = R2(seguro.Sum());
            res.ValorDespesasAcessorias = R2(desp.Sum());
            res.ValorProdutos = R2(res.ValorProdutos);
            res.ValorDesconto = R2(res.ValorDesconto);

            if (simples)
                res.Avisos.Add(SimplesNote);
            if (res.Itens.Any(i => i.ValorDesoneracaoIcms > 0))
                res.Avisos.Add("Suframa: vICMSDeson informado nas observações do tributo ICMS (sem coluna no modelo); o vNF deduz a desoneração (produtos x 0,93 no caso comum).");

            res.Suframa = e.Destinatario.Suframa;
            res.ValorDesoneracaoIcms = R2(res.Itens.Sum(i => i.ValorDesoneracaoIcms));
            res.ValorNota = ReformaTributaria.DeduzirDesoneracaoIcms(
                ReformaTributaria.CalcularValorTotalNota(
                    e.DataEmissao,
                    res.ValorProdutos, res.ValorDesconto, res.ValorFrete, res.ValorSeguro, res.ValorDespesasAcessorias,
                    res.ValorIpi, res.ValorIcmsSt, 0m,
                    res.ValorCbs, res.ValorIbsUf, res.ValorIbsMunicipio, res.ValorIs),
                res.ValorDesoneracaoIcms);

            if (importados > 0)
            {
                // vNF da importação = Σ BASE ICMS da planilha (CIF + II + IPI + PIS + COFINS + despesas aduaneiras + ICMS),
                // como o leitor legado e as NF 3102 autorizadas.
                res.Importacao = true;
                res.ValorNota = R2(e.Itens.Sum(i => i.Importacao!.BaseIcms));
            }

            return res;
        }

        // ---------------------------------------------------------------------------------------------

        private static void CalcularItem(
            EntradaTributacao e, ItemTributacaoEntrada it, NotaFiscalPreviewItemResponseDto item, NotaFiscalPreviewResponseDto res)
        {
            if (it.Importacao != null)
            {
                CalcularItemImportacao(e, it.Importacao, item);
                if (e.Parametros.AnoReferencia >= TributacaoDefaults.AnoFimPisCofins)
                    AvisoUnico(res, "Importação a partir de 2027: a NF-e exige IBS/CBS-importação, que a planilha do despachante não traz; a emissão será bloqueada.");
                return;
            }

            var p = e.Parametros;
            var dest = e.Destinatario;
            var simples = p.Regime == RegimeTributario.Simples;
            var regra = CfopRegrasTributarias.Obter(item.Cfop);
            var valorItem = item.ValorProduto - item.ValorDesconto; // qtd x preço - desconto

            // ---- IPI (base qtd x preço, sem frete) ----
            var ipiZera = regra.ZeraIpi || dest.Suframa;
            var ipiAliq = ipiZera ? 0m : it.PercentualIpi;
            var ipiBase = ipiZera ? 0m : item.ValorProduto;
            var vIpi = R2(ipiBase * ipiAliq / 100m);
            var cstIpi = regra.ZeraIpi ? regra.CstIpi
                : dest.Suframa ? TributacaoDefaults.CstIpiNaoTributado
                : it.CstIpi;

            // ---- ICMS ----
            // IPI integra a base do ICMS quando o cliente pede (Cliente.IpiBc) e, por regra (CF art. 155 §2º XI),
            // na venda a não contribuinte (consumidor final, indIEDest 9).
            var icmsBaseBruta = valorItem + item.ValorFrete + item.ValorSeguro + item.ValorOutrasDespesas
                                + (dest.IpiBaseIcms || dest.IndIeDest == 9 ? vIpi : 0m);

            var icms = new NotaFiscalPreviewTributoDto { TipoTributo = "ICMS" };
            var extras = new List<NotaFiscalPreviewTributoDto>();
            decimal vIcms;

            if (simples)
            {
                // Simples: ICMS não destacado; usa CSOSN (nunca CST).
                if (regra.Csosn != null)
                {
                    icms.Csosn = regra.Csosn; // ex.: 300 (imune) na exportação
                }
                else if (regra.Csosn900)
                {
                    icms.Csosn = TributacaoDefaults.CsosnOutros;
                    icms.BaseCalculo = R2(icmsBaseBruta);
                    icms.Aliquota = R4(it.PercentualIcms);
                    icms.Valor = R2(icmsBaseBruta * it.PercentualIcms / 100m);
                }
                else if (!e.NaturezaVenda)
                {
                    // Remessa/amostra/outras saídas que não são venda: sem crédito de ICMS ao destinatário (o legado
                    // emitia CSOSN 101 com crédito em 5901/5915, indevido: o crédito do art. 23 da LC 123 é da venda).
                    icms.Csosn = TributacaoDefaults.CsosnNaoTributada;
                }
                else if (SomenteDigitos(dest.Documento).Length == 14)
                {
                    icms.Csosn = TributacaoDefaults.CsosnComCredito;
                    var cred = R2(valorItem * p.AliquotaCreditoSn / 100m);
                    extras.Add(new NotaFiscalPreviewTributoDto
                    {
                        TipoTributo = "ICMS_CRED_SN",
                        Csosn = TributacaoDefaults.CsosnComCredito,
                        BaseCalculo = R2(valorItem),
                        Aliquota = R4(p.AliquotaCreditoSn),
                        Valor = cred,
                        Observacao = Inv($"pCredSN={p.AliquotaCreditoSn:0.00##};vCredICMSSN={cred:0.00}")
                    });
                }
                else
                {
                    icms.Csosn = TributacaoDefaults.CsosnSemCredito;
                }
                vIcms = icms.Valor;
                item.PercentualIcms = icms.Aliquota;
            }
            else
            {
                icms.Cst = regra.CstIcms ?? it.CstIcms;
                if (regra.ZeraIcms)
                {
                    icms.BaseCalculo = 0m; icms.Aliquota = 0m; icms.Valor = 0m;
                }
                else
                {
                    icms.BaseCalculo = R2(icmsBaseBruta);
                    icms.Aliquota = R4(it.PercentualIcms);
                    icms.Valor = R2(icmsBaseBruta * it.PercentualIcms / 100m);
                }

                // ICMS-ST (flag do cliente + MVA para UF/NCM). Fórmula do legado.
                var avaliaSt = dest.CalculaSt && !regra.ZeraIcms && !dest.Suframa;
                var mva = avaliaSt ? BuscarMva(e.Mvas, dest.Uf, it.Ncm) : null;
                if (avaliaSt && mva == null)
                    res.Avisos.Add($"Item {item.Item}: cliente sujeito a ICMS-ST mas sem MVA para UF {dest.Uf} / NCM {it.Ncm}; ST não calculado.");
                if (mva != null)
                {
                    // Conv. ICMS 142/18 cl. 13: base ST = (valor do produto - desconto + frete + seguro + outras despesas + IPI)
                    // x (1 + MVA); ICMS-ST = base ST x alíquota interna do destino - ICMS da operação própria.
                    // (O legado usava qtd x preço + IPI e deduzia "valor x ICMS interestadual" da tabela: igual quando não há
                    // frete/despesas e a alíquota própria coincide com a da tabela — caso das NF reais 5401/6401 de 2026.)
                    var baseSt = (valorItem + item.ValorFrete + item.ValorSeguro + item.ValorOutrasDespesas + vIpi) * (1m + mva.Mva / 100m);
                    var vSt = R2(baseSt) * mva.IcmsInterno / 100m - icms.Valor;
                    icms.Cst = TributacaoDefaults.CstIcmsSt;
                    extras.Add(new NotaFiscalPreviewTributoDto
                    {
                        TipoTributo = "ICMS_ST",
                        Cst = TributacaoDefaults.CstIcmsSt,
                        BaseCalculo = R2(baseSt),
                        Aliquota = R4(mva.IcmsInterno),
                        Valor = Math.Max(0m, R2(vSt)),
                        Observacao = Inv($"MVA={mva.Mva:0.00##}")
                    });
                }

                // Suframa: ICMS desonerado 7% (CST 40), cBenef; não destaca ICMS.
                if (dest.Suframa)
                {
                    var deson = R2(valorItem * TributacaoDefaults.SuframaAliquotaDesoneracaoIcms / 100m);
                    icms.Cst = TributacaoDefaults.CstIcmsSuframa;
                    icms.BaseCalculo = 0m; icms.Aliquota = 0m; icms.Valor = 0m;
                    icms.CodigoBeneficioFiscal = TributacaoDefaults.SuframaCodigoBeneficio;
                    icms.Observacao = Inv($"motDesICMS={TributacaoDefaults.SuframaMotivoDesoneracao} (Suframa);indDeduzDeson=1;vICMSDeson={deson:0.00}");
                    item.ValorDesoneracaoIcms = deson;
                }

                // DIFAL: interestadual para não contribuinte (consumidor final) com ICMS próprio destacado.
                if (ExigeDifal(e, icms))
                {
                    if (e.Difal == null)
                        res.Avisos.Add($"Item {item.Item}: venda interestadual para não contribuinte exige DIFAL, mas a UF {dest.Uf} não tem alíquota interna cadastrada (TRIBUTACAO_DIFAL_UF); a emissão será bloqueada.");
                    else
                        extras.Add(CalcularDifal(icms, e.Difal));
                }

                vIcms = icms.Valor;
                item.PercentualIcms = icms.Aliquota;
            }

            item.PercentualIpi = R4(ipiAliq);

            item.Tributos.Add(icms);
            item.Tributos.AddRange(extras);

            item.Tributos.Add(new NotaFiscalPreviewTributoDto
            {
                TipoTributo = "IPI",
                Cst = cstIpi,
                BaseCalculo = R2(ipiBase),
                Aliquota = R4(ipiAliq),
                Valor = vIpi,
                // cEnq: o da regra do CFOP (padrão 999); SUFRAMA usa 109.
                Observacao = regra.ZeraIpi ? "cEnq=" + (regra.CEnqIpi ?? TributacaoDefaults.CodigoEnquadramentoIpiPadrao)
                    : dest.Suframa ? "cEnq=" + TributacaoDefaults.CodigoEnquadramentoIpi
                    : null
            });

            // ---- PIS/COFINS (regime normal) ----
            if (!simples)
                AdicionarPisCofins(e, it, item, regra, valorItem, vIcms);

            // ---- IBS/CBS ----
            AdicionarIbsCbs(e, item, res);
        }

        /// <summary>
        /// Item de importação (CFOP 3xxx): tributos com os valores da planilha do despachante, sem recálculo
        /// (leitor legado). ICMS CST 00 (CSOSN 900 no Simples) sobre BASE ICMS; IPI CST 00 (entrada com crédito) sobre
        /// BASE IPI; PIS/COFINS-importação CST 01 sobre a base da planilha (como as NF 3102 autorizadas); II sobre o
        /// valor aduaneiro, com despesas aduaneiras (taxa Siscomex) e AFRMM na observação. Sem IBS/CBS: a NF-e de
        /// importação de bens materiais com IBS/CBS começa em 2027 (Ato Conjunto RFB/CGIBS 4, art. 1º XIV/§3º).
        /// </summary>
        private static void CalcularItemImportacao(
            EntradaTributacao e, Dtos.NotaFiscal.NotaFiscalItemImportacaoDto imp, NotaFiscalPreviewItemResponseDto item)
        {
            var simples = e.Parametros.Regime == RegimeTributario.Simples;
            item.PercentualIcms = R4(imp.PercentualIcms);
            item.PercentualIpi = R4(imp.PercentualIpi);

            item.Tributos.Add(new NotaFiscalPreviewTributoDto
            {
                TipoTributo = "ICMS",
                Cst = simples ? null : "00",
                Csosn = simples ? TributacaoDefaults.CsosnOutros : null,
                BaseCalculo = imp.BaseIcms, Aliquota = R4(imp.PercentualIcms), Valor = imp.ValorIcms
            });
            item.Tributos.Add(new NotaFiscalPreviewTributoDto
            {
                TipoTributo = "IPI", Cst = "00",
                BaseCalculo = imp.BaseIpi, Aliquota = R4(imp.PercentualIpi), Valor = imp.ValorIpi
            });
            if (!simples)
            {
                item.Tributos.Add(new NotaFiscalPreviewTributoDto
                {
                    TipoTributo = "PIS", Cst = TributacaoDefaults.CstPisCofinsTributado,
                    BaseCalculo = imp.BasePisCofins, Aliquota = R4(imp.PercentualPis), Valor = imp.ValorPis
                });
                item.Tributos.Add(new NotaFiscalPreviewTributoDto
                {
                    TipoTributo = "COFINS", Cst = TributacaoDefaults.CstPisCofinsTributado,
                    BaseCalculo = imp.BasePisCofins, Aliquota = R4(imp.PercentualCofins), Valor = imp.ValorCofins
                });
            }
            item.Tributos.Add(new NotaFiscalPreviewTributoDto
            {
                TipoTributo = "II",
                BaseCalculo = imp.ValorAduaneiro, Aliquota = R4(imp.PercentualIi), Valor = imp.ValorIi,
                Observacao = Inv($"vDespAdu={imp.TaxaSiscomex:0.00};vIOF=0.00;vAFRMM={imp.Afrmm:0.00}")
            });
        }

        /// <summary>DIFAL só no regime normal, operação interestadual (UF emitente != UF destino, não exterior),
        /// destinatário não contribuinte (indIEDest 9) e item com ICMS próprio destacado (não isento/ST/Suframa).</summary>
        internal static bool ExigeDifal(EntradaTributacao e, NotaFiscalPreviewTributoDto icms)
        {
            var ufEmit = (e.UfEmitente ?? string.Empty).Trim().ToUpperInvariant();
            var ufDest = (e.Destinatario.Uf ?? string.Empty).Trim().ToUpperInvariant();
            return e.Parametros.Regime != RegimeTributario.Simples
                && e.Destinatario.IndIeDest == 9
                && !e.Destinatario.Suframa
                && ufEmit.Length == 2 && ufDest.Length == 2 && ufDest != "EX" && ufEmit != ufDest
                && icms.Valor > 0m;
        }

        /// <summary>
        /// ICMS para a UF de destino (partilha 100% desde 2019). Base única: vBC x (pInterna - pInter).
        /// Base dupla (LC 190/22, UFs que a adotam): base = (vBC - ICMS de origem) / (1 - (pInterna + pFCP)), e
        /// DIFAL = base x pInterna - ICMS de origem. FCP = base x pFCP. Não compõe o vNF (recolhido por GNRE).
        /// </summary>
        internal static NotaFiscalPreviewTributoDto CalcularDifal(NotaFiscalPreviewTributoDto icms, DifalUfInfo d)
        {
            var vBc = icms.BaseCalculo;
            var pInter = icms.Aliquota;
            var vIcmsOrigem = icms.Valor;
            decimal baseDest, vDifal;
            if (d.BaseDupla)
            {
                baseDest = R2((vBc - vIcmsOrigem) / (1m - (d.AliquotaInterna + d.AliquotaFcp) / 100m));
                vDifal = R2(baseDest * d.AliquotaInterna / 100m - vIcmsOrigem);
            }
            else
            {
                baseDest = vBc;
                vDifal = R2(vBc * (d.AliquotaInterna - pInter) / 100m);
            }
            var vFcp = R2(baseDest * d.AliquotaFcp / 100m);

            return new NotaFiscalPreviewTributoDto
            {
                TipoTributo = "ICMS_DIFAL",
                BaseCalculo = baseDest,
                Aliquota = R4(d.AliquotaInterna),
                Valor = Math.Max(0m, vDifal),
                Observacao = Inv($"pICMSInter={pInter:0.00##};pFCPUFDest={d.AliquotaFcp:0.00##};vFCPUFDest={vFcp:0.00};baseDupla={(d.BaseDupla ? 1 : 0)}")
            };
        }

        private static void AdicionarPisCofins(
            EntradaTributacao e, ItemTributacaoEntrada it, NotaFiscalPreviewItemResponseDto item,
            RegraCfop regra, decimal valorItem, decimal vIcms)
        {
            var p = e.Parametros;
            string cstPis, cstCofins;
            var aliqPis = 0m; var aliqCofins = 0m; var baseCalc = 0m;

            var excecao = p.Excecoes.FirstOrDefault(x =>
                string.Equals(x.CodigoProduto?.Trim(), it.CodigoProduto?.Trim(), StringComparison.OrdinalIgnoreCase));

            if (p.AnoReferencia >= TributacaoDefaults.AnoFimPisCofins)
            {
                // PIS/COFINS extintos (LC 214 art. 544): grupo obrigatório no leiaute, sem incidência e sem valores.
                cstPis = cstCofins = TributacaoDefaults.CstPisCofinsExtinto;
            }
            else if (!e.NaturezaVenda)
            {
                cstPis = cstCofins = TributacaoDefaults.CstPisCofinsOutras;
            }
            else if (e.Destinatario.Suframa)
            {
                cstPis = cstCofins = TributacaoDefaults.CstPisCofinsSuframa;
            }
            else if (excecao != null)
            {
                cstPis = excecao.CstPis; cstCofins = excecao.CstCofins;
            }
            else if (regra.ZeraPisCofins)
            {
                cstPis = cstCofins = regra.CstPisCofins ?? TributacaoDefaults.CstPisCofinsOutras;
            }
            else
            {
                cstPis = cstCofins = TributacaoDefaults.CstPisCofinsTributado;
                baseCalc = Math.Max(0m, valorItem - (p.PisCofinsExcluiIcmsBase ? vIcms : 0m));
                aliqPis = p.AliquotaPis; aliqCofins = p.AliquotaCofins;
            }

            item.Tributos.Add(new NotaFiscalPreviewTributoDto
            {
                TipoTributo = "PIS", Cst = cstPis,
                BaseCalculo = R2(baseCalc), Aliquota = R4(aliqPis), Valor = R2(baseCalc * aliqPis / 100m)
            });
            item.Tributos.Add(new NotaFiscalPreviewTributoDto
            {
                TipoTributo = "COFINS", Cst = cstCofins,
                BaseCalculo = R2(baseCalc), Aliquota = R4(aliqCofins), Valor = R2(baseCalc * aliqCofins / 100m)
            });
        }

        /// <summary>
        /// IBS/CBS do item (NT 2025.002 e NT 2026.005). CST/cClassTrib pelo CFOP (<see cref="IbsCbsClassificacao"/>).
        /// Base (regra UB16-10): vProd - vDesc + vFrete + vSeg + vOutro - vICMS - vPIS - vCOFINS - vICMSUFDest - vFCPUFDest
        /// (o IPI não entra). Regime normal: IBS_UF/IBS_MUN/CBS (gIBSCBS). Simples a partir de 2027: IBS_SN/CBS_SN com a
        /// alíquota efetiva do mês (gTribSN), que não compõem o total da nota. Sem IBS/CBS: SUFRAMA (ZFM não tratada),
        /// Simples antes de 2027 e anos sem alíquota definida (a emissão bloqueia no regime normal).
        /// </summary>
        private static void AdicionarIbsCbs(EntradaTributacao e, NotaFiscalPreviewItemResponseDto item, NotaFiscalPreviewResponseDto res)
        {
            var p = e.Parametros;
            var simples = p.Regime == RegimeTributario.Simples;
            ClassificacaoIbsCbs? area = null;
            if (e.Destinatario.Suframa)
            {
                // 2026: cliente SUFRAMA sem IBS/CBS (etapa 4). A partir de 2027: ZFM/ALC com tributação regular.
                if (p.AnoReferencia < TributacaoDefaults.AnoFimPisCofins) return;
                if (simples)
                {
                    AvisoUnico(res, "Simples Nacional com cliente SUFRAMA a partir de 2027 (cClassTrib 200022/200024 com gTribSN) não suportado: IBS/CBS não calculados e a emissão será bloqueada.");
                    return;
                }
                area = IbsCbsClassificacao.AreaIncentivada(e.Destinatario.CodigoMunicipioIbge);
                if (area is null)
                    AvisoUnico(res, $"Cliente SUFRAMA fora da ZFM e das Áreas de Livre Comércio (município IBGE {e.Destinatario.CodigoMunicipioIbge?.ToString() ?? "não informado"}): IBS/CBS calculados como tributação integral (000001). Confirme com o contador.");
            }
            if (simples ? p.AnoReferencia < TributacaoDefaults.AnoInicioIbsCbsSimples || p.AliquotasSimples is null
                        : !p.IbsCbsDefinido)
                return;

            var cls = IbsCbsClassificacao.Obter(item.Cfop, e.NaturezaVenda, area);

            decimal Valor(string tipo) => item.Tributos.Where(t => t.TipoTributo == tipo).Sum(t => t.Valor);
            var difalFcp = item.Tributos.Where(t => t.TipoTributo == "ICMS_DIFAL")
                .Sum(t => DecimalObs(t.Observacao, "vFCPUFDest"));
            var baseCalc = cls.Tributa
                ? Math.Max(0m, R2(item.ValorTotal - Valor("ICMS") - Valor("PIS") - Valor("COFINS") - Valor("ICMS_DIFAL") - difalFcp))
                : 0m;

            void Add(string tipo, decimal aliq)
            {
                // ZFM/ALC (ind_gTribRegular = 1): alíquota e valor zero; a tributação que seria devida vai na observação
                // (pAliqEfetReg/vTribReg) para o grupo gTribRegular.
                var regular = cls.TributacaoRegular;
                var aliqEnvio = cls.Tributa && !regular ? R4(aliq) : 0m;
                item.Tributos.Add(new NotaFiscalPreviewTributoDto
                {
                    TipoTributo = tipo, Cst = cls.Cst, CClassTrib = cls.CClassTrib,
                    BaseCalculo = baseCalc, Aliquota = aliqEnvio,
                    Valor = R2(baseCalc * aliqEnvio / 100m),
                    Observacao = simples ? "cAtivSN=" + cls.CAtivSN
                        : regular ? string.Create(System.Globalization.CultureInfo.InvariantCulture,
                            $"pAliqEfetReg={R4(aliq)};vTribReg={R2(baseCalc * aliq / 100m)}")
                        : null
                });
            }

            if (simples)
            {
                Add("IBS_SN", p.AliquotasSimples!.IbsSn);
                Add("CBS_SN", p.AliquotasSimples!.CbsSn);
                return;
            }
            Add("IBS_UF", p.AliquotaIbsUf);
            Add("IBS_MUN", p.AliquotaIbsMun);
            Add("CBS", p.AliquotaCbs);
        }

        private static void AvisoUnico(NotaFiscalPreviewResponseDto res, string aviso)
        {
            if (!res.Avisos.Contains(aviso)) res.Avisos.Add(aviso);
        }

        private static decimal DecimalObs(string? obs, string chave)
        {
            foreach (var parte in (obs ?? string.Empty).Split(';'))
            {
                var kv = parte.Split('=', 2);
                if (kv.Length == 2 && kv[0].Trim() == chave
                    && decimal.TryParse(kv[1].Trim(), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var v))
                    return v;
            }
            return 0m;
        }

        private static void Somar(NotaFiscalPreviewResponseDto r, NotaFiscalPreviewItemResponseDto item)
        {
            r.ValorProdutos += item.ValorProduto;
            r.ValorDesconto += item.ValorDesconto;

            foreach (var t in item.Tributos)
            {
                switch (t.TipoTributo)
                {
                    case "ICMS": r.BaseIcms += t.BaseCalculo; r.ValorIcms += t.Valor; break;
                    case "ICMS_ST": r.BaseIcmsSt += t.BaseCalculo; r.ValorIcmsSt += t.Valor; break;
                    case "IPI": r.ValorIpi += t.Valor; break;
                    case "PIS": r.ValorPis += t.Valor; break;
                    case "COFINS": r.ValorCofins += t.Valor; break;
                    case "CBS": r.BaseCbs += t.BaseCalculo; r.ValorCbs += t.Valor; break;
                    case "IBS_UF": r.BaseIbsUf += t.BaseCalculo; r.ValorIbsUf += t.Valor; break;
                    case "IBS_MUN": r.BaseIbsMunicipio += t.BaseCalculo; r.ValorIbsMunicipio += t.Valor; break;
                    case "IS": r.ValorIs += t.Valor; break;
                    case "II": r.ValorImportacao += t.Valor; break;
                }
            }
        }

        // ---------------------------------------------------------------------------------------------

        /// <summary>
        /// Distribui o que falta para o total do cabeçalho (cabeçalho - soma dos itens, se positivo) proporcionalmente
        /// ao peso (valor do produto). Resíduo de arredondamento vai para o último item.
        /// </summary>
        public static decimal[] Ratear(decimal totalCabecalho, decimal[] proprios, decimal[] pesos)
        {
            var n = proprios.Length;
            var res = (decimal[])proprios.Clone();
            var restante = R2(totalCabecalho - proprios.Sum());
            if (restante <= 0m || n == 0) return res;

            var somaPesos = pesos.Sum();
            if (somaPesos <= 0m) { res[0] += restante; return res; }

            var acumulado = 0m;
            for (var k = 0; k < n; k++)
            {
                var parte = k == n - 1 ? restante - acumulado : R2(restante * pesos[k] / somaPesos);
                res[k] += parte;
                acumulado += parte;
            }
            return res;
        }

        private static MvaInfo? BuscarMva(IReadOnlyList<MvaInfo> mvas, string? uf, string? ncm)
        {
            if (string.IsNullOrWhiteSpace(uf) || string.IsNullOrWhiteSpace(ncm)) return null;
            var ncmDig = SomenteDigitos(ncm);
            return mvas.FirstOrDefault(m =>
                string.Equals(m.Uf?.Trim(), uf.Trim(), StringComparison.OrdinalIgnoreCase)
                && SomenteDigitos(m.Ncm) == ncmDig);
        }

        private static void Validar(EntradaTributacao e)
        {
            if (e.Itens == null || e.Itens.Count == 0)
                throw new UnprocessableEntityException("Informe ao menos um item para o cálculo dos tributos.");

            static void Neg(decimal v, string campo)
            {
                if (v < 0m) throw new UnprocessableEntityException($"{campo} não pode ser negativo.");
            }
            Neg(e.ValorFrete, "Frete"); Neg(e.ValorSeguro, "Seguro");
            Neg(e.ValorDesconto, "Desconto"); Neg(e.ValorDespesasAcessorias, "Despesas acessórias");

            for (var k = 0; k < e.Itens.Count; k++)
            {
                var i = e.Itens[k];
                var pre = $"Item {k + 1}: ";
                if (i.Quantidade <= 0m) throw new UnprocessableEntityException(pre + "quantidade deve ser maior que zero.");
                if (i.PrecoUnitario < 0m) throw new UnprocessableEntityException(pre + "preço unitário não pode ser negativo.");
                if (i.ValorDesconto < 0m || i.ValorFrete < 0m || i.ValorSeguro < 0m || i.ValorOutrasDespesas < 0m)
                    throw new UnprocessableEntityException(pre + "desconto, frete, seguro e despesas não podem ser negativos.");
                if (i.PercentualIcms < 0m || i.PercentualIcms > 100m)
                    throw new UnprocessableEntityException(pre + "percentual de ICMS deve estar entre 0 e 100.");
                if (i.PercentualIpi < 0m || i.PercentualIpi > 100m)
                    throw new UnprocessableEntityException(pre + "percentual de IPI deve estar entre 0 e 100.");
                if (string.IsNullOrWhiteSpace(i.Cfop))
                    throw new UnprocessableEntityException(pre + "CFOP não informado.");
            }
        }

        private static string SomenteDigitos(string? s)
            => string.IsNullOrEmpty(s) ? string.Empty : new string(s.Where(char.IsDigit).ToArray());

        private static string Inv(FormattableString s) => FormattableString.Invariant(s);

        private static decimal R2(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
        private static decimal R4(decimal v) => Math.Round(v, 4, MidpointRounding.AwayFromZero);
    }
}
