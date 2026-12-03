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
        /// Vigência de IBS/CBS por ano de emissão. Acrescentar uma linha por ano quando a alíquota for definida
        /// (2027+ NÃO inventados). Anos sem entrada usam a última vigente (ver <see cref="ResolverIbsCbs"/>).
        /// </summary>
        public static readonly IReadOnlyDictionary<int, AliquotasIbsCbs> IbsCbsPorAno = new Dictionary<int, AliquotasIbsCbs>
        {
            [2026] = new(IbsUf, IbsMun, Cbs),
        };

        /// <summary>Alíquotas do ano; se não houver entrada, usa a do último ano anterior (ou a primeira cadastrada) e devolve o ano usado.</summary>
        public static (AliquotasIbsCbs Aliquotas, int AnoUsado) ResolverIbsCbs(int ano)
        {
            if (IbsCbsPorAno.TryGetValue(ano, out var a)) return (a, ano);
            var anteriores = IbsCbsPorAno.Keys.Where(k => k <= ano).ToList();
            var usado = anteriores.Count > 0 ? anteriores.Max() : IbsCbsPorAno.Keys.Min();
            return (IbsCbsPorAno[usado], usado);
        }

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
