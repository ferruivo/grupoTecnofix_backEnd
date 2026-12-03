using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils.Tributacao;

namespace GrupoTecnofix_Api.BLL.Tributacao
{
    public enum RegimeTributario { Simples, Presumido, Real }

    public sealed record ExcecaoProdutoInfo(string CodigoProduto, string CstPis, string CstCofins);

    /// <summary>Alíquotas efetivas do Simples Nacional para IBS (pIBSSN) e CBS (pCBSSN) no mês de emissão (%).</summary>
    public sealed record AliquotasSimplesInfo(decimal IbsSn, decimal CbsSn);

    public sealed record MvaInfo(string Uf, string Ncm, decimal Mva, decimal IcmsInterno, decimal IcmsInterestadual);

    /// <summary>
    /// Parâmetros de DIFAL (EC 87/2015, LC 190/2022) da UF de destino: alíquota interna, FCP e se a UF adota base dupla
    /// ("por dentro": a base inclui o próprio ICMS do destino). Mantidos em TRIBUTACAO_DIFAL_UF.
    /// </summary>
    public sealed record DifalUfInfo(string Uf, decimal AliquotaInterna, decimal AliquotaFcp, bool BaseDupla);

    /// <summary>Parâmetros efetivos (já resolvidos: regime + alíquotas + exceções).</summary>
    public sealed class ParametrosTributarios
    {
        public RegimeTributario Regime { get; init; } = RegimeTributario.Presumido;
        public decimal AliquotaPis { get; init; } = TributacaoDefaults.PisPresumido;
        public decimal AliquotaCofins { get; init; } = TributacaoDefaults.CofinsPresumido;
        public bool PisCofinsExcluiIcmsBase { get; init; } = TributacaoDefaults.PisCofinsExcluiIcmsBase;
        public decimal AliquotaCreditoSn { get; init; }
        public decimal AliquotaIbsUf { get; init; } = TributacaoDefaults.IbsUf;
        public decimal AliquotaIbsMun { get; init; } = TributacaoDefaults.IbsMun;
        public decimal AliquotaCbs { get; init; } = TributacaoDefaults.Cbs;
        /// <summary>Ano de emissão usado para escolher a vigência de IBS/CBS.</summary>
        public int AnoReferencia { get; init; } = 2026;
        /// <summary>false = ano sem alíquotas de IBS/CBS definidas (não calcula; emissão do regime normal bloqueada).</summary>
        public bool IbsCbsDefinido { get; init; } = true;
        /// <summary>Simples (2027+): alíquotas efetivas de IBS/CBS do mês (apuração do Simples); null = não cadastradas.</summary>
        public AliquotasSimplesInfo? AliquotasSimples { get; init; }
        public IReadOnlyList<ExcecaoProdutoInfo> Excecoes { get; init; } = Array.Empty<ExcecaoProdutoInfo>();

        /// <summary>
        /// Resolve regime e alíquotas a partir de EMPRESA.REGIME ('S' Simples, 'P' Presumido, 'R' Real; 'N' legado = Presumido)
        /// e das alíquotas padrão em <see cref="TributacaoDefaults"/> (IBS/CBS pela vigência do ano de emissão).
        /// Regime desconhecido => aviso e comportamento Presumido.
        /// </summary>
        public static ParametrosTributarios Resolver(
            string? regimeEmpresa,
            decimal? aliquotaCreditoSn,
            IEnumerable<ExcecaoProdutoInfo>? excecoes,
            ICollection<string> avisos,
            int anoEmissao = 2026,
            AliquotasSimplesInfo? aliquotasSimples = null,
            TributacaoDefaults.AliquotasIbsCbs? aliquotasIbsCbsAno = null)
        {
            var r = (regimeEmpresa ?? string.Empty).Trim().ToUpperInvariant();
            RegimeTributario regime;
            switch (r)
            {
                case "S": regime = RegimeTributario.Simples; break;
                case "P": regime = RegimeTributario.Presumido; break;
                case "R": regime = RegimeTributario.Real; break;
                case "N":
                    avisos.Add("Regime 'N' tratado como Lucro Presumido.");
                    regime = RegimeTributario.Presumido;
                    break;
                default:
                    avisos.Add($"Regime da empresa '{regimeEmpresa}' desconhecido: aplicado comportamento Lucro Presumido.");
                    regime = RegimeTributario.Presumido;
                    break;
            }

            var real = regime == RegimeTributario.Real;

            if (regime == RegimeTributario.Simples && (aliquotaCreditoSn ?? 0m) <= 0m)
                avisos.Add("Alíquota de crédito do Simples (EMPRESA.ALIQUOTA_REC_ICMS) não informada: CSOSN 101 sairá com crédito zero.");

            // Regime normal: alíquotas do ano cadastradas (TRIBUTACAO_IBSCBS_ALIQUOTA) ou o padrão do código (2026).
            var ibs = aliquotasIbsCbsAno ?? TributacaoDefaults.ObterIbsCbs(anoEmissao);
            if (ibs is null && regime != RegimeTributario.Simples)
                avisos.Add($"Alíquotas de IBS/CBS não cadastradas para o ano {anoEmissao} (PUT /api/tributacao/ibscbs-aliquotas): IBS/CBS não calculados e a emissão no regime normal será bloqueada.");
            if (regime == RegimeTributario.Simples && anoEmissao >= TributacaoDefaults.AnoInicioIbsCbsSimples && aliquotasSimples is null)
                avisos.Add($"Simples Nacional: alíquotas efetivas de IBS/CBS do mês não cadastradas (tributacao/simples-aliquotas); a emissão será bloqueada.");

            return new ParametrosTributarios
            {
                Regime = regime,
                // PIS/COFINS extintos a partir de 2027: alíquota zero (grupo enviado com CST 08).
                AliquotaPis = anoEmissao >= TributacaoDefaults.AnoFimPisCofins ? 0m : real ? TributacaoDefaults.PisReal : TributacaoDefaults.PisPresumido,
                AliquotaCofins = anoEmissao >= TributacaoDefaults.AnoFimPisCofins ? 0m : real ? TributacaoDefaults.CofinsReal : TributacaoDefaults.CofinsPresumido,
                PisCofinsExcluiIcmsBase = TributacaoDefaults.PisCofinsExcluiIcmsBase,
                AliquotaCreditoSn = aliquotaCreditoSn ?? 0m,
                AliquotaIbsUf = ibs?.IbsUf ?? 0m,
                AliquotaIbsMun = ibs?.IbsMun ?? 0m,
                AliquotaCbs = ibs?.Cbs ?? 0m,
                AnoReferencia = anoEmissao,
                IbsCbsDefinido = ibs is not null,
                AliquotasSimples = aliquotasSimples,
                Excecoes = excecoes?.ToList() ?? new List<ExcecaoProdutoInfo>()
            };
        }
    }

