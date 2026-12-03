namespace GrupoTecnofix_Api.Utils
{
    /// <summary>
    /// Regras da reforma tributária (IBS/CBS/IS) usadas por preview, gravação e recálculo da NF-e.
    /// Fonte única: não replicar estas constantes/fórmulas em outros pontos.
    ///
    /// PREMISSA (não confirmada na NT 2025.002; vinda de fontes secundárias): em 2026 (ano de teste)
    /// IBS (0,1%) e CBS (0,9%) são calculados e informados no XML, com CST "000" e cClassTrib "000001",
    /// mas NÃO compõem o valor total da nota (vNF) — somá-los gera a Rejeição 1105.
    /// A partir de 2027-01-01 (data de emissão) IBS/CBS/IS passam a compor o total.
    /// </summary>
    public static class ReformaTributaria
    {
        public static readonly DateOnly InicioCompoeTotal = new(2027, 1, 1);

        // Defaults (as alíquotas efetivas vêm de TributacaoDefaults por ano de emissão; ver Utils/Tributacao/TributacaoDefaults.cs).
        public const decimal AliquotaIbsUfTeste = Tributacao.TributacaoDefaults.IbsUf;
        public const decimal AliquotaIbsMunTeste = Tributacao.TributacaoDefaults.IbsMun;
        public const decimal AliquotaCbsTeste = Tributacao.TributacaoDefaults.Cbs;

        public const string CstIbsCbs = "000";
        public const string CClassTribIbsCbs = "000001";

        public const string CstPisCofins = "01";
        public const decimal AliquotaPis = Tributacao.TributacaoDefaults.PisPresumido;
        public const decimal AliquotaCofins = Tributacao.TributacaoDefaults.CofinsPresumido;

        public static bool IbsCbsCompoeTotal(DateTime dataEmissao)
            => DateOnly.FromDateTime(dataEmissao) >= InicioCompoeTotal;

        public static bool IbsCbsCompoeTotal(DateOnly dataEmissao)
            => dataEmissao >= InicioCompoeTotal;

        /// <summary>
        /// Parcela da reforma (CBS + IBS UF + IBS Mun + IS) que compoe o total da nota; 0 antes de 2027-01-01.
        /// FONTE UNICA: usada por CalcularValorTotalNota (ValorNota) e pela emissao (vNFTot = vNF + este valor).
        /// </summary>
        public static decimal CalcularValorReforma(DateOnly dataEmissao, decimal valorCbs, decimal valorIbsUf, decimal valorIbsMunicipio, decimal valorIs)
            => IbsCbsCompoeTotal(dataEmissao)
                ? Math.Round(valorCbs + valorIbsUf + valorIbsMunicipio + valorIs, 2, MidpointRounding.AwayFromZero)
                : 0m;

        /// <summary>SUFRAMA: vNF deduz a desoneracao do ICMS (vNF = total - vICMSDeson).</summary>
        public static decimal DeduzirDesoneracaoIcms(decimal valorNota, decimal valorDesoneracaoIcms)
            => Math.Round(valorNota - valorDesoneracaoIcms, 2, MidpointRounding.AwayFromZero);

        /// <summary>
        /// Total da nota (vNF): produtos - desconto + frete + seguro + despesas + IPI + ICMS ST (+ II),
        /// e IBS/CBS/IS somente quando a data de emissão for >= 2027-01-01.
        /// </summary>
        public static decimal CalcularValorTotalNota(
            DateOnly dataEmissao,
            decimal valorProdutos,
            decimal valorDesconto,
            decimal valorFrete,
            decimal valorSeguro,
            decimal valorDespesas,
            decimal valorIpi,
            decimal valorIcmsSt,
            decimal valorImportacao,
            decimal valorCbs,
            decimal valorIbsUf,
            decimal valorIbsMunicipio,
            decimal valorIs)
        {
            var total = valorProdutos
                - valorDesconto
                + valorFrete
                + valorSeguro
                + valorDespesas
                + valorIpi
                + valorIcmsSt
                + valorImportacao;

            total += CalcularValorReforma(dataEmissao, valorCbs, valorIbsUf, valorIbsMunicipio, valorIs);

            return Math.Round(total, 2, MidpointRounding.AwayFromZero);
        }
    }
}
