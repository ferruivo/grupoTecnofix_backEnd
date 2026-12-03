namespace GrupoTecnofix_Api.Models;

/// <summary>
/// Valores de importação do item, lidos da planilha do despachante (mesmas 28 colunas do leitor legado).
/// Percentuais em % (a planilha traz fração; o leitor converte). NÃO scaffoldada.
/// </summary>
public class NotaFiscalItemImportacao
{
    public long IdNotaFiscalItem { get; set; }
    public string NumeroDi { get; set; } = null!;
    public int Adicao { get; set; }
    public int SequencialAdicao { get; set; }
    public string CodigoFabricante { get; set; } = null!;
    public decimal PesoBruto { get; set; }
    public decimal PesoLiquido { get; set; }
    public decimal Vmle { get; set; }
    public decimal Frete { get; set; }
    public decimal Seguro { get; set; }
    public decimal ValorAduaneiro { get; set; }
    public decimal PercentualIi { get; set; }
    public decimal ValorIi { get; set; }
    public decimal BaseIpi { get; set; }
    public decimal PercentualIpi { get; set; }
    public decimal ValorIpi { get; set; }
    public decimal BasePisCofins { get; set; }
    public decimal PercentualPis { get; set; }
    public decimal ValorPis { get; set; }
    public decimal PercentualCofins { get; set; }
    public decimal ValorCofins { get; set; }
    public decimal TaxaSiscomex { get; set; }
    public decimal Afrmm { get; set; }
    public decimal BaseIcms { get; set; }
    public decimal PercentualIcms { get; set; }
    public decimal ValorIcms { get; set; }
}

/// <summary>Navegação NÃO scaffoldada (sobrevive a re-scaffold de NotaFiscalItem.cs).</summary>
public partial class NotaFiscalItem
{
    public virtual NotaFiscalItemImportacao? Importacao { get; set; }
}
