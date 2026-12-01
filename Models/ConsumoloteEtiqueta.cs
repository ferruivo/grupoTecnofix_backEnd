namespace GrupoTecnofix_Api.Models;

/// <summary>
/// Consumo (liberação) por etiqueta. Criada por Scripts/SQL/20261130_consumolote_etiqueta.sql.
/// NÃO é scaffoldada: preservar em re-scaffold.
/// </summary>
public partial class ConsumoloteEtiqueta
{
    public int IdConsumoloteEtiqueta { get; set; }
    public int IdConsumolote { get; set; }
    public int? IdPedidoVenda { get; set; }
    public int? Item { get; set; }
    public int IdLote { get; set; }
    public int Etq { get; set; }
    public int Quantidade { get; set; }
    public DateTime? Data { get; set; }
    public string? Usuario { get; set; }
}
