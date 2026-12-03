namespace GrupoTecnofix_Api.Utils.Tributacao
{
    /// <summary>
    /// Alíquotas padrão (por regime e vigência) e constantes de layout fiscal do motor de tributação.
    /// A configuração da empresa vem de EMPRESA (REGIME, ALIQUOTA_REC_ICMS); as alíquotas ficam aqui, no código.
    /// </summary>
    public static class TributacaoDefaults
    {
        // PIS/COFINS por regime: Presumido = cumulativo; Real = não cumulativo. Simples não calcula.
        public const decimal PisPresumido = 0.65m;
        public const decimal CofinsPresumido = 3.00m;
        public const decimal PisReal = 1.65m;
        public const decimal CofinsReal = 7.60m;

        /// <summary>Regra fixa: PIS/COFINS excluem o ICMS da base (STF, RE 574.706).</summary>
        public const bool PisCofinsExcluiIcmsBase = true;

        /// <summary>Alíquotas IBS/CBS (%) em um ano de vigência.</summary>
        public readonly record struct AliquotasIbsCbs(decimal IbsUf, decimal IbsMun, decimal Cbs);

        /// <summary>
        /// Vigência de IBS/CBS (regime normal) por ano de emissão. Acrescentar uma linha por ano quando as alíquotas
        /// forem definidas (2027+ NÃO inventadas). Ano sem entrada => IBS/CBS NÃO calculados e emissão bloqueada no
        /// regime normal (antes reaproveitava 2026, o que geraria rejeição 1026 em 2027: pIBSUF passa a 0,05% + 0,05%
        /// municipal, LC 214 art. 344, e a CBS deixa de ser 0,9%).
        /// </summary>
        public static readonly IReadOnlyDictionary<int, AliquotasIbsCbs> IbsCbsPorAno = new Dictionary<int, AliquotasIbsCbs>
        {
            [2026] = new(IbsUf, IbsMun, Cbs),
        };

        /// <summary>Alíquotas do ano de emissão; null se o ano não tiver alíquotas definidas (sem fallback).</summary>
        public static AliquotasIbsCbs? ObterIbsCbs(int ano)
            => IbsCbsPorAno.TryGetValue(ano, out var a) ? a : null;

        /// <summary>IBS de transição 2027-2028 (LC 214 art. 344): 0,05% UF + 0,05% Municipal. A CBS vem do cadastro do ano.</summary>
        public const decimal IbsUfTransicao = 0.05m;
        public const decimal IbsMunTransicao = 0.05m;
        public const int AnoFimIbsTransicao = 2028;

        /// <summary>
        /// PIS/COFINS extintos a partir de 2027 (LC 214 art. 544; EC 132 art. 126). O leiaute da NF-e continua exigindo os
        /// grupos PIS/COFINS (regras Q01-20/S01-20, sem exceção por ano): enviados como não tributados, CST 08
        /// (operação sem incidência), sem valores. CONFIRMAR O CST COM O CONTADOR.
        /// </summary>
        public const int AnoFimPisCofins = 2027;
        public const string CstPisCofinsExtinto = "08";

        /// <summary>Simples Nacional: IBS/CBS no documento a partir de 2027 (Ato Conjunto RFB/CGIBS 4, art. 1º §1º).</summary>
        public const int AnoInicioIbsCbsSimples = 2027;

        // Alíquotas de 2026 (ano de teste); também usadas por ReformaTributaria.
        public const decimal IbsUf = 0.10m;
        public const decimal IbsMun = 0.00m;
        public const decimal Cbs = 0.90m;

        // Suframa
        public const decimal SuframaAliquotaDesoneracaoIcms = 7m;
        public const string SuframaCodigoBeneficio = "SP010840";
        public const string SuframaMotivoDesoneracao = "7"; // motDesICMS = 7 (Suframa)
        public const string CstIcmsSuframa = "40";
        public const string CstIpiNaoTributado = "55";
        public const string CodigoEnquadramentoIpi = "109";
        /// <summary>cEnq padrão do IPI quando não há enquadramento específico (999 = tributação normal).</summary>
        public const string CodigoEnquadramentoIpiPadrao = "999";
        public const string CstPisCofinsSuframa = "09";

        // PIS/COFINS
        public const string CstPisCofinsTributado = "01";
        public const string CstPisCofinsOutras = "99";
        /// <summary>
        /// Simples Nacional: PIS/COFINS recolhidos no DAS; o motor não calcula, mas o leiaute exige o grupo.
        /// 99 (outras operações) com valores zero. CONFIRMAR COM O CONTADOR (o legado enviava 01 com zero).
        /// </summary>
        public const string CstPisCofinsSimples = "99";

        // ICMS-ST
        public const string CstIcmsSt = "10";

        // Simples Nacional
        public const string CsosnComCredito = "101";
        public const string CsosnSemCredito = "102";
        public const string CsosnOutros = "900";
        /// <summary>CSOSN 400: não tributada pelo Simples (remessas/outras saídas que não são venda).</summary>
        public const string CsosnNaoTributada = "400";

        // Naturezas (ID_CFOP legado) em que o Simples mantém vBC/vICMS no total (Delphi: idnatureza_op 1 e 5)
        public static readonly int[] NaturezasSimplesMantemTotalIcms = { 1, 5 };
    }
}
