namespace GrupoTecnofix_Api.Dtos.Tributacao
{
    public class ExcecaoProdutoDto
    {
        public string CodigoProduto { get; set; } = string.Empty;
        public string CstPis { get; set; } = string.Empty;
        public string CstCofins { get; set; } = string.Empty;
        public string? Observacao { get; set; }
    }

    /// <summary>GET /api/tributacao/parametros (somente leitura, derivado de EMPRESA + padrões do código).</summary>
    public class TributacaoParametrosDto
    {
        /// <summary>Valor bruto de EMPRESA.REGIME.</summary>
        public string Regime { get; set; } = string.Empty;
        /// <summary>"Simples Nacional" | "Lucro Presumido" | "Lucro Real".</summary>
        public string RegimeDescricao { get; set; } = string.Empty;
        public decimal AliquotaPis { get; set; }
        public decimal AliquotaCofins { get; set; }
        public bool PisCofinsExcluiIcmsBase { get; set; } = true;
        /// <summary>Vem de EMPRESA.ALIQUOTA_REC_ICMS.</summary>
        public decimal AliquotaCreditoSn { get; set; }
        public decimal AliquotaIbsUf { get; set; }
        public decimal AliquotaIbsMun { get; set; }
        public decimal AliquotaCbs { get; set; }
        public int AnoReferencia { get; set; }
        public List<string> Avisos { get; set; } = new();
        public List<ExcecaoProdutoDto> ExcecoesProduto { get; set; } = new();
    }

    public class TributacaoMvaDto
    {
        public string Uf { get; set; } = string.Empty;
        public string Ncm { get; set; } = string.Empty;
        public decimal Mva { get; set; }
        public decimal IcmsInterno { get; set; }
        public decimal IcmsInterestadual { get; set; }
        public bool Ativo { get; set; } = true;
    }

    /// <summary>GET/PUT /api/tributacao/difal-uf: parâmetros de DIFAL por UF de destino.</summary>
    public class TributacaoDifalUfDto
    {
        public string Uf { get; set; } = string.Empty;
        /// <summary>Alíquota interna da UF de destino, sem FCP (%).</summary>
        public decimal AliquotaInterna { get; set; }
        /// <summary>FCP da UF de destino (%), 0 se não houver.</summary>
        public decimal AliquotaFcp { get; set; }
        /// <summary>true = UF adota base dupla ("por dentro").</summary>
        public bool BaseDupla { get; set; }
        public bool Ativo { get; set; } = true;
    }

    /// <summary>
    /// GET/PUT /api/tributacao/ibscbs-aliquotas: alíquotas de IBS/CBS do regime normal por ano (pIBSUF, pIBSMun, pCBS).
    /// 2027-2028: IBS 0,05% + 0,05% (LC 214 art. 344); CBS = alíquota de referência publicada para o ano.
    /// </summary>
    public class TributacaoIbsCbsAliquotaDto
    {
        public int Ano { get; set; }
        public decimal AliquotaIbsUf { get; set; }
        public decimal AliquotaIbsMun { get; set; }
        public decimal AliquotaCbs { get; set; }
    }

    /// <summary>GET/PUT /api/tributacao/simples-aliquotas: alíquotas efetivas do Simples (IBS/CBS) por mês, a partir de 2027.</summary>
    public class TributacaoSimplesAliquotaDto
    {
        public int Ano { get; set; }
        public int Mes { get; set; }
        /// <summary>pIBSSN (%).</summary>
        public decimal AliquotaIbs { get; set; }
        /// <summary>pCBSSN (%).</summary>
        public decimal AliquotaCbs { get; set; }
    }

    public class ClienteStDto
    {
        public int IdCliente { get; set; }
        public string Nome { get; set; } = string.Empty;
    }

    /// <summary>GET/PUT /api/tributacao/st-clientes. O PUT lê só IdClientes; o GET devolve também Clientes (nomes).</summary>
    public class TributacaoClientesStDto
    {
        public List<int> IdClientes { get; set; } = new();
        public List<ClienteStDto> Clientes { get; set; } = new();
    }

    // ---- Leitura para o motor (projeções, sem entidades EF) ----
    public record EmpresaTributacaoInfo(int IdEmpresa, string? Regime, decimal? AliquotaRecIcms, string? Uf = null);

    public record ClienteStInfo(int IdCliente, string Nome);

    public record ProdutoTributacaoInfo(int IdProduto, string Codigo, string Descricao, string Ncm, string CstIcms, string CstIpi);

    /// <param name="IndIeDest">1 contribuinte, 2 isento, 9 não contribuinte (NfeCabecalhoRegras.IndIeDest).</param>
    public record DestinatarioTributacaoInfo(string? Documento, string? Uf, bool Suframa, bool IpiBaseIcms, bool CalculaSt, int IndIeDest = 1, int? CodigoMunicipioIbge = null);
}
