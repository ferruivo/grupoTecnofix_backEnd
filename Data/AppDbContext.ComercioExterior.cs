using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data;

// Parte NÃO scaffoldada (Scripts/SQL/20261203_nota_fiscal_comercio_exterior.sql).
// Chamada por OnModelCreatingPartial em AppDbContext.ConsumoLoteEtiqueta.cs.
public partial class AppDbContext
{
    public virtual DbSet<NotaFiscalComercioExterior> NotaFiscalComercioExteriores { get; set; }
    public virtual DbSet<NotaFiscalItemImportacao> NotaFiscalItemImportacoes { get; set; }

    private static void ConfigurarComercioExterior(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<NotaFiscalComercioExterior>(e =>
        {
            e.HasKey(x => x.IdNotaFiscal).HasName("PK_NotaFiscalComercioExterior");
            e.ToTable("NotaFiscalComercioExterior");
            e.Property(x => x.IdNotaFiscal).ValueGeneratedNever();
            e.Property(x => x.CodigoPais).HasMaxLength(4).IsUnicode(false);
            e.Property(x => x.NomePais).HasMaxLength(60).IsUnicode(false);
            e.Property(x => x.IdEstrangeiro).HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.UfEmbarque).HasMaxLength(2).IsFixedLength().IsUnicode(false);
            e.Property(x => x.LocalEmbarque).HasMaxLength(60).IsUnicode(false);
            e.Property(x => x.LocalDespacho).HasMaxLength(60).IsUnicode(false);
            e.Property(x => x.LocalDesembaraco).HasMaxLength(60).IsUnicode(false);
            e.Property(x => x.UfDesembaraco).HasMaxLength(2).IsFixedLength().IsUnicode(false);
            e.Property(x => x.CnpjAdquirente).HasMaxLength(14).IsUnicode(false);
            e.Property(x => x.UfAdquirente).HasMaxLength(2).IsFixedLength().IsUnicode(false);
        });

        modelBuilder.Entity<NotaFiscal>()
            .HasOne(n => n.ComercioExterior)
            .WithOne()
            .HasForeignKey<NotaFiscalComercioExterior>(c => c.IdNotaFiscal)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_NotaFiscalComercioExterior_NotaFiscal");

        modelBuilder.Entity<NotaFiscalItemImportacao>(e =>
        {
            e.HasKey(x => x.IdNotaFiscalItem).HasName("PK_NotaFiscalItemImportacao");
            e.ToTable("NotaFiscalItemImportacao");
            e.Property(x => x.IdNotaFiscalItem).ValueGeneratedNever();
            e.Property(x => x.NumeroDi).HasMaxLength(15).IsUnicode(false);
            e.Property(x => x.CodigoFabricante).HasMaxLength(60).IsUnicode(false);
            foreach (var p in new[] { nameof(NotaFiscalItemImportacao.PesoBruto), nameof(NotaFiscalItemImportacao.PesoLiquido) })
                e.Property(p).HasColumnType("decimal(16, 4)");
            foreach (var p in new[]
            {
                nameof(NotaFiscalItemImportacao.Vmle), nameof(NotaFiscalItemImportacao.Frete), nameof(NotaFiscalItemImportacao.Seguro),
                nameof(NotaFiscalItemImportacao.ValorAduaneiro), nameof(NotaFiscalItemImportacao.ValorIi), nameof(NotaFiscalItemImportacao.BaseIpi),
                nameof(NotaFiscalItemImportacao.ValorIpi), nameof(NotaFiscalItemImportacao.BasePisCofins), nameof(NotaFiscalItemImportacao.ValorPis),
                nameof(NotaFiscalItemImportacao.ValorCofins), nameof(NotaFiscalItemImportacao.TaxaSiscomex), nameof(NotaFiscalItemImportacao.Afrmm),
                nameof(NotaFiscalItemImportacao.BaseIcms), nameof(NotaFiscalItemImportacao.ValorIcms)
            })
                e.Property(p).HasColumnType("decimal(16, 2)");
            foreach (var p in new[]
            {
                nameof(NotaFiscalItemImportacao.PercentualIi), nameof(NotaFiscalItemImportacao.PercentualIpi),
                nameof(NotaFiscalItemImportacao.PercentualPis), nameof(NotaFiscalItemImportacao.PercentualCofins),
                nameof(NotaFiscalItemImportacao.PercentualIcms)
            })
                e.Property(p).HasColumnType("decimal(9, 4)");
        });

        modelBuilder.Entity<NotaFiscalItem>()
            .HasOne(i => i.Importacao)
            .WithOne()
            .HasForeignKey<NotaFiscalItemImportacao>(x => x.IdNotaFiscalItem)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_NotaFiscalItemImportacao_NotaFiscalItem");
    }
}
