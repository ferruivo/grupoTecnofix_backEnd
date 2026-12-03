namespace GrupoTecnofix_Api.Models;

// Entidades do motor de tributação (tabelas criadas por Scripts/SQL/20261130_tributacao_parametros.sql). NÃO scaffoldadas.

/// <summary>Produtos com CST de PIS/COFINS fixo (base/alíquota zero). NÃO scaffoldada.</summary>
public partial class TributacaoExcecaoProduto
{
    public int IdTributacaoExcecaoProduto { get; set; }
    public string CodigoProduto { get; set; } = null!;
    public string CstPis { get; set; } = null!;
    public string CstCofins { get; set; } = null!;
    public string? Observacao { get; set; }
    public bool Ativo { get; set; } = true;
}

/// <summary>MVA / ICMS-ST por UF + NCM. NÃO scaffoldada.</summary>
public partial class TributacaoMva
{
    public int IdTributacaoMva { get; set; }
    public string Uf { get; set; } = null!;
    public string Ncm { get; set; } = null!;
    public decimal Mva { get; set; }
    public decimal IcmsInterno { get; set; }
    public decimal IcmsInterestadual { get; set; }
    public bool Ativo { get; set; } = true;
}

/// <summary>DIFAL por UF de destino (Scripts/SQL/20261203_tributacao_difal_uf.sql). NÃO scaffoldada.</summary>
public partial class TributacaoDifalUf
{
    public string Uf { get; set; } = null!;
    public decimal AliquotaInterna { get; set; }
    public decimal AliquotaFcp { get; set; }
    public bool BaseDupla { get; set; }
    public bool Ativo { get; set; } = true;
}

/// <summary>Simples: alíquotas efetivas de IBS/CBS por mês (Scripts/SQL/20261203_tributacao_simples_aliquota.sql). NÃO scaffoldada.</summary>
/// <summary>
/// Alíquotas de IBS/CBS do regime normal por ano de emissão (CBS plena a partir de 2027; IBS de transição 0,05% + 0,05%
/// em 2027-2028, LC 214 art. 344). NÃO scaffoldada. Sem cadastro do ano vale o padrão do código (só 2026).
/// </summary>
public partial class TributacaoIbsCbsAliquota
{
    public int Ano { get; set; }
    public decimal AliquotaIbsUf { get; set; }
    public decimal AliquotaIbsMun { get; set; }
    public decimal AliquotaCbs { get; set; }
}

public partial class TributacaoSimplesAliquota
{
    public int Ano { get; set; }
    public int Mes { get; set; }
    public decimal AliquotaIbs { get; set; }
    public decimal AliquotaCbs { get; set; }
}

/// <summary>Clientes sujeitos a ICMS-ST (flag 'st' do legado). NÃO scaffoldada.</summary>
public partial class TributacaoClienteSt
{
    public int IdCliente { get; set; }
    public bool Ativo { get; set; } = true;
}
