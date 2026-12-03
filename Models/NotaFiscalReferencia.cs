namespace GrupoTecnofix_Api.Models;

/// <summary>
/// Documento referenciado pela NF-e (ide/NFref/refNFe). Tabela NotaFiscalReferencia
/// (Scripts/SQL/20261203_nota_fiscal_referencia.sql). NÃO scaffoldada.
/// </summary>
public class NotaFiscalReferencia
{
    public long IdNotaFiscalReferencia { get; set; }
    public long IdNotaFiscal { get; set; }
    /// <summary>Chave de acesso de 44 posições (dígitos; letras na parte do CNPJ alfanumérico).</summary>
    public string ChaveAcesso { get; set; } = null!;
}

/// <summary>Navegação NÃO scaffoldada (arquivo próprio: sobrevive a re-scaffold de NotaFiscal.cs).</summary>
public partial class NotaFiscal
{
    public virtual ICollection<NotaFiscalReferencia> NotaFiscalReferencias { get; set; } = new List<NotaFiscalReferencia>();
}
