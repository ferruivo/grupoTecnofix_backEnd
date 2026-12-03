using GrupoTecnofix_Api.Dtos.Acbr;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Financeiro
{
    /// <param name="VNF">vNF transmitido (ja deduzida a desoneracao SUFRAMA).</param>
    /// <param name="VICMSDeson">vICMSDeson do total (7% dos produtos no caso SUFRAMA); 0 fora de SUFRAMA.</param>
    /// <param name="Parcelas">Parcelas calculadas pela fonte unica com total = VNF; null/vazio quando a cobranca nao se aplica.</param>
    /// <param name="Cfop">Codigo do CFOP da natureza (ex.: "5102"); define tPag.</param>
    /// <param name="TipoOperacaoCfop">Cfop.TipoOperacao ('S' = saida).</param>
    /// <param name="VendaCfop">Cfop.Venda ('S' = operacao de venda).</param>
    /// <param name="FinNFe">finNFe da NF: 3 (ajuste) e 4 (devolucao) sempre vao com tPag 90 (regra SEFAZ).</param>
    public record CobrancaNfeEntrada(
        long NumeroNota,
        DateOnly Emissao,
        decimal VNF,
        decimal VICMSDeson,
        bool Suframa,
        IReadOnlyList<ParcelaCalculada>? Parcelas,
        string? Cfop,
        string? TipoOperacaoCfop,
        string? VendaCfop,
        int FinNFe = 1);

    public record CobrancaNfeSaida(Pag Pag, Cobr? Cobr);

    /// <summary>
    /// Monta pag/detPag e cobr (fat/dup) da NF-e reproduzindo o legado (UComunicaSefaz.pas ~1730-1850). Funcao pura.
    /// </summary>
    public static class CobrancaNfeBuilder
    {
        /// <summary>CFOPs sem pagamento: legado envia tPag 90 (sem pagamento) em vez de boleto (UComunicaSefaz.pas ~1793).</summary>
        private static readonly HashSet<string> CfopsSemPagamento = new() { "1949", "6201", "1202", "2202", "5202", "5921", "6202" };

        private const string TPagBoletoBancario = "15";
        private const string TPagSemPagamento = "90";

        private static bool Eh(string? v, string esperado)
            => string.Equals(v?.Trim(), esperado, StringComparison.OrdinalIgnoreCase);

        /// <summary>Legado: tipoOperacao = 'S' (saida) e venda = 'S' (natureza de venda).</summary>
        public static bool ExigeCobranca(string? tipoOperacaoCfop, string? vendaCfop)
            => Eh(tipoOperacaoCfop, "S") && Eh(vendaCfop, "S");

        /// <summary>
        /// Nenhuma duplicata pode vencer antes da data de emissao transmitida (dhEmi). Sem ajuste silencioso de datas:
        /// o usuario corrige a data da NF ou a condicao de pagamento.
        /// </summary>
        /// <exception cref="BadRequestException">dVenc anterior a data do dhEmi.</exception>
        public static void ValidarVencimentos(Cobr? cobr, DateOnly dataEmissaoTransmitida)
        {
            if (cobr is null) return;
            foreach (var d in cobr.dup)
            {
                if (d.dVenc < dataEmissaoTransmitida)
                    throw new BadRequestException(
                        $"Vencimento da duplicata {d.nDup} ({d.dVenc:dd/MM/yyyy}) anterior à data de emissão transmitida ({dataEmissaoTransmitida:dd/MM/yyyy}); ajuste a data da NF ou a condição de pagamento.");
            }
        }

        public static CobrancaNfeSaida Montar(CobrancaNfeEntrada e)
        {
            var exige = ExigeCobranca(e.TipoOperacaoCfop, e.VendaCfop);
            var vNF = Math.Round(e.VNF, 2, MidpointRounding.AwayFromZero);

            Cobr? cobr = null;
            if (exige)
            {
                var parcelas = e.Parcelas;
                if (parcelas is null || parcelas.Count == 0)
                    throw new BadRequestException("Condição de pagamento inválida: nenhuma parcela calculada para a cobrança da NF-e.");
                if (vNF <= 0)
                    throw new BadRequestException("Condição de pagamento inválida: valor total da NF deve ser maior que zero.");
                if (parcelas.Sum(p => p.Valor) != vNF)
                    throw new BadRequestException("Condição de pagamento inválida: a soma das duplicatas difere do valor da NF.");

                var deson = e.Suframa ? Math.Round(e.VICMSDeson, 2, MidpointRounding.AwayFromZero) : 0m;
                cobr = new Cobr
                {
                    // Normal: vOrig = vLiq = vNF, vDesc = 0.
                    // SUFRAMA (legado): vOrig = produtos, vDesc = 7% dos produtos, vLiq = produtos - vDesc.
                    // Aqui vOrig = vNF + vICMSDeson: igual a "produtos" no caso do legado (sem frete/outros) e sempre coerente com vLiq.
                    fat = new Fat { nFat = e.NumeroNota.ToString(), vOrig = vNF + deson, vDesc = deson, vLiq = vNF },
                    // nDup = '00'+n no legado (vira '0010' a partir da 10a); aqui sempre 3 digitos. vDup = valor da parcela
                    // (o legado, em SUFRAMA, repetia o valor inteiro em cada duplicata).
                    dup = parcelas.Select(p => new Dup { nDup = p.Numero.ToString("000"), dVenc = p.Vencimento, vDup = p.Valor }).ToList()
                };
            }

            var cfop = (e.Cfop ?? string.Empty).Trim();
            var pag = new DetPag();
            // DESVIO DELIBERADO do legado: finNFe 3/4 (ajuste/devolucao) tambem vai com tPag 90, qualquer que seja o CFOP
            // (a SEFAZ exige tPag 90 nesses casos); o legado so olhava a lista de CFOPs.
            // Entrada (CFOP 1xxx/2xxx/3xxx, ex.: importação 3102): sem pagamento (o legado enviava tPag 99 com vPag 0).
            var entrada = cfop.Length == 4 && cfop[0] is '1' or '2' or '3';
            if (CfopsSemPagamento.Contains(cfop) || e.FinNFe is 3 or 4 || entrada)
            {
                pag.tPag = TPagSemPagamento; // sem pagamento: vPag 0, sem xPag e sem indPag
                pag.vPag = null; // swagger ACBr: vPag pode ser omitido quando tPag = 90
                pag.indPag = null;
            }
            else
            {
                pag.tPag = TPagBoletoBancario;
                pag.vPag = vNF;
                pag.indPag = IndPag(e.Emissao, cobr is null ? null : e.Parcelas);
            }
            return new CobrancaNfeSaida(new Pag { detPag = new List<DetPag> { pag } }, cobr);
        }

        /// <summary>
        /// Layout 4.00 detPag/indPag aceita so 0 (a vista) ou 1 (a prazo). O legado enviava 2 (ipOutras), valor que o layout nao admite.
        /// 1 quando ha mais de uma parcela ou a 1a vence depois da emissao; senao 0 (inclusive quando nao ha parcelas calculadas).
        /// </summary>
        private static int IndPag(DateOnly emissao, IReadOnlyList<ParcelaCalculada>? parcelas)
        {
            if (parcelas is null || parcelas.Count == 0) return 0;
            return parcelas.Count > 1 || parcelas[0].Vencimento > emissao ? 1 : 0;
        }
    }
}
