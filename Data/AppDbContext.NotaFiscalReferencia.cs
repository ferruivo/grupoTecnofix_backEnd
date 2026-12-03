using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data;

// Parte NÃO scaffoldada (Scripts/SQL/20261203_nota_fiscal_referencia.sql).
// Chamada por OnModelCreatingPartial em AppDbContext.ConsumoLoteEtiqueta.cs.
public partial class AppDbContext
{
    public virtual DbSet<NotaFiscalReferencia> NotaFiscalReferencias { get; set; }

    private static void ConfigurarNotaFiscalReferencia(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<NotaFiscalReferencia>(e =>
        {
            e.HasKey(x => x.IdNotaFiscalReferencia).HasName("PK_NotaFiscalReferencia");
            e.ToTable("NotaFiscalReferencia");
            e.Property(x => x.ChaveAcesso).HasMaxLength(44).IsUnicode(false);
            e.HasIndex(x => new { x.IdNotaFiscal, x.ChaveAcesso }, "UX_NotaFiscalReferencia_Nota_Chave").IsUnique();
        });

        // Sem navegação de volta (evita ciclo na serialização do GET da nota, que devolve a entidade).
        modelBuilder.Entity<NotaFiscal>()
            .HasMany(n => n.NotaFiscalReferencias)
            .WithOne()
            .HasForeignKey(r => r.IdNotaFiscal)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_NotaFiscalReferencia_NotaFiscal");
    }
}
