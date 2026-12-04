using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data;

// Parte NÃO scaffoldada do contexto (sobrevive a re-scaffold; ver o script SQL 20261130_consumolote_etiqueta.sql).
public partial class AppDbContext
{
    public virtual DbSet<ConsumoloteEtiqueta> ConsumoloteEtiquetas { get; set; }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        ConfigurarTributacao(modelBuilder); // AppDbContext.Tributacao.cs
        ConfigurarFinanceiro(modelBuilder); // AppDbContext.Financeiro.cs
        ConfigurarNotaFiscalReferencia(modelBuilder); // AppDbContext.NotaFiscalReferencia.cs
        ConfigurarComercioExterior(modelBuilder); // AppDbContext.ComercioExterior.cs
        ConfigurarNaoConformidade(modelBuilder); // AppDbContext.NaoConformidade.cs
        ConfigurarInventario(modelBuilder); // AppDbContext.Inventario.cs

        modelBuilder.Entity<ConsumoloteEtiqueta>(entity =>
        {
            entity.HasKey(e => e.IdConsumoloteEtiqueta).HasName("PK_CONSUMOLOTE_ETIQUETA");

            entity.ToTable("CONSUMOLOTE_ETIQUETA");

            entity.HasIndex(e => new { e.IdLote, e.Etq }, "IX_CONSUMOLOTE_ETIQUETA_LOTE_ETQ");
            entity.HasIndex(e => new { e.IdPedidoVenda, e.Item }, "IX_CONSUMOLOTE_ETIQUETA_PEDIDO_ITEM");
            entity.HasIndex(e => e.IdConsumolote, "IX_CONSUMOLOTE_ETIQUETA_CONSUMOLOTE");

            entity.Property(e => e.IdConsumoloteEtiqueta).HasColumnName("ID_CONSUMOLOTE_ETIQUETA");
            entity.Property(e => e.IdConsumolote).HasColumnName("ID_CONSUMOLOTE");
            entity.Property(e => e.IdPedidoVenda).HasColumnName("IDPEDIDOVENDA");
            entity.Property(e => e.Item).HasColumnName("ITEM");
            entity.Property(e => e.IdLote).HasColumnName("ID_LOTE");
            entity.Property(e => e.Etq).HasColumnName("ETQ");
            entity.Property(e => e.Quantidade).HasColumnName("QUANTIDADE");
            entity.Property(e => e.Data).HasColumnType("datetime").HasColumnName("DATA");
            entity.Property(e => e.Usuario).HasMaxLength(50).HasColumnName("USUARIO");

            entity.HasOne<Consumolote>()
                .WithMany()
                .HasForeignKey(e => e.IdConsumolote)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CONSUMOLOTE_ETIQUETA_CONSUMOLOTE");
        });
    }
}
