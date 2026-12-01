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
    public record EmpresaTributacaoInfo(int IdEmpresa, string? Regime, decimal? AliquotaRecIcms);

    public record ClienteStInfo(int IdCliente, string Nome);

    public record ProdutoTributacaoInfo(int IdProduto, string Codigo, string Descricao, string Ncm, string CstIcms, string CstIpi);

    public record DestinatarioTributacaoInfo(string? Documento, string? Uf, bool Suframa, bool IpiBaseIcms, bool CalculaSt);
}
