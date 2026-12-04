using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;

namespace GrupoTecnofix_Api.Data;

public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Cliente> Clientes { get; set; }
    public virtual DbSet<Condicoespagamento> Condicoespagamentos { get; set; }
    public virtual DbSet<Empresa> Empresas { get; set; }
    public virtual DbSet<Fornecedore> Fornecedores { get; set; }
    public virtual DbSet<Municipio> Municipios { get; set; }
    public virtual DbSet<OrigensCadastro> OrigensCadastros { get; set; }
    public virtual DbSet<Perfi> Perfis { get; set; }
    public virtual DbSet<PerfisPermisso> PerfisPermissoes { get; set; }
    public virtual DbSet<Permisso> Permissoes { get; set; }
    public virtual DbSet<Precovendum> Precovenda { get; set; }
    public virtual DbSet<Produto> Produtos { get; set; }
    public virtual DbSet<Tipodocumento> Tipodocumentos { get; set; }
    public virtual DbSet<TokensAtualizacao> TokensAtualizacaos { get; set; }
    public virtual DbSet<Transportadora> Transportadoras { get; set; }
    public virtual DbSet<Usuario> Usuarios { get; set; }
    public virtual DbSet<UsuariosPerfi> UsuariosPerfis { get; set; }
    public virtual DbSet<Vendedore> Vendedores { get; set; }
    public virtual DbSet<Precocompra> Precocompras { get; set; }
    public virtual DbSet<ClienteFornecedor> ClienteFornecedors { get; set; }
    public virtual DbSet<Prateleira> Prateleiras { get; set; }
    public virtual DbSet<ProdutoKitIten> ProdutoKitItens { get; set; }
    public virtual DbSet<PedidosCompra> PedidosCompras { get; set; }
    public virtual DbSet<PedidosCompraIten> PedidosCompraItens { get; set; }
    public virtual DbSet<PedidosVendum> PedidosVenda { get; set; }
    public virtual DbSet<PedidosVendaIten> PedidosVendaItens { get; set; }
    public virtual DbSet<Lote> Lotes { get; set; }
    public virtual DbSet<Especificacao> Especificacoes { get; set; }
    public virtual DbSet<Consumolote> Consumolotes { get; set; }
    public virtual DbSet<AlocacaoMaterial> AlocacaoMaterials { get; set; }
    public virtual DbSet<NotaFiscal> NotaFiscals { get; set; }
    public virtual DbSet<NotaFiscalEvento> NotaFiscalEventos { get; set; }
    public virtual DbSet<NotaFiscalItem> NotaFiscalItems { get; set; }
    public virtual DbSet<NotaFiscalItemTributo> NotaFiscalItemTributos { get; set; }
    public virtual DbSet<Cfop> Cfops { get; set; }
    // manual: re-scaffold sobrescreve
    public virtual DbSet<ConfiguracaoSmtp> ConfiguracaoSmtps { get; set; }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.HasKey(e => e.IdCliente).HasName("CLIENTES_PK");

            entity.ToTable("CLIENTES");

            entity.HasIndex(e => e.Nome, "CLIENTES__IDX");

            entity.HasIndex(e => e.Cnpj, "CLIENTES__UQ_CNPJ")
                .IsUnique()
                .HasFilter("([CNPJ] IS NOT NULL)");

            entity.HasIndex(e => e.Cpf, "CLIENTES__UQ_CPF")
                .IsUnique()
                .HasFilter("([CPF] IS NOT NULL)");

            entity.HasIndex(e => e.IdOrigem, "IX_CLIENTES_ID_ORIGEM");

            entity.Property(e => e.IdCliente).HasColumnName("ID_CLIENTE");
            entity.Property(e => e.Bairro)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("BAIRRO");
            entity.Property(e => e.BairroCobranca)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("BAIRRO_COBRANCA");
            entity.Property(e => e.Cep)
                .HasMaxLength(8)
                .IsUnicode(false)
                .HasColumnName("CEP");
            entity.Property(e => e.CepCobranca)
                .HasMaxLength(8)
                .IsUnicode(false)
                .HasColumnName("CEP_COBRANCA");
            entity.Property(e => e.Cnpj)
                .HasMaxLength(14)
                .IsUnicode(false)
                .HasColumnName("CNPJ");
            entity.Property(e => e.Complemento)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("COMPLEMENTO");
            entity.Property(e => e.ComplementoCobranca)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("COMPLEMENTO_COBRANCA");
            entity.Property(e => e.Contato)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("CONTATO");
            entity.Property(e => e.Cpf)
                .HasMaxLength(11)
                .IsUnicode(false)
                .HasColumnName("CPF");
            entity.Property(e => e.DataAlteracao)
                .HasPrecision(0)
                .HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.Email)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("EMAIL");
            entity.Property(e => e.Endereco)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("ENDERECO");
            entity.Property(e => e.EnderecoCobranca)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("ENDERECO_COBRANCA");
            entity.Property(e => e.Fantasia)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("FANTASIA");
            entity.Property(e => e.IdMunicipio).HasColumnName("ID_MUNICIPIO");
            entity.Property(e => e.IdMunicipioCobranca).HasColumnName("ID_MUNICIPIO_COBRANCA");
            entity.Property(e => e.IdOrigem).HasColumnName("ID_ORIGEM");
            // adicionado manualmente - reaplicar apos re-scaffold
            entity.Property(e => e.Segmento).HasMaxLength(50).IsUnicode(false).HasColumnName("SEGMENTO");
            entity.Property(e => e.IdTipodocumento).HasColumnName("ID_TIPODOCUMENTO");
            entity.Property(e => e.IdTransportadora).HasColumnName("ID_TRANSPORTADORA");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");
            entity.Property(e => e.IdVendedorexterno).HasColumnName("ID_VENDEDOREXTERNO");
            entity.Property(e => e.IdVendedorinterno).HasColumnName("ID_VENDEDORINTERNO");
            entity.Property(e => e.InscricaoEstadual)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("INSCRICAO_ESTADUAL");
            entity.Property(e => e.IpiBc).HasColumnName("IPI_BC");
            entity.Property(e => e.Nome)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("NOME");
            entity.Property(e => e.Numero).HasColumnName("NUMERO");
            entity.Property(e => e.NumeroCobranca).HasColumnName("NUMERO_COBRANCA");
            entity.Property(e => e.Observacao)
                .IsUnicode(false)
                .HasColumnName("OBSERVACAO");
            entity.Property(e => e.ObservacaoNotaFiscal)
                .IsUnicode(false)
                .HasColumnName("OBSERVACAO_NOTA_FISCAL");
            entity.Property(e => e.ObservacaoOrdemExpedicao)
                .IsUnicode(false)
                .HasColumnName("OBSERVACAO_ORDEM_EXPEDICAO");
            entity.Property(e => e.Suframa)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("SUFRAMA");
            entity.Property(e => e.IdPagamento).HasColumnName("ID_PAGAMENTO");

        });

        modelBuilder.Entity<LoteInspecao>(entity =>
        {
            entity.HasKey(e => e.IdLoteInspecao).HasName("PK_LOTES_INSPECOES");

            entity.ToTable("LOTES_INSPECOES");

            entity.HasIndex(e => new { e.IdLote, e.IdEspecificacao }, "UQ_LOTES_INSPECOES_LOTE_ESPECIFICACAO").IsUnique();

            entity.Property(e => e.IdLoteInspecao).HasColumnName("ID_LOTE_INSPECAO");
            entity.Property(e => e.IdLote).HasColumnName("ID_LOTE");
            entity.Property(e => e.IdEspecificacao).HasColumnName("ID_ESPECIFICACAO");

            entity.Property(e => e.Minimo)
                .HasMaxLength(45)
                .IsUnicode(false)
                .HasColumnName("MINIMO");

            entity.Property(e => e.Maximo)
                .HasMaxLength(45)
                .IsUnicode(false)
                .HasColumnName("MAXIMO");

            entity.Property(e => e.Aproximado)
                .HasMaxLength(45)
                .IsUnicode(false)
                .HasColumnName("APROXIMADO");

            entity.Property(e => e.Observacao)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("OBSERVACAO");

            entity.Property(e => e.DataCadastro)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("DATA_CADASTRO");

            entity.HasOne<Lote>()
                .WithMany()
                .HasForeignKey(e => e.IdLote)
                .HasConstraintName("FK_LOTES_INSPECOES_LOTES");

            entity.HasOne<Especificacao>()
                .WithMany()
                .HasForeignKey(e => e.IdEspecificacao)
                .HasConstraintName("FK_LOTES_INSPECOES_ESPECIFICACOES");
        });

        modelBuilder.Entity<Condicoespagamento>(entity =>
        {
            entity.HasKey(e => e.IdCondicoespagamento);

            entity.ToTable("CONDICOESPAGAMENTO");

            entity.Property(e => e.IdCondicoespagamento).HasColumnName("ID_CONDICOESPAGAMENTO");
            entity.Property(e => e.DataAlteracao).HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro).HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.Descricao)
                .HasMaxLength(45)
                .IsUnicode(false)
                .HasColumnName("DESCRICAO");
            entity.Property(e => e.Forames)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasDefaultValue("N")
                .HasColumnName("FORAMES");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");
            entity.Property(e => e.Venc01)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasColumnName("VENC01");
            entity.Property(e => e.Venc02)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasColumnName("VENC02");
            entity.Property(e => e.Venc03)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasColumnName("VENC03");
            entity.Property(e => e.Venc04)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasColumnName("VENC04");
            entity.Property(e => e.Venc05)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasColumnName("VENC05");
            entity.Property(e => e.Venc06)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasColumnName("VENC06");
        });

        modelBuilder.Entity<Empresa>(entity =>
        {
            entity.HasKey(e => e.IdEmpresa).HasName("EMPRESA_PK");

            entity.ToTable("EMPRESA");

            entity.HasIndex(e => e.Cnpj, "EMPRESA__UN").IsUnique();

            entity.Property(e => e.IdEmpresa).HasColumnName("ID_EMPRESA");
            entity.Property(e => e.AliquotaRecIcms)
                .HasColumnType("decimal(16, 2)")
                .HasColumnName("ALIQUOTA_REC_ICMS");
            entity.Property(e => e.Bairro)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("BAIRRO");
            entity.Property(e => e.Cep)
                .HasMaxLength(8)
                .IsUnicode(false)
                .HasColumnName("CEP");
            entity.Property(e => e.Cnpj)
                .HasMaxLength(14)
                .IsUnicode(false)
                .HasColumnName("CNPJ");
            entity.Property(e => e.Complemento)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("COMPLEMENTO");
            entity.Property(e => e.Endereco)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("ENDERECO");
            entity.Property(e => e.IdMunicipio).HasColumnName("ID_MUNICIPIO");
            entity.Property(e => e.InscricaoEstadual)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("INSCRICAO_ESTADUAL");
            entity.Property(e => e.NomeFantasia)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("NOME_FANTASIA");
            entity.Property(e => e.Numero).HasColumnName("NUMERO");
            entity.Property(e => e.RazaoSocial)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("RAZAO_SOCIAL");
            entity.Property(e => e.Regime)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("REGIME");
            entity.Property(e => e.Telefone)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("TELEFONE");

            
        });

        modelBuilder.Entity<Fornecedore>(entity =>
        {
            entity.HasKey(e => e.IdFornecedor);

            entity.ToTable("FORNECEDORES");

            entity.HasIndex(e => e.IdMunicipio, "IX_FORNECEDORES_ID_MUNICIPIO");

            entity.HasIndex(e => e.IdPagamento, "IX_FORNECEDORES_ID_PAGAMENTO");

            entity.HasIndex(e => e.IdTransportadora, "IX_FORNECEDORES_ID_TRANSPORTADORA");

            entity.Property(e => e.IdFornecedor).HasColumnName("ID_FORNECEDOR");
            entity.Property(e => e.Bairro)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("BAIRRO");
            entity.Property(e => e.Cep)
                .HasMaxLength(8)
                .IsUnicode(false)
                .HasColumnName("CEP");
            entity.Property(e => e.Complemento)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("COMPLEMENTO");
            entity.Property(e => e.Contato)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("CONTATO");
            entity.Property(e => e.Cpfcnpj)
                .HasMaxLength(14)
                .IsUnicode(false)
                .HasColumnName("CPFCNPJ");
            entity.Property(e => e.DataAlteracao)
                .HasPrecision(0)
                .HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasPrecision(0)
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.Email)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("EMAIL");
            entity.Property(e => e.Endereco)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("ENDERECO");
            entity.Property(e => e.Fantasia)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("FANTASIA");
            entity.Property(e => e.Frete)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasColumnName("FRETE");
            entity.Property(e => e.Icms)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasDefaultValue("N")
                .HasColumnName("ICMS");
            entity.Property(e => e.IdMunicipio).HasColumnName("ID_MUNICIPIO");
            entity.Property(e => e.IdPagamento).HasColumnName("ID_PAGAMENTO");
            entity.Property(e => e.IdTransportadora).HasColumnName("ID_TRANSPORTADORA");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");
            entity.Property(e => e.Ie)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("IE");
            entity.Property(e => e.Ipi)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasDefaultValue("N")
                .HasColumnName("IPI");
            entity.Property(e => e.Numero)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("NUMERO");
            entity.Property(e => e.Obs)
                .HasMaxLength(300)
                .IsUnicode(false)
                .HasColumnName("OBS");
            entity.Property(e => e.Razaosocial)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("RAZAOSOCIAL");
            entity.Property(e => e.Telefone)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("TELEFONE");
        });

        modelBuilder.Entity<Municipio>(entity =>
        {
            entity.HasKey(e => e.IdMunicipio).HasName("MUNICIPIOS_PK");

            entity.ToTable("MUNICIPIOS");

            entity.HasIndex(e => e.Nome, "MUNICIPIOS__IDX");

            entity.HasIndex(e => new { e.Nome, e.Uf }, "MUNICIPIOS__UN").IsUnique();

            entity.HasIndex(e => e.CodIbge, "UX_MUNICIPIOS_COD_IBGE").IsUnique();

            entity.Property(e => e.IdMunicipio).HasColumnName("ID_MUNICIPIO");
            entity.Property(e => e.CodIbge).HasColumnName("COD_IBGE");
            entity.Property(e => e.CodIbgeUf).HasColumnName("COD_IBGE_UF");
            entity.Property(e => e.Nome)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("NOME");
            entity.Property(e => e.Uf)
                .HasMaxLength(2)
                .IsUnicode(false)
                .HasColumnName("UF");
        });

        modelBuilder.Entity<OrigensCadastro>(entity =>
        {
            entity.HasKey(e => e.IdOrigem).HasName("ORIGENS_CADASTRO_PK");

            entity.ToTable("ORIGENS_CADASTRO");

            entity.Property(e => e.IdOrigem).HasColumnName("ID_ORIGEM");
            entity.Property(e => e.Ativo)
                .HasDefaultValue(true)
                .HasColumnName("ATIVO");
            entity.Property(e => e.DataCadastro)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.Descricao)
                .HasMaxLength(80)
                .IsUnicode(false)
                .HasColumnName("DESCRICAO");
        });

        modelBuilder.Entity<Perfi>(entity =>
        {
            entity.HasKey(e => e.IdPerfil).HasName("PERFIS_PK");

            entity.ToTable("PERFIS");

            entity.HasIndex(e => e.Nome, "PERFIS__UN").IsUnique();

            entity.Property(e => e.IdPerfil).HasColumnName("ID_PERFIL");
            entity.Property(e => e.Ativo)
                .HasDefaultValue(true)
                .HasColumnName("ATIVO");
            entity.Property(e => e.DataAlteracao)
                .HasPrecision(0)
                .HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.Descricao)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("DESCRICAO");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");
            entity.Property(e => e.Nome)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("NOME");
        });

        modelBuilder.Entity<PerfisPermisso>(entity =>
        {
            entity.HasKey(e => new { e.IdPerfil, e.IdPermissao }).HasName("PERFIS_PERMISSOES_PK");

            entity.ToTable("PERFIS_PERMISSOES");

            entity.Property(e => e.IdPerfil).HasColumnName("ID_PERFIL");
            entity.Property(e => e.IdPermissao).HasColumnName("ID_PERMISSAO");
            entity.Property(e => e.DataAlteracao).HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");

            
        });

        modelBuilder.Entity<Permisso>(entity =>
        {
            entity.HasKey(e => e.IdPermissao).HasName("PERMISSOES_PK");

            entity.ToTable("PERMISSOES");

            entity.HasIndex(e => e.Codigo, "PERMISSOES__UN").IsUnique();

            entity.Property(e => e.IdPermissao).HasColumnName("ID_PERMISSAO");
            entity.Property(e => e.Ativo)
                .HasDefaultValue(true)
                .HasColumnName("ATIVO");
            entity.Property(e => e.Codigo)
                .HasMaxLength(80)
                .IsUnicode(false)
                .HasColumnName("CODIGO");
            entity.Property(e => e.DataAlteracao).HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.Descricao)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("DESCRICAO");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");
        });

        modelBuilder.Entity<Precovendum>(entity =>
        {
            entity.HasKey(e => e.IdPrecovenda);

            entity.ToTable("PRECOVENDA");

            entity.HasIndex(e => new { e.IdProduto, e.IdCliente }, "UQ_PRECOVENDA_ID_PRODUTO_ID_CLIENTE").IsUnique();

            entity.Property(e => e.IdPrecovenda).HasColumnName("ID_PRECOVENDA");
            entity.Property(e => e.DataAlteracao)
                .HasPrecision(0)
                .HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasPrecision(0)
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.Datarevisao)
                .HasPrecision(0)
                .HasColumnName("DATAREVISAO");
            entity.Property(e => e.IdCliente).HasColumnName("ID_CLIENTE");
            entity.Property(e => e.IdProduto).HasColumnName("ID_PRODUTO");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro)
                .HasMaxLength(45)
                .IsUnicode(false)
                .HasColumnName("ID_USUARIO_CADASTRO");
            entity.Property(e => e.Obs)
                .IsUnicode(false)
                .HasColumnName("OBS");
            entity.Property(e => e.Preco)
                .HasColumnType("decimal(16, 5)")
                .HasColumnName("PRECO");
            entity.Property(e => e.Precoantigo)
                .HasColumnType("decimal(16, 5)")
                .HasColumnName("PRECOANTIGO");
            entity.Property(e => e.Revisao)
                .HasMaxLength(45)
                .IsUnicode(false)
                .HasColumnName("REVISAO");
            entity.Property(e => e.Usurevisao)
                .HasMaxLength(45)
                .IsUnicode(false)
                .HasColumnName("USUREVISAO");
            entity.Property(e => e.Vigencia)
                .HasPrecision(0)
                .HasColumnName("VIGENCIA");
        });

        modelBuilder.Entity<Produto>(entity =>
        {
            entity.HasKey(e => e.IdProduto);

            entity.ToTable("PRODUTOS");

            entity.HasIndex(e => e.Codigo, "UX_PRODUTOS_CODIGO").IsUnique();

            entity.Property(e => e.IdProduto).HasColumnName("ID_PRODUTO");
            entity.Property(e => e.Codigo)
                .HasMaxLength(16)
                .IsUnicode(false)
                .HasColumnName("CODIGO");
            entity.Property(e => e.CstIcms)
                .HasMaxLength(2)
                .IsUnicode(false)
                .HasColumnName("CST_ICMS");
            entity.Property(e => e.CstIpi)
                .HasMaxLength(2)
                .IsUnicode(false)
                .HasColumnName("CST_IPI");
            entity.Property(e => e.DataAlteracao)
                .HasPrecision(0)
                .HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasPrecision(0)
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.DataInclusao).HasColumnName("DATA_INCLUSAO");
            entity.Property(e => e.Descricao)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("DESCRICAO");
            entity.Property(e => e.FatorEmbalagem).HasColumnName("FATOR_EMBALAGEM");
            entity.Property(e => e.Pesoitem)
                 .HasColumnType("decimal(16, 4)")
                 .HasColumnName("PESOITEM");
            entity.Property(e => e.Tipo)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("TIPO");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");
            entity.Property(e => e.Minimo).HasColumnName("MINIMO");
            entity.Property(e => e.Ncm)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("NCM");
            entity.Property(e => e.Obs)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("OBS");
            entity.Property(e => e.ObsEntrada)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("OBS_ENTRADA");
            entity.Property(e => e.ObsNf)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("OBS_NF");
            entity.Property(e => e.Unidade)
                .HasMaxLength(2)
                .IsUnicode(false)
                .HasColumnName("UNIDADE");
            entity.Property(e => e.Valorkg)
                .HasColumnType("decimal(16, 4)")
                .HasColumnName("VALORKG");
        });

        modelBuilder.Entity<Tipodocumento>(entity =>
        {
            entity.HasKey(e => e.IdTipodocumento).HasName("TIPODOCUMENTO_PK");

            entity.ToTable("TIPODOCUMENTO");

            entity.HasIndex(e => e.Descricao, "TIPODOCUMENTO__UN").IsUnique();

            entity.Property(e => e.IdTipodocumento).HasColumnName("ID_TIPODOCUMENTO");
            entity.Property(e => e.Descricao)
                .HasMaxLength(5)
                .IsUnicode(false)
                .HasColumnName("DESCRICAO");
        });

        modelBuilder.Entity<TokensAtualizacao>(entity =>
        {
            entity.HasKey(e => e.IdTokenAtualizacao).HasName("TOKENS_ATUALIZACAO_PK");

            entity.ToTable("TOKENS_ATUALIZACAO");

            entity.HasIndex(e => new { e.IdUsuario, e.DataExpiracao }, "TOKENS_ATUALIZACAO__IDX_USUARIO");

            entity.Property(e => e.IdTokenAtualizacao).HasColumnName("ID_TOKEN_ATUALIZACAO");
            entity.Property(e => e.DataCadastro)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.DataExpiracao).HasColumnName("DATA_EXPIRACAO");
            entity.Property(e => e.DataRevogacao).HasColumnName("DATA_REVOGACAO");
            entity.Property(e => e.IdUsuario).HasColumnName("ID_USUARIO");
            entity.Property(e => e.IpCriacao)
                .HasMaxLength(45)
                .IsUnicode(false)
                .HasColumnName("IP_CRIACAO");
            entity.Property(e => e.TokenHash)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("TOKEN_HASH");
            entity.Property(e => e.UserAgentCriacao)
                .HasMaxLength(200)
                .IsUnicode(false)
                .HasColumnName("USER_AGENT_CRIACAO");
        });

        modelBuilder.Entity<Transportadora>(entity =>
        {
            entity.HasKey(e => e.IdTransportadora).HasName("TRANSPORTADORAS_PK");

            entity.ToTable("TRANSPORTADORAS");

            entity.HasIndex(e => e.Cnpj, "TRANSPORTADORAS__UN").IsUnique();

            entity.Property(e => e.IdTransportadora).HasColumnName("ID_TRANSPORTADORA");
            entity.Property(e => e.Bairro)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("BAIRRO");
            entity.Property(e => e.Cep)
                .HasMaxLength(8)
                .IsUnicode(false)
                .HasColumnName("CEP");
            entity.Property(e => e.Cnpj)
                .HasMaxLength(14)
                .IsUnicode(false)
                .HasColumnName("CNPJ");
            entity.Property(e => e.Complemento)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("COMPLEMENTO");
            entity.Property(e => e.Contato)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("CONTATO");
            entity.Property(e => e.DataAlteracao)
                .HasPrecision(0)
                .HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.Endereco)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("ENDERECO");
            entity.Property(e => e.Fantasia)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("FANTASIA");
            entity.Property(e => e.IdMunicipio).HasColumnName("ID_MUNICIPIO");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");
            entity.Property(e => e.InscricaoEstadual)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("INSCRICAO_ESTADUAL");
            entity.Property(e => e.Numero).HasColumnName("NUMERO");
            entity.Property(e => e.RazaoSocial)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("RAZAO_SOCIAL");
            entity.Property(e => e.Telefone)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("TELEFONE");

           
        });

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.HasKey(e => e.IdUsuario).HasName("USUARIOS_PK");

            entity.ToTable("USUARIOS");

            entity.HasIndex(e => e.Login, "USUARIOS__IDX");

            entity.HasIndex(e => new { e.Email, e.Login }, "USUARIOS__UN").IsUnique();

            entity.Property(e => e.IdUsuario).HasColumnName("ID_USUARIO");
            entity.Property(e => e.Ativo)
                .HasDefaultValue(true)
                .HasColumnName("ATIVO");
            entity.Property(e => e.DataAlteracao)
                .HasPrecision(0)
                .HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.Email)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("EMAIL");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");
            entity.Property(e => e.Login)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("LOGIN");
            entity.Property(e => e.NomeCompleto)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("NOME_COMPLETO");
            entity.Property(e => e.NomeExibicao)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("NOME_EXIBICAO");
            entity.Property(e => e.SenhaHash)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("SENHA_HASH");

            
        });

        modelBuilder.Entity<UsuariosPerfi>(entity =>
        {
            entity.HasKey(e => new { e.IdUsuario, e.IdPerfil }).HasName("USUARIOS_PERFIS_PK");

            entity.ToTable("USUARIOS_PERFIS");

            entity.Property(e => e.IdUsuario).HasColumnName("ID_USUARIO");
            entity.Property(e => e.IdPerfil).HasColumnName("ID_PERFIL");
            entity.Property(e => e.DataAlteracao).HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");

            
        });

        modelBuilder.Entity<Vendedore>(entity =>
        {
            entity.HasKey(e => e.IdVendedor).HasName("VENDEDORES_PK");

            entity.ToTable("VENDEDORES");

            entity.HasIndex(e => e.IdUsuario, "VENDEDORES__UN").IsUnique();

            entity.Property(e => e.IdVendedor).HasColumnName("ID_VENDEDOR");
            entity.Property(e => e.DataAlteracao)
                .HasPrecision(0)
                .HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.Externo).HasColumnName("EXTERNO");
            entity.Property(e => e.IdUsuario).HasColumnName("ID_USUARIO");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");
            entity.Property(e => e.Interno).HasColumnName("INTERNO");
            entity.Property(e => e.Observacao)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("OBSERVACAO");
        });

        modelBuilder.Entity<Precocompra>(entity =>
        {
            entity.HasKey(e => e.IdPrecocompra);

            entity.ToTable("PRECOCOMPRA");

            entity.HasIndex(e => new { e.IdProduto, e.IdFornecedor }, "UQ_PRECOCOMPRA_ID_PRODUTO_ID_FORNECEDOR").IsUnique();

            entity.Property(e => e.IdPrecocompra).HasColumnName("ID_PRECOCOMPRA");
            entity.Property(e => e.DataAlteracao)
                .HasPrecision(0)
                .HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasPrecision(0)
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.IdFornecedor).HasColumnName("ID_FORNECEDOR");
            entity.Property(e => e.IdProduto).HasColumnName("ID_PRODUTO");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro)
                .HasMaxLength(45)
                .IsUnicode(false)
                .HasColumnName("ID_USUARIO_CADASTRO");
            entity.Property(e => e.Obs)
                .IsUnicode(false)
                .HasColumnName("OBS");
            entity.Property(e => e.Preco)
                .HasColumnType("decimal(16, 5)")
                .HasColumnName("PRECO");
            entity.Property(e => e.Precoantigo)
                .HasColumnType("decimal(16, 5)")
                .HasColumnName("PRECOANTIGO");
            entity.Property(e => e.Vigencia)
                .HasPrecision(0)
                .HasColumnName("VIGENCIA");
        });

        modelBuilder.Entity<ClienteFornecedor>(entity =>
        {
            entity.HasKey(e => new { e.IdCliente, e.IdFornecedor, e.Tipo });

            entity.ToTable("CLIENTE_FORNECEDOR");

            entity.HasIndex(e => new { e.IdCliente, e.Tipo }, "IX_CF_Cliente_Policy");

            entity.HasIndex(e => new { e.IdFornecedor, e.Tipo }, "IX_CF_Fornecedor");

            entity.Property(e => e.IdCliente).HasColumnName("ID_CLIENTE");
            entity.Property(e => e.IdFornecedor).HasColumnName("ID_FORNECEDOR");
            entity.Property(e => e.Tipo).HasColumnName("TIPO");
            entity.Property(e => e.DataAlteracao)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())")
                .HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())")
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");
            entity.Property(e => e.Obs)
                .HasMaxLength(200)
                .HasColumnName("OBS");
        });

        modelBuilder.Entity<Prateleira>(entity =>
        {
            entity.HasKey(e => e.IdPrateleira);

            entity.ToTable("PRATELEIRAS");

            entity.HasIndex(e => e.DescricaoNorm, "UX_PRATELEIRAS_DESCRICAO_NORM").IsUnique();

            entity.Property(e => e.IdPrateleira).HasColumnName("ID_PRATELEIRA");
            entity.Property(e => e.DataAlteracao)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())")
                .HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())")
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.Descricao)
                .HasMaxLength(120)
                .HasColumnName("DESCRICAO");
            entity.Property(e => e.DescricaoNorm)
                .HasMaxLength(120)
                .HasComputedColumnSql("(upper(ltrim(rtrim([DESCRICAO]))))", true)
                .HasColumnName("DESCRICAO_NORM");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");
        });

        modelBuilder.Entity<ProdutoKitIten>(entity =>
        {
            entity.HasKey(e => new { e.IdProdutoKit, e.IdProduto });

            entity.ToTable("PRODUTO_KIT_ITENS");

            entity.HasIndex(e => e.IdProduto, "IX_PKI_COMPONENTE");

            entity.Property(e => e.IdProdutoKit).HasColumnName("ID_PRODUTO_KIT");
            entity.Property(e => e.IdProduto).HasColumnName("ID_PRODUTO");
            entity.Property(e => e.DataAlteracao)
                .HasPrecision(0)
                .HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasPrecision(0)
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");
            entity.Property(e => e.Quantidade).HasColumnName("QUANTIDADE");
        });

        modelBuilder.Entity<PedidosCompra>(entity =>
        {
            entity.HasKey(e => e.IdPedidoCompra).HasName("PK__PEDIDOS___4F883DB79D65D162");

            entity.ToTable("PEDIDOS_COMPRA");

            entity.HasIndex(e => e.DataEmissao, "IX_PEDCOMP_DATA");

            entity.HasIndex(e => e.IdFornecedor, "IX_PEDCOMP_FORNECEDOR");

            entity.Property(e => e.IdPedidoCompra).HasColumnName("ID_PEDIDO_COMPRA");
            entity.Property(e => e.DataAlteracao)
                .HasColumnType("datetime")
                .HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.DataEmissao)
                .HasDefaultValueSql("(getdate())")
                .HasColumnName("DATA_EMISSAO");
            entity.Property(e => e.IdCondPagamento).HasColumnName("ID_COND_PAGAMENTO");
            entity.Property(e => e.IdFornecedor).HasColumnName("ID_FORNECEDOR");
            entity.Property(e => e.IdTransportadora).HasColumnName("ID_TRANSPORTADORA");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");
            entity.Property(e => e.Observacao)
                .IsUnicode(false)
                .HasColumnName("OBSERVACAO");
            entity.Property(e => e.ObservacaoCompl)
                .IsUnicode(false)
                .HasColumnName("OBSERVACAO_COMPL");
            entity.Property(e => e.TipoFrete)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasDefaultValue("CIF")
                .IsFixedLength()
                .HasColumnName("TIPO_FRETE");
            entity.Property(e => e.TotalIcms)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("TOTAL_ICMS");
            entity.Property(e => e.TotalIpi)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("TOTAL_IPI");
            entity.Property(e => e.TotalPedido)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("TOTAL_PEDIDO");
            entity.Property(e => e.TotalProdutos)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("TOTAL_PRODUTOS");
            entity.Property(e => e.ValorFrete)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("VALOR_FRETE");
        });

        modelBuilder.Entity<PedidosCompraIten>(entity =>
        {
            entity.HasKey(e => e.IdPedidoCompraItem).HasName("PK__PEDIDOS___A91091E63D0118C9");

            entity.ToTable("PEDIDOS_COMPRA_ITENS");

            entity.HasIndex(e => e.IdPedidoCompra, "IX_PEDCOMPITEM_PEDIDO");

            entity.HasIndex(e => e.IdProduto, "IX_PEDCOMPITEM_PRODUTO");

            entity.HasIndex(e => new { e.IdPedidoCompra, e.IdProduto }, "UQ_PEDCOMPITEM_PEDIDO_PRODUTO").IsUnique();

            entity.Property(e => e.IdPedidoCompraItem).HasColumnName("ID_PEDIDO_COMPRA_ITEM");
            entity.Property(e => e.AliquotaIcms)
                .HasColumnType("decimal(5, 2)")
                .HasColumnName("ALIQUOTA_ICMS");
            entity.Property(e => e.AliquotaIpi)
                .HasColumnType("decimal(5, 2)")
                .HasColumnName("ALIQUOTA_IPI");
            entity.Property(e => e.DataAlteracao)
                .HasColumnType("datetime")
                .HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.IdPedidoCompra).HasColumnName("ID_PEDIDO_COMPRA");
            entity.Property(e => e.IdProduto).HasColumnName("ID_PRODUTO");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");
            entity.Property(e => e.PrecoUnitario)
                .HasColumnType("decimal(18, 4)")
                .HasColumnName("PRECO_UNITARIO");
            entity.Property(e => e.Quantidade)
                .HasDefaultValue(1m)
                .HasColumnType("decimal(18, 4)")
                .HasColumnName("QUANTIDADE");
            entity.Property(e => e.TotalItem)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("TOTAL_ITEM");
            entity.Property(e => e.ValorIcms)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("VALOR_ICMS");
            entity.Property(e => e.ValorIpi)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("VALOR_IPI");

            entity.Property(e => e.DataEntrega)
                .HasColumnType("datetime")
                .HasColumnName("DATA_ENTREGA");
        });

        modelBuilder.Entity<PedidosVendum>(entity =>
        {
            entity.HasKey(e => e.IdPedidoVenda);

            entity.ToTable("PEDIDOS_VENDA");

            entity.HasIndex(e => e.DataPedido, "IX_PV_DATA").IsDescending();

            entity.Property(e => e.IdPedidoVenda).HasColumnName("ID_PEDIDO_VENDA");
            entity.Property(e => e.DataAlteracao)
                .HasColumnType("datetime")
                .HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasColumnType("datetime")
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.DataPedido)
                .HasColumnType("datetime")
                .HasColumnName("DATA_PEDIDO");
            entity.Property(e => e.IdCliente).HasColumnName("ID_CLIENTE");
            entity.Property(e => e.IdCondicaoPagamento).HasColumnName("ID_CONDICAO_PAGAMENTO");
            entity.Property(e => e.IdTransportadora).HasColumnName("ID_TRANSPORTADORA");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");
            entity.Property(e => e.IdVendedor).HasColumnName("ID_VENDEDOR");
            entity.Property(e => e.Observacoes)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("OBSERVACOES");
            entity.Property(e => e.TipoFrete)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasDefaultValue("CIF")
                .HasColumnName("TIPO_FRETE");
            entity.Property(e => e.TotalIcms)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("TOTAL_ICMS");
            entity.Property(e => e.TotalIpi)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("TOTAL_IPI");
            entity.Property(e => e.TotalPedido)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("TOTAL_PEDIDO");
            entity.Property(e => e.TotalProdutos)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("TOTAL_PRODUTOS");
            entity.Property(e => e.ValorFrete)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("VALOR_FRETE");
        });

        modelBuilder.Entity<PedidosVendaIten>(entity =>
        {
            entity.HasKey(e => e.IdPedidoVendaItem);

            entity.ToTable("PEDIDOS_VENDA_ITENS");

            entity.HasIndex(e => e.IdPedidoVenda, "IX_PVI_PEDIDO");

            entity.Property(e => e.IdPedidoVendaItem).HasColumnName("ID_PEDIDO_VENDA_ITEM");
            entity.Property(e => e.AliquotaIcms)
                .HasColumnType("decimal(5, 2)")
                .HasColumnName("ALIQUOTA_ICMS");
            entity.Property(e => e.AliquotaIpi)
                .HasColumnType("decimal(5, 2)")
                .HasColumnName("ALIQUOTA_IPI");
            entity.Property(e => e.DataAlteracao)
                .HasColumnType("datetime")
                .HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.DataCadastro)
                .HasColumnType("datetime")
                .HasColumnName("DATA_CADASTRO");
            entity.Property(e => e.DataEntrega)
                .HasColumnType("datetime")
                .HasColumnName("DATA_ENTREGA");
            entity.Property(e => e.IdPedidoVenda).HasColumnName("ID_PEDIDO_VENDA");
            entity.Property(e => e.IdProduto).HasColumnName("ID_PRODUTO");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.IdUsuarioCadastro).HasColumnName("ID_USUARIO_CADASTRO");
            entity.Property(e => e.NossoPrazo)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("NOSSO_PRAZO");
            entity.Property(e => e.PesoItem)
                .HasColumnType("decimal(18, 4)")
                .HasColumnName("PESO_ITEM");
            entity.Property(e => e.PrazoCliente)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("PRAZO_CLIENTE");
            entity.Property(e => e.PrecoUnitario)
                .HasColumnType("decimal(18, 4)")
                .HasColumnName("PRECO_UNITARIO");
            entity.Property(e => e.ProdutoCliente)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("PRODUTO_CLIENTE");
            entity.Property(e => e.Quantidade)
                .HasColumnType("decimal(18, 4)")
                .HasColumnName("QUANTIDADE");
            entity.Property(e => e.TotalIcms)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("TOTAL_ICMS");
            entity.Property(e => e.TotalIpi)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("TOTAL_IPI");
            entity.Property(e => e.TotalItem)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("TOTAL_ITEM");
            entity.Property(e => e.ValorKg)
                .HasColumnType("decimal(18, 4)")
                .HasColumnName("VALOR_KG");
            entity.Property(e => e.NumeroPedidoCliente)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("NUMEROPEDIDOCLIENTE");
            entity.Property(e => e.ItemPedidoCliente)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("ITEMPEDIDOCLIENTE");
        });

        modelBuilder.Entity<Lote>(entity =>
        {
            entity.HasKey(e => e.IdLote).HasName("PK_Lote");

            entity.ToTable("LOTES");

            entity.HasIndex(e => e.IdProduto, "IX_Lote_IdProduto");

            entity.Property(e => e.Aspecto)
                .HasMaxLength(1)
                .IsUnicode(false);
            entity.Property(e => e.Certificado)
                .HasMaxLength(45)
                .IsUnicode(false);
            entity.Property(e => e.Embalagem)
                .HasMaxLength(1)
                .IsUnicode(false);
            entity.Property(e => e.Obs)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.ObsAspecto)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.ObsEmbalagem)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.ObsQpecas)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("ObsQPecas");
            entity.Property(e => e.Qpecas)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("QPecas");
            entity.Property(e => e.QtdUtilizada)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(16, 3)");
            entity.Property(e => e.Quantidade).HasColumnType("decimal(16, 3)");
            entity.Property(e => e.Status)
                .HasMaxLength(1)
                .IsUnicode(false);
        });

        modelBuilder.Entity<Especificacao>(entity =>
        {
            entity.HasKey(e => e.IdEspecificacao);

            entity.ToTable("ESPECIFICACOES");

            entity.HasIndex(e => e.Descricao, "UQ_especificacao_descricao").IsUnique();

            entity.Property(e => e.IdEspecificacao).HasColumnName("ID_ESPECIFICACAO");
            entity.Property(e => e.Descricao)
                .HasMaxLength(45)
                .IsUnicode(false)
                .HasColumnName("DESCRICAO");
        });

        modelBuilder.Entity<ProdutoEspecificacao>(entity =>
        {
            entity.HasKey(e => new { e.IdProduto, e.IdEspecificacao }).HasName("PK_PRODUTOS_ESPECIFICACOES");

            entity.ToTable("PRODUTOS_ESPECIFICACOES");

            entity.Property(e => e.IdProduto).HasColumnName("ID_PRODUTO");
            entity.Property(e => e.IdEspecificacao).HasColumnName("ID_ESPECIFICACAO");

            entity.Property(e => e.Minimo)
                .HasMaxLength(45)
                .IsUnicode(false)
                .HasColumnName("MINIMO");

            entity.Property(e => e.Maximo)
                .HasMaxLength(45)
                .IsUnicode(false)
                .HasColumnName("MAXIMO");

            entity.Property(e => e.Aproximado)
                .HasMaxLength(45)
                .IsUnicode(false)
                .HasColumnName("APROXIMADO");

            entity.Property(e => e.Observacao)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("OBSERVACAO");

            entity.HasOne<Produto>()
                .WithMany()
                .HasForeignKey(e => e.IdProduto)
                .HasConstraintName("FK_PRODUTOS_ESPECIFICACOES_PRODUTOS");

            entity.HasOne<Especificacao>()
                .WithMany()
                .HasForeignKey(e => e.IdEspecificacao)
                .HasConstraintName("FK_PRODUTOS_ESPECIFICACOES_ESPECIFICACOES");
        });

        modelBuilder.Entity<Consumolote>(entity =>
        {
            entity.HasKey(e => e.IdConsumolote);

            entity.ToTable("CONSUMOLOTE");

            entity.HasIndex(e => e.Idlote, "IX_CONSUMOLOTE_IDLOTE");

            entity.Property(e => e.IdConsumolote).HasColumnName("ID_CONSUMOLOTE");
            entity.Property(e => e.Data).HasColumnName("DATA");
            entity.Property(e => e.Idlote).HasColumnName("IDLOTE");
            entity.Property(e => e.Idpedidovenda).HasColumnName("IDPEDIDOVENDA");
            entity.Property(e => e.Idproduto).HasColumnName("IDPRODUTO");
            entity.Property(e => e.Item).HasColumnName("ITEM");
            entity.Property(e => e.Notafiscal)
                .HasDefaultValue(0L)
                .HasColumnName("NOTAFISCAL");
            entity.Property(e => e.Quantidade)
                .HasColumnType("decimal(16, 3)")
                .HasColumnName("QUANTIDADE");
            entity.Property(e => e.Usuario)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("USUARIO");
        });

        modelBuilder.Entity<AlocacaoMaterial>(entity =>
        {
            entity.HasKey(e => e.IdAlocacaoMaterial).HasName("PK_alocacao_material");

            entity.ToTable("ALOCACAO_MATERIAL");

            entity.Property(e => e.IdAlocacaoMaterial).HasColumnName("ID_ALOCACAO_MATERIAL");
            entity.Property(e => e.DataAlocacao)
                .HasColumnType("datetime")
                .HasColumnName("DATA_ALOCACAO");
            entity.Property(e => e.Etq).HasColumnName("ETQ");
            entity.Property(e => e.IdLote).HasColumnName("ID_LOTE");
            entity.Property(e => e.IdPrateleira)
                .HasMaxLength(45)
                .IsUnicode(false)
                .HasColumnName("ID_PRATELEIRA");
            entity.Property(e => e.Qtd).HasColumnName("QTD");
            entity.Property(e => e.Reservado).HasColumnName("RESERVADO");
        });

        modelBuilder.Entity<NotaFiscal>(entity =>
        {
            entity.HasKey(e => e.IdNotaFiscal);

            entity.ToTable("NotaFiscal");

            entity.HasIndex(e => new { e.NumeroNota, e.Serie, e.Modelo }, "UQ_NotaFiscal_NumeroSerieModelo").IsUnique();

            entity.Property(e => e.Antt)
                .HasMaxLength(45)
                .IsUnicode(false);
            entity.Property(e => e.BaseCbs).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.BaseIbsMunicipio).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.BaseIbsUf).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.BaseIcms).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.BaseIcmsSt).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ChaveAcesso)
                .HasMaxLength(44)
                .IsUnicode(false);
            entity.Property(e => e.DataCadastro).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Especie)
                .HasMaxLength(45)
                .IsUnicode(false);
            entity.Property(e => e.Finalidade).HasDefaultValue(1);
            entity.Property(e => e.IdNfe)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.Modelo)
                .HasMaxLength(2)
                .IsUnicode(false)
                .HasDefaultValue("55");
            entity.Property(e => e.MotivoCancelamento)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.Observacao)
                .HasMaxLength(1000)
                .IsUnicode(false);
            entity.Property(e => e.ObservacaoAdicional)
                .HasMaxLength(1000)
                .IsUnicode(false);
            entity.Property(e => e.PesoBruto).HasColumnType("decimal(16, 3)");
            entity.Property(e => e.PesoLiquido).HasColumnType("decimal(16, 3)");
            entity.Property(e => e.Placa)
                .HasMaxLength(8)
                .IsUnicode(false);
            entity.Property(e => e.ProtocoloAutorizacao)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.QtdEspecie)
                .HasMaxLength(45)
                .IsUnicode(false);
            entity.Property(e => e.Serie).HasDefaultValue(1);
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("DIGITADA");
            entity.Property(e => e.TipoDestinatario)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.TipoFrete)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.TipoMovimento)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.TipoOperacao)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.UfPlaca)
                .HasMaxLength(2)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.UsuarioCancelamento)
                .HasMaxLength(45)
                .IsUnicode(false);
            entity.Property(e => e.UsuarioEmissao)
                .HasMaxLength(45)
                .IsUnicode(false);
            entity.Property(e => e.ValorCbs).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorCofins).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorDesconto).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorDespesasAcessorias).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorFrete).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorIbsMunicipio).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorIbsUf).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorIcms).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorIcmsSt).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorImportacao).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorIpi).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorIs).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorNota).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorPis).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorProdutos).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorSeguro).HasColumnType("decimal(16, 2)");
        });

        modelBuilder.Entity<NotaFiscalEvento>(entity =>
        {
            entity.HasKey(e => e.IdNotaFiscalEvento);

            entity.ToTable("NotaFiscalEvento");

            entity.Property(e => e.DataEvento).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Justificativa)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Protocolo)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.TipoEvento)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.Usuario)
                .HasMaxLength(45)
                .IsUnicode(false);
            entity.Property(e => e.XmlRetorno).HasColumnType("xml");

            entity.HasOne(d => d.IdNotaFiscalNavigation).WithMany(p => p.NotaFiscalEventos)
                .HasForeignKey(d => d.IdNotaFiscal)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_NotaFiscalEvento_NotaFiscal");
        });

        modelBuilder.Entity<NotaFiscalItem>(entity =>
        {
            entity.HasKey(e => e.IdNotaFiscalItem);

            entity.ToTable("NotaFiscalItem");

            entity.HasIndex(e => new { e.IdNotaFiscal, e.Item }, "UQ_NotaFiscalItem_Item").IsUnique();

            entity.Property(e => e.Cest)
                .HasMaxLength(7)
                .IsUnicode(false);
            entity.Property(e => e.Cfop)
                .HasMaxLength(4)
                .IsUnicode(false);
            entity.Property(e => e.CodigoProduto)
                .HasMaxLength(60)
                .IsUnicode(false);
            entity.Property(e => e.DescricaoProduto)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.ItemPedidoCliente)
                .HasMaxLength(45)
                .IsUnicode(false);
            entity.Property(e => e.Ncm)
                .HasMaxLength(8)
                .IsUnicode(false);
            entity.Property(e => e.PedidoCliente)
                .HasMaxLength(45)
                .IsUnicode(false);
            entity.Property(e => e.PrecoUnitario).HasColumnType("decimal(16, 5)");
            entity.Property(e => e.Quantidade).HasColumnType("decimal(16, 3)");
            entity.Property(e => e.Unidade)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.ValorDesconto).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorFrete).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorOutrasDespesas).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorProduto).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorSeguro).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorTotal).HasColumnType("decimal(16, 2)");

            entity.HasOne(d => d.IdNotaFiscalNavigation).WithMany(p => p.NotaFiscalItems)
                .HasForeignKey(d => d.IdNotaFiscal)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_NotaFiscalItem_NotaFiscal");
        });

        modelBuilder.Entity<NotaFiscalItemTributo>(entity =>
        {
            entity.HasKey(e => e.IdNotaFiscalItemTributo);

            entity.ToTable("NotaFiscalItemTributo");

            entity.Property(e => e.Aliquota).HasColumnType("decimal(9, 4)");
            entity.Property(e => e.BaseCalculo).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.CclassTrib)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("CClassTrib");
            entity.Property(e => e.CodigoBeneficioFiscal)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.Csosn)
                .HasMaxLength(5)
                .IsUnicode(false);
            entity.Property(e => e.Cst)
                .HasMaxLength(5)
                .IsUnicode(false);
            entity.Property(e => e.Observacao)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.PercentualReducao).HasColumnType("decimal(9, 4)");
            entity.Property(e => e.TipoTributo)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.Valor).HasColumnType("decimal(16, 2)");
            entity.Property(e => e.ValorCreditoPresumido).HasColumnType("decimal(16, 2)");

            entity.HasOne(d => d.IdNotaFiscalItemNavigation).WithMany(p => p.NotaFiscalItemTributos)
                .HasForeignKey(d => d.IdNotaFiscalItem)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_NotaFiscalItemTributo_Item");
        });

        modelBuilder.Entity<Cfop>(entity =>
        {
            entity.HasKey(e => e.IdCfop);

            entity.ToTable("Cfop");

            entity.HasIndex(e => e.Cfop1, "UQ_Cfop").IsUnique();

            entity.Property(e => e.Cfop1)
                .HasMaxLength(4)
                .IsUnicode(false)
                .HasColumnName("Cfop");
            entity.Property(e => e.DataCadastro).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Descricao)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.Devolucao)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.Icms)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.Interestadual)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.Obs)
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.TipoOperacao)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.Venda)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
        });

        // manual: re-scaffold sobrescreve
        modelBuilder.Entity<ConfiguracaoSmtp>(entity =>
        {
            entity.HasKey(e => e.IdConfiguracaoSmtp).HasName("CONFIGURACAO_SMTP_PK");

            entity.ToTable("CONFIGURACAO_SMTP");

            entity.Property(e => e.IdConfiguracaoSmtp)
                .ValueGeneratedNever()
                .HasColumnName("ID_CONFIGURACAO_SMTP");
            entity.Property(e => e.DataAlteracao).HasColumnName("DATA_ALTERACAO");
            entity.Property(e => e.Host)
                .HasMaxLength(200)
                .HasColumnName("HOST");
            entity.Property(e => e.IdUsuarioAlteracao).HasColumnName("ID_USUARIO_ALTERACAO");
            entity.Property(e => e.Porta).HasColumnName("PORTA");
            entity.Property(e => e.RemetenteEmail)
                .HasMaxLength(200)
                .HasColumnName("REMETENTE_EMAIL");
            entity.Property(e => e.RemetenteNome)
                .HasMaxLength(200)
                .HasColumnName("REMETENTE_NOME");
            entity.Property(e => e.SenhaCript).HasColumnName("SENHA_CRIPT");
            entity.Property(e => e.UrlBaseFront)
                .HasMaxLength(300)
                .HasColumnName("URL_BASE_FRONT");
            entity.Property(e => e.Usuario)
                .HasMaxLength(200)
                .HasColumnName("USUARIO");
            entity.Property(e => e.UsarSsl).HasColumnName("USAR_SSL");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