    public sealed class DestinatarioTributario
    {
        /// <summary>CPF/CNPJ (com ou sem máscara). 14 dígitos = CNPJ.</summary>
        public string? Documento { get; init; }
        public string? Uf { get; init; }
        /// <summary>Cliente com inscrição Suframa (Cliente.Suframa preenchido).</summary>
        public bool Suframa { get; init; }
        /// <summary>Código IBGE do município do destinatário (ZFM/ALC na reforma).</summary>
        public int? CodigoMunicipioIbge { get; init; }
        /// <summary>Cliente.IpiBc: base do ICMS inclui o IPI.</summary>
        public bool IpiBaseIcms { get; init; }
        /// <summary>Flag 'st' do legado (TRIBUTACAO_CLIENTE_ST).</summary>
        public bool CalculaSt { get; init; }
        /// <summary>indIEDest: 1 contribuinte, 2 isento, 9 não contribuinte (CPF ou sem IE). Padrão 1.</summary>
        public int IndIeDest { get; init; } = 1;
    }

    public sealed class ItemTributacaoEntrada
    {
        public string OrigemItem { get; init; } = string.Empty;
        public int IdProduto { get; init; }
        public string? CodigoProduto { get; init; }
        public string? DescricaoProduto { get; init; }
        public string? Ncm { get; init; }
        public string? CstIcms { get; init; }
        public string? CstIpi { get; init; }
        public string? Cfop { get; init; }
        public decimal Quantidade { get; init; }
        public decimal PrecoUnitario { get; init; }
        public decimal ValorDesconto { get; init; }
        public decimal ValorFrete { get; init; }
        public decimal ValorSeguro { get; init; }
        public decimal ValorOutrasDespesas { get; init; }
        public decimal PercentualIcms { get; init; }
        public decimal PercentualIpi { get; init; }
        /// <summary>Importação: valores da planilha do despachante; o motor só os repassa (sem recálculo).</summary>
        public Dtos.NotaFiscal.NotaFiscalItemImportacaoDto? Importacao { get; init; }
    }

    public sealed class EntradaTributacao
    {
        public ParametrosTributarios Parametros { get; init; } = new();
        public DateOnly DataEmissao { get; init; }
        public int IdNaturezaOperacao { get; init; }
        /// <summary>Natureza de venda (CFOP.VENDA = 'S'); PIS/COFINS só incidem em venda.</summary>
        public bool NaturezaVenda { get; init; } = true;
        public DestinatarioTributario Destinatario { get; init; } = new();
        /// <summary>UF do emitente (empresa): define operação interestadual para o DIFAL.</summary>
        public string? UfEmitente { get; init; }
        /// <summary>Parâmetros de DIFAL da UF do destinatário (null = não cadastrados).</summary>
        public DifalUfInfo? Difal { get; init; }
        public IReadOnlyList<MvaInfo> Mvas { get; init; } = Array.Empty<MvaInfo>();
        public decimal ValorFrete { get; init; }
        public decimal ValorSeguro { get; init; }
        public decimal ValorDesconto { get; init; }
        public decimal ValorDespesasAcessorias { get; init; }
        public IReadOnlyList<ItemTributacaoEntrada> Itens { get; init; } = Array.Empty<ItemTributacaoEntrada>();
        /// <summary>Avisos gerados na montagem da entrada (ex.: parâmetros ausentes).</summary>
        public IReadOnlyList<string> Avisos { get; init; } = Array.Empty<string>();
    }
}
