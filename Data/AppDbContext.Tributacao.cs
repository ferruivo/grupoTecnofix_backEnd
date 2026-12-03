using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data;

// Parte NÃO scaffoldada do contexto (ver Scripts/SQL/20261130_tributacao_parametros.sql).
// Chamada por OnModelCreatingPartial em AppDbContext.ConsumoLoteEtiqueta.cs (só pode haver uma implementação do método parcial).
public partial class AppDbContext
{
    public virtual DbSet<TributacaoExcecaoProduto> TributacaoExcecoesProduto { get; set; }
    public virtual DbSet<TributacaoMva> TributacaoMvas { get; set; }
    public virtual DbSet<TributacaoClienteSt> TributacaoClientesSt { get; set; }
    public virtual DbSet<TributacaoDifalUf> TributacaoDifalUfs { get; set; }
    public virtual DbSet<TributacaoSimplesAliquota> TributacaoSimplesAliquotas { get; set; }
    public virtual DbSet<TributacaoIbsCbsAliquota> TributacaoIbsCbsAliquotas { get; set; }

    private static void ConfigurarTributacao(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TributacaoExcecaoProduto>(e =>
        {
            e.HasKey(x => x.IdTributacaoExcecaoProduto).HasName("PK_TRIBUTACAO_EXCECAO_PRODUTO");
            e.ToTable("TRIBUTACAO_EXCECAO_PRODUTO");
            e.Property(x => x.IdTributacaoExcecaoProduto).HasColumnName("ID_TRIBUTACAO_EXCECAO_PRODUTO");
            e.Property(x => x.CodigoProduto).HasMaxLength(40).IsUnicode(false).HasColumnName("CODIGO_PRODUTO");
            e.Property(x => x.CstPis).HasMaxLength(3).IsUnicode(false).HasColumnName("CST_PIS");
            e.Property(x => x.CstCofins).HasMaxLength(3).IsUnicode(false).HasColumnName("CST_COFINS");
            e.Property(x => x.Observacao).HasMaxLength(200).IsUnicode(false).HasColumnName("OBSERVACAO");
            e.Property(x => x.Ativo).HasColumnName("ATIVO");
        });

        modelBuilder.Entity<TributacaoMva>(e =>
        {
            e.HasKey(x => x.IdTributacaoMva).HasName("PK_TRIBUTACAO_MVA");
            e.ToTable("TRIBUTACAO_MVA");
            e.Property(x => x.IdTributacaoMva).HasColumnName("ID_TRIBUTACAO_MVA");
            e.Property(x => x.Uf).HasMaxLength(2).IsFixedLength().IsUnicode(false).HasColumnName("UF");
            e.Property(x => x.Ncm).HasMaxLength(10).IsUnicode(false).HasColumnName("NCM");
            e.Property(x => x.Mva).HasColumnType("decimal(9, 4)").HasColumnName("MVA");
            e.Property(x => x.IcmsInterno).HasColumnType("decimal(9, 4)").HasColumnName("ICMS_INTERNO");
            e.Property(x => x.IcmsInterestadual).HasColumnType("decimal(9, 4)").HasColumnName("ICMS_INTERESTADUAL");
            e.Property(x => x.Ativo).HasColumnName("ATIVO");
        });

        modelBuilder.Entity<TributacaoDifalUf>(e =>
        {
            e.HasKey(x => x.Uf).HasName("PK_TRIBUTACAO_DIFAL_UF");
            e.ToTable("TRIBUTACAO_DIFAL_UF");
            e.Property(x => x.Uf).HasMaxLength(2).IsFixedLength().IsUnicode(false).ValueGeneratedNever().HasColumnName("UF");
            e.Property(x => x.AliquotaInterna).HasColumnType("decimal(9, 4)").HasColumnName("ALIQUOTA_INTERNA");
            e.Property(x => x.AliquotaFcp).HasColumnType("decimal(9, 4)").HasColumnName("ALIQUOTA_FCP");
            e.Property(x => x.BaseDupla).HasColumnName("BASE_DUPLA");
            e.Property(x => x.Ativo).HasColumnName("ATIVO");
        });

        modelBuilder.Entity<TributacaoIbsCbsAliquota>(e =>
        {
            e.HasKey(x => x.Ano).HasName("PK_TRIBUTACAO_IBSCBS_ALIQUOTA");
            e.ToTable("TRIBUTACAO_IBSCBS_ALIQUOTA");
            e.Property(x => x.Ano).ValueGeneratedNever().HasColumnName("ANO");
            e.Property(x => x.AliquotaIbsUf).HasColumnType("decimal(9, 4)").HasColumnName("ALIQUOTA_IBS_UF");
            e.Property(x => x.AliquotaIbsMun).HasColumnType("decimal(9, 4)").HasColumnName("ALIQUOTA_IBS_MUN");
            e.Property(x => x.AliquotaCbs).HasColumnType("decimal(9, 4)").HasColumnName("ALIQUOTA_CBS");
        });

        modelBuilder.Entity<TributacaoSimplesAliquota>(e =>
        {
            e.HasKey(x => new { x.Ano, x.Mes }).HasName("PK_TRIBUTACAO_SIMPLES_ALIQUOTA");
            e.ToTable("TRIBUTACAO_SIMPLES_ALIQUOTA");
            e.Property(x => x.Ano).ValueGeneratedNever().HasColumnName("ANO");
            e.Property(x => x.Mes).ValueGeneratedNever().HasColumnName("MES");
            e.Property(x => x.AliquotaIbs).HasColumnType("decimal(9, 4)").HasColumnName("ALIQUOTA_IBS");
            e.Property(x => x.AliquotaCbs).HasColumnType("decimal(9, 4)").HasColumnName("ALIQUOTA_CBS");
        });

        modelBuilder.Entity<TributacaoClienteSt>(e =>
        {
            e.HasKey(x => x.IdCliente).HasName("PK_TRIBUTACAO_CLIENTE_ST");
            e.ToTable("TRIBUTACAO_CLIENTE_ST");
            e.Property(x => x.IdCliente).ValueGeneratedNever().HasColumnName("ID_CLIENTE");
            e.Property(x => x.Ativo).HasColumnName("ATIVO");
        });
    }
}
