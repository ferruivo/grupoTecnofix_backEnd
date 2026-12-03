using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data;

// Parte NÃO scaffoldada à mão-livre do contexto (origem: Scripts/SQL/20261202_financeiro.sql).
// Chamada por OnModelCreatingPartial em AppDbContext.ConsumoLoteEtiqueta.cs (só pode haver uma implementação do método parcial).
// Se um dia houver re-scaffold completo, remover este arquivo e as 15 classes duplicadas em Models/, pois o scaffold completo as gerará.
public partial class AppDbContext
{
    public virtual DbSet<BaixaPagar> BaixaPagars { get; set; }

    public virtual DbSet<BaixaReceber> BaixaRecebers { get; set; }

    public virtual DbSet<ClienteDiaPagamento> ClienteDiaPagamentos { get; set; }

    public virtual DbSet<ContaBancarium> ContaBancaria { get; set; }

    public virtual DbSet<ParcelaPagar> ParcelaPagars { get; set; }

    public virtual DbSet<ParcelaReceber> ParcelaRecebers { get; set; }

    public virtual DbSet<PendenciaFinanceira> PendenciaFinanceiras { get; set; }

    public virtual DbSet<PlanoContum> PlanoConta { get; set; }

    public virtual DbSet<Remessa> Remessas { get; set; }

    public virtual DbSet<RemessaItem> RemessaItems { get; set; }

    public virtual DbSet<Retorno> Retornos { get; set; }

    public virtual DbSet<RetornoItem> RetornoItems { get; set; }

    public virtual DbSet<TipoPagamento> TipoPagamentos { get; set; }

    public virtual DbSet<TituloPagar> TituloPagars { get; set; }

    public virtual DbSet<TituloReceber> TituloRecebers { get; set; }


