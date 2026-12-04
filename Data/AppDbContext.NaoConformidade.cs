using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data;

// Parte NAO scaffoldada do contexto (sobrevive a re-scaffold; ver Scripts/SQL/20261204_nao_conformidade.sql).
public partial class AppDbContext
{
    public virtual DbSet<NaoConformidade> NaoConformidades { get; set; }
    public virtual DbSet<NaoConformidadeAcao> NaoConformidadeAcoes { get; set; }

    private static void ConfigurarNaoConformidade(ModelBuilder mb)
    {
        mb.Entity<NaoConformidade>(e =>
        {
            e.HasKey(x => x.IdNaoConformidade).HasName("PK_NAO_CONFORMIDADES");
            e.ToTable("NAO_CONFORMIDADES");

            e.Property(x => x.IdNaoConformidade).HasColumnName("ID_NAO_CONFORMIDADE");
            e.Property(x => x.Prazo).HasColumnType("date").HasColumnName("PRAZO");
            e.Property(x => x.Origem).HasMaxLength(40).IsUnicode(false).HasColumnName("ORIGEM");
            e.Property(x => x.TipoDestinatario).HasMaxLength(1).IsUnicode(false).IsFixedLength().HasColumnName("TIPO_DESTINATARIO");
            e.Property(x => x.IdDestinatario).HasColumnName("ID_DESTINATARIO");
            e.Property(x => x.IdLote).HasColumnName("ID_LOTE");
            e.Property(x => x.Qtd).HasColumnType("decimal(18, 4)").HasColumnName("QTD");
            e.Property(x => x.Nf).HasColumnName("NF");
            e.Property(x => x.TipoAcao).HasMaxLength(30).IsUnicode(false).HasColumnName("TIPO_ACAO");
            e.Property(x => x.Classe).HasMaxLength(10).IsUnicode(false).HasColumnName("CLASSE");
            e.Property(x => x.Recorrencia).HasColumnName("RECORRENCIA");
            e.Property(x => x.NumOcorrenciaAnterior).HasMaxLength(30).IsUnicode(false).HasColumnName("NUM_OCORRENCIA_ANTERIOR");
            e.Property(x => x.Descricao).IsUnicode(false).HasColumnName("DESCRICAO");
            e.Property(x => x.Parecer).HasMaxLength(20).IsUnicode(false).HasColumnName("PARECER");
            e.Property(x => x.QtdParecer).HasColumnType("decimal(18, 4)").HasColumnName("QTD_PARECER");
            e.Property(x => x.AutorizadoPor).HasMaxLength(100).IsUnicode(false).HasColumnName("AUTORIZADO_POR");
            e.Property(x => x.DtAutorizacao).HasColumnType("date").HasColumnName("DT_AUTORIZACAO");
            e.Property(x => x.Contencao).IsUnicode(false).HasColumnName("CONTENCAO");
            e.Property(x => x.MaoObra).HasMaxLength(500).IsUnicode(false).HasColumnName("MAO_OBRA");
            e.Property(x => x.Maquina).HasMaxLength(500).IsUnicode(false).HasColumnName("MAQUINA");
            e.Property(x => x.Metodo).HasMaxLength(500).IsUnicode(false).HasColumnName("METODO");
            e.Property(x => x.MeioAmbiente).HasMaxLength(500).IsUnicode(false).HasColumnName("MEIO_AMBIENTE");
            e.Property(x => x.Medicao).HasMaxLength(500).IsUnicode(false).HasColumnName("MEDICAO");
            e.Property(x => x.Materiais).HasMaxLength(500).IsUnicode(false).HasColumnName("MATERIAIS");
            e.Property(x => x.AnaliseEficacia).IsUnicode(false).HasColumnName("ANALISE_EFICACIA");
            e.Property(x => x.DataVerificacaoEficacia).HasColumnType("date").HasColumnName("DATA_VERIFICACAO_EFICACIA");
            e.Property(x => x.Status).HasMaxLength(20).IsUnicode(false).HasColumnName("STATUS");
            e.Property(x => x.SetorPreenchimento).HasMaxLength(60).IsUnicode(false).HasColumnName("SETOR_PREENCHIMENTO");
            e.Property(x => x.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");
            e.Property(x => x.DataCadastro).HasColumnType("datetime").HasColumnName("DATA_CADASTRO");
            e.Property(x => x.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            e.Property(x => x.DataAlteracao).HasColumnType("datetime").HasColumnName("DATA_ALTERACAO");
        });

        mb.Entity<NaoConformidadeAcao>(e =>
        {
            e.HasKey(x => x.IdAcao).HasName("PK_NAO_CONFORMIDADES_ACOES");
            e.ToTable("NAO_CONFORMIDADES_ACOES");

            e.Property(x => x.IdAcao).HasColumnName("ID_ACAO");
            e.Property(x => x.IdNaoConformidade).HasColumnName("ID_NAO_CONFORMIDADE");
            e.Property(x => x.OQue).HasMaxLength(500).IsUnicode(false).HasColumnName("O_QUE");
            e.Property(x => x.Como).HasMaxLength(500).IsUnicode(false).HasColumnName("COMO");
            e.Property(x => x.Quem).HasMaxLength(100).IsUnicode(false).HasColumnName("QUEM");
            e.Property(x => x.Quando).HasMaxLength(60).IsUnicode(false).HasColumnName("QUANDO");

            e.HasOne(x => x.NaoConformidade)
                .WithMany(x => x.Acoes)
                .HasForeignKey(x => x.IdNaoConformidade)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_NC_ACOES_NC");
        });
    }
}
