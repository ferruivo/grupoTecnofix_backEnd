using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data;

// Parte NAO scaffoldada do contexto (sobrevive a re-scaffold; ver Scripts/SQL/20261204_inventario.sql).
public partial class AppDbContext
{
    public virtual DbSet<Inventario> Inventarios { get; set; }
    public virtual DbSet<InventarioItem> InventarioItens { get; set; }

    private static void ConfigurarInventario(ModelBuilder mb)
    {
        mb.Entity<Inventario>(e =>
        {
            e.HasKey(x => x.IdInventario).HasName("PK_INVENTARIOS");
            e.ToTable("INVENTARIOS");
            e.Property(x => x.IdInventario).HasColumnName("ID_INVENTARIO");
            e.Property(x => x.DataAbertura).HasColumnType("datetime").HasColumnName("DATA_ABERTURA");
            e.Property(x => x.IdUsuarioAbertura).HasColumnName("ID_USUARIO_ABERTURA");
            e.Property(x => x.Status).HasMaxLength(12).IsUnicode(false).HasColumnName("STATUS");
            e.Property(x => x.Observacao).HasMaxLength(500).IsUnicode(false).HasColumnName("OBSERVACAO");
            e.Property(x => x.FiltroIdProduto).HasColumnName("FILTRO_ID_PRODUTO");
            e.Property(x => x.FiltroIdLote).HasColumnName("FILTRO_ID_LOTE");
            e.Property(x => x.FiltroPrateleira).HasMaxLength(45).IsUnicode(false).HasColumnName("FILTRO_PRATELEIRA");
            e.Property(x => x.DataFechamento).HasColumnType("datetime").HasColumnName("DATA_FECHAMENTO");
            e.Property(x => x.IdUsuarioFechamento).HasColumnName("ID_USUARIO_FECHAMENTO");
        });

        mb.Entity<InventarioItem>(e =>
        {
            e.HasKey(x => x.IdInventarioItem).HasName("PK_INVENTARIOS_ITENS");
            e.ToTable("INVENTARIOS_ITENS");
            e.Property(x => x.IdInventarioItem).HasColumnName("ID_INVENTARIO_ITEM");
            e.Property(x => x.IdInventario).HasColumnName("ID_INVENTARIO");
            e.Property(x => x.IdLote).HasColumnName("ID_LOTE");
            e.Property(x => x.IdProduto).HasColumnName("ID_PRODUTO");
            e.Property(x => x.SaldoSistema).HasColumnType("decimal(16, 3)").HasColumnName("SALDO_SISTEMA");
            e.Property(x => x.SaldoContado).HasColumnType("decimal(16, 3)").HasColumnName("SALDO_CONTADO");
            e.Property(x => x.Diferenca).HasColumnType("decimal(16, 3)").HasColumnName("DIFERENCA");
            e.Property(x => x.DataContagem).HasColumnType("datetime").HasColumnName("DATA_CONTAGEM");
            e.Property(x => x.IdUsuarioContagem).HasColumnName("ID_USUARIO_CONTAGEM");
            e.Property(x => x.AjusteAplicado).HasColumnType("decimal(16, 3)").HasColumnName("AJUSTE_APLICADO");
            e.Property(x => x.QuantidadeLoteAnterior).HasColumnType("decimal(16, 3)").HasColumnName("QUANTIDADE_LOTE_ANTERIOR");
            e.Property(x => x.QuantidadeLoteNova).HasColumnType("decimal(16, 3)").HasColumnName("QUANTIDADE_LOTE_NOVA");

            e.HasOne(x => x.Inventario).WithMany(x => x.Itens)
                .HasForeignKey(x => x.IdInventario)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_INVENTARIOS_ITENS_INVENTARIO");
        });
    }
}
