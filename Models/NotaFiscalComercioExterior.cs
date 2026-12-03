namespace GrupoTecnofix_Api.Models;

/// <summary>
/// Comércio exterior da nota (Scripts/SQL/20261203_nota_fiscal_comercio_exterior.sql). NÃO scaffoldada.
/// País/ID estrangeiro do destinatário; exportação (grupo exporta); importação (cabeçalho da DI).
/// </summary>
public class NotaFiscalComercioExterior
{
    public long IdNotaFiscal { get; set; }
    /// <summary>Código do país (tabela BACEN, ex.: 1600 China, 2402 Egito).</summary>
    public string? CodigoPais { get; set; }
    public string? NomePais { get; set; }
    public string? IdEstrangeiro { get; set; }

    // Exportação
    public string? UfEmbarque { get; set; }
    public string? LocalEmbarque { get; set; }
    public string? LocalDespacho { get; set; }

    // Importação (DI)
    public DateOnly? DataDi { get; set; }
    public string? LocalDesembaraco { get; set; }
    public string? UfDesembaraco { get; set; }
    public DateOnly? DataDesembaraco { get; set; }
    /// <summary>tpViaTransp: 1 marítima, 2 fluvial, 3 lacustre, 4 aérea, 5 postal, 6 ferroviária, 7 rodoviária...</summary>
    public int? ViaTransporte { get; set; }
    /// <summary>tpIntermedio: 1 conta própria, 2 conta e ordem, 3 encomenda.</summary>
    public int? Intermediacao { get; set; }
    public string? CnpjAdquirente { get; set; }
    public string? UfAdquirente { get; set; }
}

/// <summary>Navegação NÃO scaffoldada (sobrevive a re-scaffold de NotaFiscal.cs).</summary>
public partial class NotaFiscal
{
    public virtual NotaFiscalComercioExterior? ComercioExterior { get; set; }
}