    private static void ConfigurarFinanceiro(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BaixaPagar>(entity =>
        {
            entity.HasIndex(e => e.IdBaixaEstornada, "IX_BaixaPagar_IdBaixaEstornada").HasFilter("([IdBaixaEstornada] IS NOT NULL)");

            entity.Property(e => e.DataBaixa).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.DataCadastro).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdBaixaEstornadaNavigation).WithMany(p => p.InverseIdBaixaEstornadaNavigation).HasConstraintName("FK_BaixaPagar_IdBaixaEstornada");

            entity.HasOne(d => d.IdParcelaPagarNavigation).WithMany(p => p.BaixaPagars)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BaixaPagar_IdParcelaPagar");
        });

        modelBuilder.Entity<BaixaReceber>(entity =>
        {
            entity.HasIndex(e => e.IdBaixaEstornada, "IX_BaixaReceber_IdBaixaEstornada").HasFilter("([IdBaixaEstornada] IS NOT NULL)");

            entity.HasIndex(e => e.IdRetorno, "IX_BaixaReceber_IdRetorno").HasFilter("([IdRetorno] IS NOT NULL)");

            entity.Property(e => e.DataBaixa).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.DataCadastro).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdBaixaEstornadaNavigation).WithMany(p => p.InverseIdBaixaEstornadaNavigation).HasConstraintName("FK_BaixaReceber_IdBaixaEstornada");

            entity.HasOne(d => d.IdParcelaReceberNavigation).WithMany(p => p.BaixaRecebers)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BaixaReceber_IdParcelaReceber");

            entity.HasOne(d => d.IdRetornoNavigation).WithMany(p => p.BaixaRecebers).HasConstraintName("FK_BaixaReceber_IdRetorno");
        });

        modelBuilder.Entity<ClienteDiaPagamento>(entity =>
        {
            entity.Property(e => e.DataCadastro).HasDefaultValueSql("(sysdatetime())");
        });

        modelBuilder.Entity<ContaBancarium>(entity =>
        {
            entity.HasIndex(e => e.IdEmpresa, "UX_ContaBancaria_Padrao_Empresa")
                .IsUnique()
                .HasFilter("([Padrao]=(1))");

            entity.Property(e => e.Ativo).ValueGeneratedNever(); // sem default do EF: Ativo=false deve gravar false (o DEFAULT 1 do DDL vale so para insert SQL direto)
            entity.Property(e => e.DataCadastro).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.EstrategiaNossoNumero).HasDefaultValue("NF_PARCELA");
            entity.Property(e => e.ProximaSequenciaRemessa).HasDefaultValue(1);
        });

        modelBuilder.Entity<ParcelaPagar>(entity =>
        {
            entity.Property(e => e.DataCadastro).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.Status).HasDefaultValue("ABERTA");

            entity.HasOne(d => d.IdContaBancariaNavigation).WithMany(p => p.ParcelaPagars).HasConstraintName("FK_ParcelaPagar_IdContaBancaria");

            entity.HasOne(d => d.IdTituloPagarNavigation).WithMany(p => p.ParcelaPagars)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ParcelaPagar_IdTituloPagar");
        });

        modelBuilder.Entity<ParcelaReceber>(entity =>
        {
            entity.HasIndex(e => new { e.IdContaBancaria, e.NossoNumero }, "IX_ParcelaReceber_NossoNumero").HasFilter("([NossoNumero] IS NOT NULL)");

            entity.Property(e => e.DataCadastro).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Desdobramento).IsFixedLength();
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.Status).HasDefaultValue("ABERTA");

            entity.HasOne(d => d.IdContaBancariaNavigation).WithMany(p => p.ParcelaRecebers).HasConstraintName("FK_ParcelaReceber_IdContaBancaria");

            entity.HasOne(d => d.IdRemessaVigenteNavigation).WithMany(p => p.ParcelaRecebers).HasConstraintName("FK_ParcelaReceber_IdRemessaVigente");

            entity.HasOne(d => d.IdTituloReceberNavigation).WithMany(p => p.ParcelaRecebers)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ParcelaReceber_IdTituloReceber");
        });

        modelBuilder.Entity<PendenciaFinanceira>(entity =>
        {
            entity.HasIndex(e => new { e.IdNotaFiscal, e.Tipo }, "UX_PendenciaFinanceira_NF_Tipo_Aberta")
                .IsUnique()
                .HasFilter("([Resolvida]=(0))");

            entity.Property(e => e.DataCadastro).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Tentativas).HasDefaultValue(1);
        });

        modelBuilder.Entity<PlanoContum>(entity =>
        {
            entity.Property(e => e.Ativo).ValueGeneratedNever(); // sem default do EF: Ativo=false deve gravar false (o DEFAULT 1 do DDL vale so para insert SQL direto)
            entity.Property(e => e.DataCadastro).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Natureza).IsFixedLength();

            entity.HasOne(d => d.IdPaiNavigation).WithMany(p => p.InverseIdPaiNavigation).HasConstraintName("FK_PlanoConta_IdPai");
        });

        modelBuilder.Entity<Remessa>(entity =>
        {
            entity.Property(e => e.DataCadastro).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.GeradaEm).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Status).HasDefaultValue("GERADA");

            entity.HasOne(d => d.IdContaBancariaNavigation).WithMany(p => p.Remessas)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Remessa_IdContaBancaria");
        });

        modelBuilder.Entity<RemessaItem>(entity =>
        {
            entity.Property(e => e.DataCadastro).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdParcelaReceberNavigation).WithMany(p => p.RemessaItems)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RemessaItem_IdParcelaReceber");

            entity.HasOne(d => d.IdRemessaNavigation).WithMany(p => p.RemessaItems)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RemessaItem_IdRemessa");
        });

        modelBuilder.Entity<Retorno>(entity =>
        {
            entity.Property(e => e.DataCadastro).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.ProcessadoEm).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdContaBancariaNavigation).WithMany(p => p.Retornos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Retorno_IdContaBancaria");
        });

        modelBuilder.Entity<RetornoItem>(entity =>
        {
            entity.Property(e => e.DataCadastro).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.IdParcelaReceberNavigation).WithMany(p => p.RetornoItems).HasConstraintName("FK_RetornoItem_IdParcelaReceber");

            entity.HasOne(d => d.IdRetornoNavigation).WithMany(p => p.RetornoItems)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RetornoItem_IdRetorno");
        });

        modelBuilder.Entity<TipoPagamento>(entity =>
        {
            entity.Property(e => e.Ativo).ValueGeneratedNever(); // sem default do EF: Ativo=false deve gravar false (o DEFAULT 1 do DDL vale so para insert SQL direto)
            entity.Property(e => e.DataCadastro).HasDefaultValueSql("(sysdatetime())");
        });

        modelBuilder.Entity<TituloPagar>(entity =>
        {
            entity.Property(e => e.DataCadastro).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Status).HasDefaultValue("ABERTO");

            entity.HasOne(d => d.IdPlanoContaNavigation).WithMany(p => p.TituloPagars).HasConstraintName("FK_TituloPagar_IdPlanoConta");

            entity.HasOne(d => d.IdTipoPagamentoNavigation).WithMany(p => p.TituloPagars).HasConstraintName("FK_TituloPagar_IdTipoPagamento");
        });

        modelBuilder.Entity<TituloReceber>(entity =>
        {
            entity.Property(e => e.DataCadastro).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Status).HasDefaultValue("ABERTO");
        });
    }
}
