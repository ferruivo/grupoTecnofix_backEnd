namespace GrupoTecnofix_Api.Models;

// Adicionado manualmente (nao scaffoldado) - reaplicar apos re-scaffold. Ver Scripts/SQL/20261204_inventario.sql
public partial class Inventario
{
    public int IdInventario { get; set; }
    public DateTime DataAbertura { get; set; }
    public int? IdUsuarioAbertura { get; set; }
    /// <summary>ABERTO / CONFIRMADO / ABANDONADO</summary>
    public string Status { get; set; } = "ABERTO";
    public string? Observacao { get; set; }
    // filtros usados na abertura (somente informativo)
    public int? FiltroIdProduto { get; set; }
    public int? FiltroIdLote { get; set; }
    public string? FiltroPrateleira { get; set; }
    public DateTime? DataFechamento { get; set; }
    public int? IdUsuarioFechamento { get; set; }

    public virtual ICollection<InventarioItem> Itens { get; set; } = new List<InventarioItem>();
}

public partial class InventarioItem
{
    public int IdInventarioItem { get; set; }
    public int IdInventario { get; set; }
    public int IdLote { get; set; }
    public int IdProduto { get; set; }
    /// <summary>Foto do saldo do lote na abertura (Quantidade - QtdUtilizada).</summary>
    public decimal SaldoSistema { get; set; }
    /// <summary>Saldo contado fisicamente (null = nao contado; nao gera ajuste).</summary>
    public decimal? SaldoContado { get; set; }
    /// <summary>SaldoContado - SaldoSistema (null enquanto nao contado).</summary>
    public decimal? Diferenca { get; set; }
    public DateTime? DataContagem { get; set; }
    public int? IdUsuarioContagem { get; set; }
    // preenchidos somente na confirmacao (trilha para reversao manual)
    public decimal? AjusteAplicado { get; set; }
    public decimal? QuantidadeLoteAnterior { get; set; }
    public decimal? QuantidadeLoteNova { get; set; }

    public virtual Inventario Inventario { get; set; } = null!;
}
