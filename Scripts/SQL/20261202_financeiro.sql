SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

/*
  Modulo Financeiro (contas a receber/pagar, cobranca) - DDL SQL Server.
  Spec: docs/superpowers/specs/2026-12-02-financeiro-design.md (secoes 6, 7, 11, 12).
  Convencao: tabelas/colunas PascalCase (como NotaFiscal); FKs para tabelas legadas apontam
  para CLIENTES(ID_CLIENTE), FORNECEDORES(ID_FORNECEDOR), EMPRESA(ID_EMPRESA), USUARIOS(ID_USUARIO)
  e NotaFiscal(IdNotaFiscal bigint). Valores monetarios decimal(18,2).
  Script idempotente (IF NOT EXISTS). Apenas CRIA objetos e insere permissoes.
  Apos aplicar: re-scaffold (sobrescreve Models/ e AppDbContext - avisar antes).
*/

IF OBJECT_ID(N'dbo.ContaBancaria', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ContaBancaria
    (
        IdContaBancaria INT IDENTITY(1,1) NOT NULL,
        IdEmpresa                 INT           NOT NULL,
        Descricao                 VARCHAR(100)  NOT NULL,
        CodigoBanco               VARCHAR(5)    NOT NULL,
        Agencia                   VARCHAR(10)   NOT NULL,
        AgenciaDigito             VARCHAR(2)    NULL,
        Conta                     VARCHAR(20)   NOT NULL,
        ContaDigito               VARCHAR(2)    NULL,
        Carteira                  VARCHAR(10)   NULL,
        ConvenioCedente           VARCHAR(30)   NULL,
        Provedor                  VARCHAR(30)   NOT NULL,   -- ex.: CNAB400_ITAU
        ProximaSequenciaRemessa   INT           NOT NULL CONSTRAINT DF_ContaBancaria_ProxSeq DEFAULT (1),
        EstrategiaNossoNumero     VARCHAR(15)   NOT NULL CONSTRAINT DF_ContaBancaria_EstrNN DEFAULT ('NF_PARCELA'),
        JurosMesPercentual        DECIMAL(9,4)  NOT NULL CONSTRAINT DF_ContaBancaria_Juros DEFAULT (0),
        MultaPercentual           DECIMAL(9,4)  NOT NULL CONSTRAINT DF_ContaBancaria_Multa DEFAULT (0),
        DescontoPercentual        DECIMAL(9,4)  NOT NULL CONSTRAINT DF_ContaBancaria_Desc DEFAULT (0),
        DiasCarencia              INT           NOT NULL CONSTRAINT DF_ContaBancaria_Carencia DEFAULT (0),
        DiasProtesto              INT           NULL,
        DiasBaixa                 INT           NULL,
        Instrucoes                VARCHAR(500)  NULL,
        Padrao                    BIT           NOT NULL CONSTRAINT DF_ContaBancaria_Padrao DEFAULT (0),
        Ativo                     BIT           NOT NULL CONSTRAINT DF_ContaBancaria_Ativo DEFAULT (1),
        DataCadastro          DATETIME2(7)  NOT NULL CONSTRAINT DF_ContaBancaria_DataCadastro DEFAULT (SYSDATETIME()),
        IdUsuarioCadastro     INT           NULL,
        DataAlteracao         DATETIME2(7)  NULL,
        IdUsuarioAlteracao    INT           NULL,
        CONSTRAINT PK_ContaBancaria PRIMARY KEY CLUSTERED (IdContaBancaria),
        CONSTRAINT CK_ContaBancaria_EstrategiaNN CHECK (EstrategiaNossoNumero IN ('NF_PARCELA','SEQUENCIAL')),
        CONSTRAINT CK_ContaBancaria_Seq CHECK (ProximaSequenciaRemessa >= 1)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ContaBancaria_IdEmpresa')
    ALTER TABLE dbo.ContaBancaria ADD CONSTRAINT FK_ContaBancaria_IdEmpresa FOREIGN KEY (IdEmpresa) REFERENCES dbo.EMPRESA (ID_EMPRESA);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ContaBancaria_IdEmpresa' AND object_id = OBJECT_ID(N'dbo.ContaBancaria'))
    CREATE NONCLUSTERED INDEX IX_ContaBancaria_IdEmpresa ON dbo.ContaBancaria (IdEmpresa);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ContaBancaria_Padrao_Empresa' AND object_id = OBJECT_ID(N'dbo.ContaBancaria'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_ContaBancaria_Padrao_Empresa ON dbo.ContaBancaria (IdEmpresa) WHERE Padrao = 1;
GO

IF OBJECT_ID(N'dbo.PlanoConta', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PlanoConta
    (
        IdPlanoConta INT IDENTITY(1,1) NOT NULL,
        IdPai       INT           NULL,
        Codigo      VARCHAR(20)   NOT NULL,
        Descricao   VARCHAR(120)  NOT NULL,
        Nivel       TINYINT       NOT NULL,                 -- 1=grupo, 2=sub1, 3=sub2
        Natureza    CHAR(1)       NOT NULL,                 -- F=fixa, V=variavel, I=investimento
        Ativo       BIT           NOT NULL CONSTRAINT DF_PlanoConta_Ativo DEFAULT (1),
        DataCadastro          DATETIME2(7)  NOT NULL CONSTRAINT DF_PlanoConta_DataCadastro DEFAULT (SYSDATETIME()),
        IdUsuarioCadastro     INT           NULL,
        DataAlteracao         DATETIME2(7)  NULL,
        IdUsuarioAlteracao    INT           NULL,
        CONSTRAINT PK_PlanoConta PRIMARY KEY CLUSTERED (IdPlanoConta),
        CONSTRAINT CK_PlanoConta_Natureza CHECK (Natureza IN ('F','V','I')),
        CONSTRAINT CK_PlanoConta_Nivel CHECK (Nivel BETWEEN 1 AND 3)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PlanoConta_IdPai')
    ALTER TABLE dbo.PlanoConta ADD CONSTRAINT FK_PlanoConta_IdPai FOREIGN KEY (IdPai) REFERENCES dbo.PlanoConta (IdPlanoConta);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PlanoConta_Codigo' AND object_id = OBJECT_ID(N'dbo.PlanoConta'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_PlanoConta_Codigo ON dbo.PlanoConta (Codigo);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PlanoConta_IdPai' AND object_id = OBJECT_ID(N'dbo.PlanoConta'))
    CREATE NONCLUSTERED INDEX IX_PlanoConta_IdPai ON dbo.PlanoConta (IdPai);
GO

IF OBJECT_ID(N'dbo.TipoPagamento', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TipoPagamento
    (
        IdTipoPagamento INT IDENTITY(1,1) NOT NULL,
        Descricao   VARCHAR(60)   NOT NULL,
        Ativo       BIT           NOT NULL CONSTRAINT DF_TipoPagamento_Ativo DEFAULT (1),
        DataCadastro          DATETIME2(7)  NOT NULL CONSTRAINT DF_TipoPagamento_DataCadastro DEFAULT (SYSDATETIME()),
        IdUsuarioCadastro     INT           NULL,
        DataAlteracao         DATETIME2(7)  NULL,
        IdUsuarioAlteracao    INT           NULL,
        CONSTRAINT PK_TipoPagamento PRIMARY KEY CLUSTERED (IdTipoPagamento)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_TipoPagamento_Descricao' AND object_id = OBJECT_ID(N'dbo.TipoPagamento'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_TipoPagamento_Descricao ON dbo.TipoPagamento (Descricao);
GO

IF OBJECT_ID(N'dbo.ClienteDiaPagamento', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ClienteDiaPagamento
    (
        IdClienteDiaPagamento INT IDENTITY(1,1) NOT NULL,
        IdCliente   INT           NOT NULL,
        DiaSemana   TINYINT       NOT NULL,                 -- 1=domingo ... 7=sabado (Delphi DayOfWeek)
        DataCadastro          DATETIME2(7)  NOT NULL CONSTRAINT DF_ClienteDiaPagamento_DataCadastro DEFAULT (SYSDATETIME()),
        IdUsuarioCadastro     INT           NULL,
        DataAlteracao         DATETIME2(7)  NULL,
        IdUsuarioAlteracao    INT           NULL,
        CONSTRAINT PK_ClienteDiaPagamento PRIMARY KEY CLUSTERED (IdClienteDiaPagamento),
        CONSTRAINT CK_ClienteDiaPagamento_Dia CHECK (DiaSemana BETWEEN 1 AND 7)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ClienteDiaPagamento_IdCliente')
    ALTER TABLE dbo.ClienteDiaPagamento ADD CONSTRAINT FK_ClienteDiaPagamento_IdCliente FOREIGN KEY (IdCliente) REFERENCES dbo.CLIENTES (ID_CLIENTE);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ClienteDiaPagamento_IdCliente' AND object_id = OBJECT_ID(N'dbo.ClienteDiaPagamento'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_ClienteDiaPagamento_IdCliente ON dbo.ClienteDiaPagamento (IdCliente);
GO

IF OBJECT_ID(N'dbo.TituloReceber', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TituloReceber
    (
        IdTituloReceber INT IDENTITY(1,1) NOT NULL,
        IdCliente        INT            NOT NULL,
        IdEmpresa        INT            NOT NULL,
        IdNotaFiscal     BIGINT         NULL,
        NumeroDocumento  VARCHAR(20)    NOT NULL,
        DataEmissao      DATE           NOT NULL,
        ValorTotal       DECIMAL(18,2)  NOT NULL,
        Status           VARCHAR(15)    NOT NULL CONSTRAINT DF_TituloReceber_Status DEFAULT ('ABERTO'),
        Observacao       VARCHAR(500)   NULL,
        DataCadastro          DATETIME2(7)  NOT NULL CONSTRAINT DF_TituloReceber_DataCadastro DEFAULT (SYSDATETIME()),
        IdUsuarioCadastro     INT           NULL,
        DataAlteracao         DATETIME2(7)  NULL,
        IdUsuarioAlteracao    INT           NULL,
        CONSTRAINT PK_TituloReceber PRIMARY KEY CLUSTERED (IdTituloReceber),
        CONSTRAINT CK_TituloReceber_Status CHECK (Status IN ('ABERTO','PARCIAL','PAGO','CANCELADO')),
        CONSTRAINT CK_TituloReceber_Valor CHECK (ValorTotal >= 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TituloReceber_IdCliente')
    ALTER TABLE dbo.TituloReceber ADD CONSTRAINT FK_TituloReceber_IdCliente FOREIGN KEY (IdCliente) REFERENCES dbo.CLIENTES (ID_CLIENTE);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TituloReceber_IdEmpresa')
    ALTER TABLE dbo.TituloReceber ADD CONSTRAINT FK_TituloReceber_IdEmpresa FOREIGN KEY (IdEmpresa) REFERENCES dbo.EMPRESA (ID_EMPRESA);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TituloReceber_IdNotaFiscal')
    ALTER TABLE dbo.TituloReceber ADD CONSTRAINT FK_TituloReceber_IdNotaFiscal FOREIGN KEY (IdNotaFiscal) REFERENCES dbo.NotaFiscal (IdNotaFiscal);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TituloReceber_IdCliente' AND object_id = OBJECT_ID(N'dbo.TituloReceber'))
    CREATE NONCLUSTERED INDEX IX_TituloReceber_IdCliente ON dbo.TituloReceber (IdCliente);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TituloReceber_IdEmpresa' AND object_id = OBJECT_ID(N'dbo.TituloReceber'))
    CREATE NONCLUSTERED INDEX IX_TituloReceber_IdEmpresa ON dbo.TituloReceber (IdEmpresa);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TituloReceber_IdNotaFiscal' AND object_id = OBJECT_ID(N'dbo.TituloReceber'))
    CREATE NONCLUSTERED INDEX IX_TituloReceber_IdNotaFiscal ON dbo.TituloReceber (IdNotaFiscal);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TituloReceber_Status' AND object_id = OBJECT_ID(N'dbo.TituloReceber'))
    CREATE NONCLUSTERED INDEX IX_TituloReceber_Status ON dbo.TituloReceber (Status);
GO

IF OBJECT_ID(N'dbo.Remessa', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Remessa
    (
        IdRemessa INT IDENTITY(1,1) NOT NULL,
        IdContaBancaria  INT            NOT NULL,
        IdEmpresa        INT            NOT NULL,
        Sequencial       INT            NOT NULL,
        GeradaEm         DATETIME2(7)   NOT NULL CONSTRAINT DF_Remessa_GeradaEm DEFAULT (SYSDATETIME()),
        IdUsuario        INT            NULL,
        NomeArquivo      VARCHAR(100)   NULL,
        Conteudo         VARBINARY(MAX) NULL,
        HashArquivo      VARCHAR(64)    NULL,
        QuantidadeItens  INT            NOT NULL CONSTRAINT DF_Remessa_Qtd DEFAULT (0),
        ValorTotal       DECIMAL(18,2)  NOT NULL CONSTRAINT DF_Remessa_Valor DEFAULT (0),
        Status           VARCHAR(15)    NOT NULL CONSTRAINT DF_Remessa_Status DEFAULT ('GERADA'),
        DataCadastro          DATETIME2(7)  NOT NULL CONSTRAINT DF_Remessa_DataCadastro DEFAULT (SYSDATETIME()),
        IdUsuarioCadastro     INT           NULL,
        DataAlteracao         DATETIME2(7)  NULL,
        IdUsuarioAlteracao    INT           NULL,
        CONSTRAINT PK_Remessa PRIMARY KEY CLUSTERED (IdRemessa),
        CONSTRAINT CK_Remessa_Status CHECK (Status IN ('GERADA','ENVIADA','CANCELADA'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Remessa_IdContaBancaria')
    ALTER TABLE dbo.Remessa ADD CONSTRAINT FK_Remessa_IdContaBancaria FOREIGN KEY (IdContaBancaria) REFERENCES dbo.ContaBancaria (IdContaBancaria);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Remessa_IdEmpresa')
    ALTER TABLE dbo.Remessa ADD CONSTRAINT FK_Remessa_IdEmpresa FOREIGN KEY (IdEmpresa) REFERENCES dbo.EMPRESA (ID_EMPRESA);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Remessa_IdUsuario')
    ALTER TABLE dbo.Remessa ADD CONSTRAINT FK_Remessa_IdUsuario FOREIGN KEY (IdUsuario) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Remessa_Conta_Sequencial' AND object_id = OBJECT_ID(N'dbo.Remessa'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_Remessa_Conta_Sequencial ON dbo.Remessa (IdContaBancaria, Sequencial);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Remessa_IdEmpresa' AND object_id = OBJECT_ID(N'dbo.Remessa'))
    CREATE NONCLUSTERED INDEX IX_Remessa_IdEmpresa ON dbo.Remessa (IdEmpresa);
GO

IF OBJECT_ID(N'dbo.ParcelaReceber', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ParcelaReceber
    (
        IdParcelaReceber INT IDENTITY(1,1) NOT NULL,
        IdTituloReceber      INT            NOT NULL,
        IdContaBancaria      INT            NULL,
        Numero               TINYINT        NOT NULL,                -- 1..n (desdobramento A..F)
        Desdobramento        CHAR(1)        NOT NULL,
        VencimentoOriginal   DATE           NOT NULL,
        VencimentoAcordado   DATE           NULL,
        ValorOriginal        DECIMAL(18,2)  NOT NULL,
        Saldo                DECIMAL(18,2)  NOT NULL,
        Status               VARCHAR(15)    NOT NULL CONSTRAINT DF_ParcelaReceber_Status DEFAULT ('ABERTA'),
        NossoNumero          VARCHAR(20)    NULL,
        IdRemessaVigente     INT            NULL,                    -- remessa em que a parcela esta enviada (NULL = elegivel)
        ChaveIdempotencia    VARCHAR(60)    NOT NULL,                -- IdNotaFiscal:Numero
        RowVersion           ROWVERSION     NOT NULL,
        DataCadastro          DATETIME2(7)  NOT NULL CONSTRAINT DF_ParcelaReceber_DataCadastro DEFAULT (SYSDATETIME()),
        IdUsuarioCadastro     INT           NULL,
        DataAlteracao         DATETIME2(7)  NULL,
        IdUsuarioAlteracao    INT           NULL,
        CONSTRAINT PK_ParcelaReceber PRIMARY KEY CLUSTERED (IdParcelaReceber),
        CONSTRAINT CK_ParcelaReceber_Status CHECK (Status IN ('ABERTA','PARCIAL','PAGA','CANCELADA')),
        CONSTRAINT CK_ParcelaReceber_Valores CHECK (ValorOriginal >= 0 AND Saldo >= 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ParcelaReceber_IdTituloReceber')
    ALTER TABLE dbo.ParcelaReceber ADD CONSTRAINT FK_ParcelaReceber_IdTituloReceber FOREIGN KEY (IdTituloReceber) REFERENCES dbo.TituloReceber (IdTituloReceber);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ParcelaReceber_IdContaBancaria')
    ALTER TABLE dbo.ParcelaReceber ADD CONSTRAINT FK_ParcelaReceber_IdContaBancaria FOREIGN KEY (IdContaBancaria) REFERENCES dbo.ContaBancaria (IdContaBancaria);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ParcelaReceber_IdRemessaVigente')
    ALTER TABLE dbo.ParcelaReceber ADD CONSTRAINT FK_ParcelaReceber_IdRemessaVigente FOREIGN KEY (IdRemessaVigente) REFERENCES dbo.Remessa (IdRemessa);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ParcelaReceber_ChaveIdempotencia' AND object_id = OBJECT_ID(N'dbo.ParcelaReceber'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_ParcelaReceber_ChaveIdempotencia ON dbo.ParcelaReceber (ChaveIdempotencia);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ParcelaReceber_Titulo_Numero' AND object_id = OBJECT_ID(N'dbo.ParcelaReceber'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_ParcelaReceber_Titulo_Numero ON dbo.ParcelaReceber (IdTituloReceber, Numero);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ParcelaReceber_IdContaBancaria' AND object_id = OBJECT_ID(N'dbo.ParcelaReceber'))
    CREATE NONCLUSTERED INDEX IX_ParcelaReceber_IdContaBancaria ON dbo.ParcelaReceber (IdContaBancaria);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ParcelaReceber_IdRemessaVigente' AND object_id = OBJECT_ID(N'dbo.ParcelaReceber'))
    CREATE NONCLUSTERED INDEX IX_ParcelaReceber_IdRemessaVigente ON dbo.ParcelaReceber (IdRemessaVigente);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ParcelaReceber_Status_Vencimento' AND object_id = OBJECT_ID(N'dbo.ParcelaReceber'))
    CREATE NONCLUSTERED INDEX IX_ParcelaReceber_Status_Vencimento ON dbo.ParcelaReceber (Status, VencimentoOriginal);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ParcelaReceber_NossoNumero' AND object_id = OBJECT_ID(N'dbo.ParcelaReceber'))
    CREATE NONCLUSTERED INDEX IX_ParcelaReceber_NossoNumero ON dbo.ParcelaReceber (IdContaBancaria, NossoNumero) WHERE NossoNumero IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.RemessaItem', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RemessaItem
    (
        IdRemessaItem INT IDENTITY(1,1) NOT NULL,
        IdRemessa          INT           NOT NULL,
        IdParcelaReceber   INT           NOT NULL,
        NossoNumero        VARCHAR(20)   NOT NULL,
        OcorrenciaEnviada  VARCHAR(5)    NOT NULL,
        DataCadastro          DATETIME2(7)  NOT NULL CONSTRAINT DF_RemessaItem_DataCadastro DEFAULT (SYSDATETIME()),
        IdUsuarioCadastro     INT           NULL,
        DataAlteracao         DATETIME2(7)  NULL,
        IdUsuarioAlteracao    INT           NULL,
        CONSTRAINT PK_RemessaItem PRIMARY KEY CLUSTERED (IdRemessaItem)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RemessaItem_IdRemessa')
    ALTER TABLE dbo.RemessaItem ADD CONSTRAINT FK_RemessaItem_IdRemessa FOREIGN KEY (IdRemessa) REFERENCES dbo.Remessa (IdRemessa);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RemessaItem_IdParcelaReceber')
    ALTER TABLE dbo.RemessaItem ADD CONSTRAINT FK_RemessaItem_IdParcelaReceber FOREIGN KEY (IdParcelaReceber) REFERENCES dbo.ParcelaReceber (IdParcelaReceber);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_RemessaItem_Remessa_Parcela' AND object_id = OBJECT_ID(N'dbo.RemessaItem'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_RemessaItem_Remessa_Parcela ON dbo.RemessaItem (IdRemessa, IdParcelaReceber);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RemessaItem_IdParcelaReceber' AND object_id = OBJECT_ID(N'dbo.RemessaItem'))
    CREATE NONCLUSTERED INDEX IX_RemessaItem_IdParcelaReceber ON dbo.RemessaItem (IdParcelaReceber);
GO

IF OBJECT_ID(N'dbo.Retorno', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Retorno
    (
        IdRetorno INT IDENTITY(1,1) NOT NULL,
        IdContaBancaria    INT            NOT NULL,
        NomeArquivo        VARCHAR(100)   NULL,
        HashArquivo        VARCHAR(64)    NOT NULL,
        Conteudo           VARBINARY(MAX) NULL,
        ProcessadoEm       DATETIME2(7)   NOT NULL CONSTRAINT DF_Retorno_ProcessadoEm DEFAULT (SYSDATETIME()),
        IdUsuario          INT            NULL,
        TotalItens         INT            NOT NULL CONSTRAINT DF_Retorno_Total DEFAULT (0),
        TotalBaixados      INT            NOT NULL CONSTRAINT DF_Retorno_Baixados DEFAULT (0),
        TotalDivergencias  INT            NOT NULL CONSTRAINT DF_Retorno_Diverg DEFAULT (0),
        DataCadastro          DATETIME2(7)  NOT NULL CONSTRAINT DF_Retorno_DataCadastro DEFAULT (SYSDATETIME()),
        IdUsuarioCadastro     INT           NULL,
        DataAlteracao         DATETIME2(7)  NULL,
        IdUsuarioAlteracao    INT           NULL,
        CONSTRAINT PK_Retorno PRIMARY KEY CLUSTERED (IdRetorno)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Retorno_IdContaBancaria')
    ALTER TABLE dbo.Retorno ADD CONSTRAINT FK_Retorno_IdContaBancaria FOREIGN KEY (IdContaBancaria) REFERENCES dbo.ContaBancaria (IdContaBancaria);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Retorno_IdUsuario')
    ALTER TABLE dbo.Retorno ADD CONSTRAINT FK_Retorno_IdUsuario FOREIGN KEY (IdUsuario) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Retorno_Conta_Hash' AND object_id = OBJECT_ID(N'dbo.Retorno'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_Retorno_Conta_Hash ON dbo.Retorno (IdContaBancaria, HashArquivo);
GO

IF OBJECT_ID(N'dbo.RetornoItem', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RetornoItem
    (
        IdRetornoItem INT IDENTITY(1,1) NOT NULL,
        IdRetorno         INT            NOT NULL,
        IdParcelaReceber  INT            NULL,
        NossoNumero       VARCHAR(20)    NULL,
        Ocorrencia        VARCHAR(20)    NOT NULL,   -- LIQUIDADO|ENTRADA_CONFIRMADA|REJEITADO|BAIXADO|PROTESTADO|OUTRAS
        ValorPago         DECIMAL(18,2)  NULL,
        Juros             DECIMAL(18,2)  NULL,
        Desconto          DECIMAL(18,2)  NULL,
        DataOcorrencia    DATE           NULL,
        Resultado         VARCHAR(15)    NOT NULL,   -- PROCESSADO|DIVERGENCIA|ERRO|IGNORADO
        Erro              VARCHAR(500)   NULL,
        DataCadastro          DATETIME2(7)  NOT NULL CONSTRAINT DF_RetornoItem_DataCadastro DEFAULT (SYSDATETIME()),
        IdUsuarioCadastro     INT           NULL,
        DataAlteracao         DATETIME2(7)  NULL,
        IdUsuarioAlteracao    INT           NULL,
        CONSTRAINT PK_RetornoItem PRIMARY KEY CLUSTERED (IdRetornoItem),
        CONSTRAINT CK_RetornoItem_Resultado CHECK (Resultado IN ('PROCESSADO','DIVERGENCIA','ERRO','IGNORADO'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RetornoItem_IdRetorno')
    ALTER TABLE dbo.RetornoItem ADD CONSTRAINT FK_RetornoItem_IdRetorno FOREIGN KEY (IdRetorno) REFERENCES dbo.Retorno (IdRetorno);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RetornoItem_IdParcelaReceber')
    ALTER TABLE dbo.RetornoItem ADD CONSTRAINT FK_RetornoItem_IdParcelaReceber FOREIGN KEY (IdParcelaReceber) REFERENCES dbo.ParcelaReceber (IdParcelaReceber);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RetornoItem_IdRetorno' AND object_id = OBJECT_ID(N'dbo.RetornoItem'))
    CREATE NONCLUSTERED INDEX IX_RetornoItem_IdRetorno ON dbo.RetornoItem (IdRetorno);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RetornoItem_IdParcelaReceber' AND object_id = OBJECT_ID(N'dbo.RetornoItem'))
    CREATE NONCLUSTERED INDEX IX_RetornoItem_IdParcelaReceber ON dbo.RetornoItem (IdParcelaReceber);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RetornoItem_NossoNumero' AND object_id = OBJECT_ID(N'dbo.RetornoItem'))
    CREATE NONCLUSTERED INDEX IX_RetornoItem_NossoNumero ON dbo.RetornoItem (NossoNumero);
GO

IF OBJECT_ID(N'dbo.BaixaReceber', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BaixaReceber
    (
        IdBaixaReceber INT IDENTITY(1,1) NOT NULL,
        IdParcelaReceber  INT            NOT NULL,
        Tipo              VARCHAR(10)    NOT NULL,
        Valor             DECIMAL(18,2)  NOT NULL,
        DataPagamento     DATE           NOT NULL,
        DataBaixa         DATETIME2(7)   NOT NULL CONSTRAINT DF_BaixaReceber_DataBaixa DEFAULT (SYSDATETIME()),
        IdUsuario         INT            NOT NULL,
        Origem            VARCHAR(10)    NOT NULL,
        IdRetorno         INT            NULL,
        Motivo            VARCHAR(255)   NULL,
        IdBaixaEstornada  INT            NULL,
        DataCadastro          DATETIME2(7)  NOT NULL CONSTRAINT DF_BaixaReceber_DataCadastro DEFAULT (SYSDATETIME()),
        IdUsuarioCadastro     INT           NULL,
        DataAlteracao         DATETIME2(7)  NULL,
        IdUsuarioAlteracao    INT           NULL,
        CONSTRAINT PK_BaixaReceber PRIMARY KEY CLUSTERED (IdBaixaReceber),
        CONSTRAINT CK_BaixaReceber_Tipo CHECK (Tipo IN ('PAGAMENTO','JUROS','DESCONTO','ESTORNO')),
        CONSTRAINT CK_BaixaReceber_Origem CHECK (Origem IN ('MANUAL','LOTE','RETORNO')),
        CONSTRAINT CK_BaixaReceber_Valor CHECK (Valor >= 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BaixaReceber_IdParcelaReceber')
    ALTER TABLE dbo.BaixaReceber ADD CONSTRAINT FK_BaixaReceber_IdParcelaReceber FOREIGN KEY (IdParcelaReceber) REFERENCES dbo.ParcelaReceber (IdParcelaReceber);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BaixaReceber_IdUsuario')
    ALTER TABLE dbo.BaixaReceber ADD CONSTRAINT FK_BaixaReceber_IdUsuario FOREIGN KEY (IdUsuario) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BaixaReceber_IdRetorno')
    ALTER TABLE dbo.BaixaReceber ADD CONSTRAINT FK_BaixaReceber_IdRetorno FOREIGN KEY (IdRetorno) REFERENCES dbo.Retorno (IdRetorno);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BaixaReceber_IdBaixaEstornada')
    ALTER TABLE dbo.BaixaReceber ADD CONSTRAINT FK_BaixaReceber_IdBaixaEstornada FOREIGN KEY (IdBaixaEstornada) REFERENCES dbo.BaixaReceber (IdBaixaReceber);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BaixaReceber_IdParcelaReceber' AND object_id = OBJECT_ID(N'dbo.BaixaReceber'))
    CREATE NONCLUSTERED INDEX IX_BaixaReceber_IdParcelaReceber ON dbo.BaixaReceber (IdParcelaReceber);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BaixaReceber_IdRetorno' AND object_id = OBJECT_ID(N'dbo.BaixaReceber'))
    CREATE NONCLUSTERED INDEX IX_BaixaReceber_IdRetorno ON dbo.BaixaReceber (IdRetorno) WHERE IdRetorno IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BaixaReceber_IdBaixaEstornada' AND object_id = OBJECT_ID(N'dbo.BaixaReceber'))
    CREATE NONCLUSTERED INDEX IX_BaixaReceber_IdBaixaEstornada ON dbo.BaixaReceber (IdBaixaEstornada) WHERE IdBaixaEstornada IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BaixaReceber_DataPagamento' AND object_id = OBJECT_ID(N'dbo.BaixaReceber'))
    CREATE NONCLUSTERED INDEX IX_BaixaReceber_DataPagamento ON dbo.BaixaReceber (DataPagamento);
GO

IF OBJECT_ID(N'dbo.TituloPagar', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TituloPagar
    (
        IdTituloPagar INT IDENTITY(1,1) NOT NULL,
        IdFornecedor          INT            NOT NULL,
        IdEmpresa             INT            NOT NULL,
        IdPlanoConta          INT            NULL,
        IdTipoPagamento       INT            NULL,
        NumeroDocumento       VARCHAR(30)    NULL,                 -- doc/NF texto livre
        DocPagamento          VARCHAR(60)    NULL,                 -- cheque etc.
        DataEmissao           DATE           NOT NULL,
        ValorTotal            DECIMAL(18,2)  NOT NULL,
        ForaDoFluxo           BIT            NOT NULL CONSTRAINT DF_TituloPagar_ForaFluxo DEFAULT (0),
        IdPedidoCompra        INT            NULL,                 -- reservado (vinculo futuro, sem FK)
        IdNotaFiscalEntrada   INT            NULL,                 -- reservado (vinculo futuro, sem FK)
        Status                VARCHAR(15)    NOT NULL CONSTRAINT DF_TituloPagar_Status DEFAULT ('ABERTO'),
        Observacao            VARCHAR(500)   NULL,
        DataCadastro          DATETIME2(7)  NOT NULL CONSTRAINT DF_TituloPagar_DataCadastro DEFAULT (SYSDATETIME()),
        IdUsuarioCadastro     INT           NULL,
        DataAlteracao         DATETIME2(7)  NULL,
        IdUsuarioAlteracao    INT           NULL,
        CONSTRAINT PK_TituloPagar PRIMARY KEY CLUSTERED (IdTituloPagar),
        CONSTRAINT CK_TituloPagar_Status CHECK (Status IN ('ABERTO','PARCIAL','PAGO','CANCELADO')),
        CONSTRAINT CK_TituloPagar_Valor CHECK (ValorTotal >= 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TituloPagar_IdFornecedor')
    ALTER TABLE dbo.TituloPagar ADD CONSTRAINT FK_TituloPagar_IdFornecedor FOREIGN KEY (IdFornecedor) REFERENCES dbo.FORNECEDORES (ID_FORNECEDOR);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TituloPagar_IdEmpresa')
    ALTER TABLE dbo.TituloPagar ADD CONSTRAINT FK_TituloPagar_IdEmpresa FOREIGN KEY (IdEmpresa) REFERENCES dbo.EMPRESA (ID_EMPRESA);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TituloPagar_IdPlanoConta')
    ALTER TABLE dbo.TituloPagar ADD CONSTRAINT FK_TituloPagar_IdPlanoConta FOREIGN KEY (IdPlanoConta) REFERENCES dbo.PlanoConta (IdPlanoConta);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TituloPagar_IdTipoPagamento')
    ALTER TABLE dbo.TituloPagar ADD CONSTRAINT FK_TituloPagar_IdTipoPagamento FOREIGN KEY (IdTipoPagamento) REFERENCES dbo.TipoPagamento (IdTipoPagamento);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TituloPagar_IdFornecedor' AND object_id = OBJECT_ID(N'dbo.TituloPagar'))
    CREATE NONCLUSTERED INDEX IX_TituloPagar_IdFornecedor ON dbo.TituloPagar (IdFornecedor);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TituloPagar_IdEmpresa' AND object_id = OBJECT_ID(N'dbo.TituloPagar'))
    CREATE NONCLUSTERED INDEX IX_TituloPagar_IdEmpresa ON dbo.TituloPagar (IdEmpresa);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TituloPagar_IdPlanoConta' AND object_id = OBJECT_ID(N'dbo.TituloPagar'))
    CREATE NONCLUSTERED INDEX IX_TituloPagar_IdPlanoConta ON dbo.TituloPagar (IdPlanoConta);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TituloPagar_IdTipoPagamento' AND object_id = OBJECT_ID(N'dbo.TituloPagar'))
    CREATE NONCLUSTERED INDEX IX_TituloPagar_IdTipoPagamento ON dbo.TituloPagar (IdTipoPagamento);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TituloPagar_Status' AND object_id = OBJECT_ID(N'dbo.TituloPagar'))
    CREATE NONCLUSTERED INDEX IX_TituloPagar_Status ON dbo.TituloPagar (Status);
GO

IF OBJECT_ID(N'dbo.ParcelaPagar', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ParcelaPagar
    (
        IdParcelaPagar INT IDENTITY(1,1) NOT NULL,
        IdTituloPagar      INT            NOT NULL,
        IdContaBancaria    INT            NULL,
        Numero             TINYINT        NOT NULL,
        Vencimento         DATE           NOT NULL,
        Valor              DECIMAL(18,2)  NOT NULL,
        Saldo              DECIMAL(18,2)  NOT NULL,
        Status             VARCHAR(15)    NOT NULL CONSTRAINT DF_ParcelaPagar_Status DEFAULT ('ABERTA'),
        RowVersion         ROWVERSION     NOT NULL,
        DataCadastro          DATETIME2(7)  NOT NULL CONSTRAINT DF_ParcelaPagar_DataCadastro DEFAULT (SYSDATETIME()),
        IdUsuarioCadastro     INT           NULL,
        DataAlteracao         DATETIME2(7)  NULL,
        IdUsuarioAlteracao    INT           NULL,
        CONSTRAINT PK_ParcelaPagar PRIMARY KEY CLUSTERED (IdParcelaPagar),
        CONSTRAINT CK_ParcelaPagar_Status CHECK (Status IN ('ABERTA','PARCIAL','PAGA','CANCELADA')),
        CONSTRAINT CK_ParcelaPagar_Valores CHECK (Valor >= 0 AND Saldo >= 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ParcelaPagar_IdTituloPagar')
    ALTER TABLE dbo.ParcelaPagar ADD CONSTRAINT FK_ParcelaPagar_IdTituloPagar FOREIGN KEY (IdTituloPagar) REFERENCES dbo.TituloPagar (IdTituloPagar);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ParcelaPagar_IdContaBancaria')
    ALTER TABLE dbo.ParcelaPagar ADD CONSTRAINT FK_ParcelaPagar_IdContaBancaria FOREIGN KEY (IdContaBancaria) REFERENCES dbo.ContaBancaria (IdContaBancaria);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ParcelaPagar_Titulo_Numero' AND object_id = OBJECT_ID(N'dbo.ParcelaPagar'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_ParcelaPagar_Titulo_Numero ON dbo.ParcelaPagar (IdTituloPagar, Numero);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ParcelaPagar_IdContaBancaria' AND object_id = OBJECT_ID(N'dbo.ParcelaPagar'))
    CREATE NONCLUSTERED INDEX IX_ParcelaPagar_IdContaBancaria ON dbo.ParcelaPagar (IdContaBancaria);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ParcelaPagar_Status_Vencimento' AND object_id = OBJECT_ID(N'dbo.ParcelaPagar'))
    CREATE NONCLUSTERED INDEX IX_ParcelaPagar_Status_Vencimento ON dbo.ParcelaPagar (Status, Vencimento);
GO

IF OBJECT_ID(N'dbo.BaixaPagar', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BaixaPagar
    (
        IdBaixaPagar INT IDENTITY(1,1) NOT NULL,
        IdParcelaPagar  INT            NOT NULL,
        Tipo              VARCHAR(10)    NOT NULL,
        Valor             DECIMAL(18,2)  NOT NULL,
        DataPagamento     DATE           NOT NULL,
        DataBaixa         DATETIME2(7)   NOT NULL CONSTRAINT DF_BaixaPagar_DataBaixa DEFAULT (SYSDATETIME()),
        IdUsuario         INT            NOT NULL,
        Origem            VARCHAR(10)    NOT NULL,
        Motivo            VARCHAR(255)   NULL,
        IdBaixaEstornada  INT            NULL,
        DataCadastro          DATETIME2(7)  NOT NULL CONSTRAINT DF_BaixaPagar_DataCadastro DEFAULT (SYSDATETIME()),
        IdUsuarioCadastro     INT           NULL,
        DataAlteracao         DATETIME2(7)  NULL,
        IdUsuarioAlteracao    INT           NULL,
        CONSTRAINT PK_BaixaPagar PRIMARY KEY CLUSTERED (IdBaixaPagar),
        CONSTRAINT CK_BaixaPagar_Tipo CHECK (Tipo IN ('PAGAMENTO','JUROS','DESCONTO','ESTORNO')),
        CONSTRAINT CK_BaixaPagar_Origem CHECK (Origem IN ('MANUAL','LOTE')),
        CONSTRAINT CK_BaixaPagar_Valor CHECK (Valor >= 0)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BaixaPagar_IdParcelaPagar')
    ALTER TABLE dbo.BaixaPagar ADD CONSTRAINT FK_BaixaPagar_IdParcelaPagar FOREIGN KEY (IdParcelaPagar) REFERENCES dbo.ParcelaPagar (IdParcelaPagar);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BaixaPagar_IdUsuario')
    ALTER TABLE dbo.BaixaPagar ADD CONSTRAINT FK_BaixaPagar_IdUsuario FOREIGN KEY (IdUsuario) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BaixaPagar_IdBaixaEstornada')
    ALTER TABLE dbo.BaixaPagar ADD CONSTRAINT FK_BaixaPagar_IdBaixaEstornada FOREIGN KEY (IdBaixaEstornada) REFERENCES dbo.BaixaPagar (IdBaixaPagar);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BaixaPagar_IdParcelaPagar' AND object_id = OBJECT_ID(N'dbo.BaixaPagar'))
    CREATE NONCLUSTERED INDEX IX_BaixaPagar_IdParcelaPagar ON dbo.BaixaPagar (IdParcelaPagar);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BaixaPagar_IdBaixaEstornada' AND object_id = OBJECT_ID(N'dbo.BaixaPagar'))
    CREATE NONCLUSTERED INDEX IX_BaixaPagar_IdBaixaEstornada ON dbo.BaixaPagar (IdBaixaEstornada) WHERE IdBaixaEstornada IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BaixaPagar_DataPagamento' AND object_id = OBJECT_ID(N'dbo.BaixaPagar'))
    CREATE NONCLUSTERED INDEX IX_BaixaPagar_DataPagamento ON dbo.BaixaPagar (DataPagamento);
GO

IF OBJECT_ID(N'dbo.PendenciaFinanceira', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PendenciaFinanceira
    (
        IdPendenciaFinanceira INT IDENTITY(1,1) NOT NULL,
        IdNotaFiscal   BIGINT         NOT NULL,
        Tipo           VARCHAR(25)    NOT NULL,
        Motivo         VARCHAR(1000)  NOT NULL,
        Tentativas     INT            NOT NULL CONSTRAINT DF_PendenciaFinanceira_Tent DEFAULT (1),
        Resolvida      BIT            NOT NULL CONSTRAINT DF_PendenciaFinanceira_Resolvida DEFAULT (0),
        DataResolucao  DATETIME2(7)   NULL,
        DataCadastro          DATETIME2(7)  NOT NULL CONSTRAINT DF_PendenciaFinanceira_DataCadastro DEFAULT (SYSDATETIME()),
        IdUsuarioCadastro     INT           NULL,
        DataAlteracao         DATETIME2(7)  NULL,
        IdUsuarioAlteracao    INT           NULL,
        CONSTRAINT PK_PendenciaFinanceira PRIMARY KEY CLUSTERED (IdPendenciaFinanceira),
        CONSTRAINT CK_PendenciaFinanceira_Tipo CHECK (Tipo IN ('GERACAO_FALHOU','CANCELADA_COM_BAIXA','CANCELAMENTO_FALHOU'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PendenciaFinanceira_IdNotaFiscal')
    ALTER TABLE dbo.PendenciaFinanceira ADD CONSTRAINT FK_PendenciaFinanceira_IdNotaFiscal FOREIGN KEY (IdNotaFiscal) REFERENCES dbo.NotaFiscal (IdNotaFiscal);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PendenciaFinanceira_NF_Tipo' AND object_id = OBJECT_ID(N'dbo.PendenciaFinanceira'))
    CREATE NONCLUSTERED INDEX IX_PendenciaFinanceira_NF_Tipo ON dbo.PendenciaFinanceira (IdNotaFiscal, Tipo);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PendenciaFinanceira_NF_Tipo_Aberta' AND object_id = OBJECT_ID(N'dbo.PendenciaFinanceira'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_PendenciaFinanceira_NF_Tipo_Aberta ON dbo.PendenciaFinanceira (IdNotaFiscal, Tipo) WHERE Resolvida = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PendenciaFinanceira_Resolvida' AND object_id = OBJECT_ID(N'dbo.PendenciaFinanceira'))
    CREATE NONCLUSTERED INDEX IX_PendenciaFinanceira_Resolvida ON dbo.PendenciaFinanceira (Resolvida, Tipo);
GO

-- FKs de auditoria para USUARIOS

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ContaBancaria_IdUsuarioCadastro')
    ALTER TABLE dbo.ContaBancaria ADD CONSTRAINT FK_ContaBancaria_IdUsuarioCadastro FOREIGN KEY (IdUsuarioCadastro) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ContaBancaria_IdUsuarioAlteracao')
    ALTER TABLE dbo.ContaBancaria ADD CONSTRAINT FK_ContaBancaria_IdUsuarioAlteracao FOREIGN KEY (IdUsuarioAlteracao) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PlanoConta_IdUsuarioCadastro')
    ALTER TABLE dbo.PlanoConta ADD CONSTRAINT FK_PlanoConta_IdUsuarioCadastro FOREIGN KEY (IdUsuarioCadastro) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PlanoConta_IdUsuarioAlteracao')
    ALTER TABLE dbo.PlanoConta ADD CONSTRAINT FK_PlanoConta_IdUsuarioAlteracao FOREIGN KEY (IdUsuarioAlteracao) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TipoPagamento_IdUsuarioCadastro')
    ALTER TABLE dbo.TipoPagamento ADD CONSTRAINT FK_TipoPagamento_IdUsuarioCadastro FOREIGN KEY (IdUsuarioCadastro) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TipoPagamento_IdUsuarioAlteracao')
    ALTER TABLE dbo.TipoPagamento ADD CONSTRAINT FK_TipoPagamento_IdUsuarioAlteracao FOREIGN KEY (IdUsuarioAlteracao) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ClienteDiaPagamento_IdUsuarioCadastro')
    ALTER TABLE dbo.ClienteDiaPagamento ADD CONSTRAINT FK_ClienteDiaPagamento_IdUsuarioCadastro FOREIGN KEY (IdUsuarioCadastro) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ClienteDiaPagamento_IdUsuarioAlteracao')
    ALTER TABLE dbo.ClienteDiaPagamento ADD CONSTRAINT FK_ClienteDiaPagamento_IdUsuarioAlteracao FOREIGN KEY (IdUsuarioAlteracao) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TituloReceber_IdUsuarioCadastro')
    ALTER TABLE dbo.TituloReceber ADD CONSTRAINT FK_TituloReceber_IdUsuarioCadastro FOREIGN KEY (IdUsuarioCadastro) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TituloReceber_IdUsuarioAlteracao')
    ALTER TABLE dbo.TituloReceber ADD CONSTRAINT FK_TituloReceber_IdUsuarioAlteracao FOREIGN KEY (IdUsuarioAlteracao) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Remessa_IdUsuarioCadastro')
    ALTER TABLE dbo.Remessa ADD CONSTRAINT FK_Remessa_IdUsuarioCadastro FOREIGN KEY (IdUsuarioCadastro) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Remessa_IdUsuarioAlteracao')
    ALTER TABLE dbo.Remessa ADD CONSTRAINT FK_Remessa_IdUsuarioAlteracao FOREIGN KEY (IdUsuarioAlteracao) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ParcelaReceber_IdUsuarioCadastro')
    ALTER TABLE dbo.ParcelaReceber ADD CONSTRAINT FK_ParcelaReceber_IdUsuarioCadastro FOREIGN KEY (IdUsuarioCadastro) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ParcelaReceber_IdUsuarioAlteracao')
    ALTER TABLE dbo.ParcelaReceber ADD CONSTRAINT FK_ParcelaReceber_IdUsuarioAlteracao FOREIGN KEY (IdUsuarioAlteracao) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RemessaItem_IdUsuarioCadastro')
    ALTER TABLE dbo.RemessaItem ADD CONSTRAINT FK_RemessaItem_IdUsuarioCadastro FOREIGN KEY (IdUsuarioCadastro) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RemessaItem_IdUsuarioAlteracao')
    ALTER TABLE dbo.RemessaItem ADD CONSTRAINT FK_RemessaItem_IdUsuarioAlteracao FOREIGN KEY (IdUsuarioAlteracao) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Retorno_IdUsuarioCadastro')
    ALTER TABLE dbo.Retorno ADD CONSTRAINT FK_Retorno_IdUsuarioCadastro FOREIGN KEY (IdUsuarioCadastro) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Retorno_IdUsuarioAlteracao')
    ALTER TABLE dbo.Retorno ADD CONSTRAINT FK_Retorno_IdUsuarioAlteracao FOREIGN KEY (IdUsuarioAlteracao) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RetornoItem_IdUsuarioCadastro')
    ALTER TABLE dbo.RetornoItem ADD CONSTRAINT FK_RetornoItem_IdUsuarioCadastro FOREIGN KEY (IdUsuarioCadastro) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RetornoItem_IdUsuarioAlteracao')
    ALTER TABLE dbo.RetornoItem ADD CONSTRAINT FK_RetornoItem_IdUsuarioAlteracao FOREIGN KEY (IdUsuarioAlteracao) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BaixaReceber_IdUsuarioCadastro')
    ALTER TABLE dbo.BaixaReceber ADD CONSTRAINT FK_BaixaReceber_IdUsuarioCadastro FOREIGN KEY (IdUsuarioCadastro) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BaixaReceber_IdUsuarioAlteracao')
    ALTER TABLE dbo.BaixaReceber ADD CONSTRAINT FK_BaixaReceber_IdUsuarioAlteracao FOREIGN KEY (IdUsuarioAlteracao) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TituloPagar_IdUsuarioCadastro')
    ALTER TABLE dbo.TituloPagar ADD CONSTRAINT FK_TituloPagar_IdUsuarioCadastro FOREIGN KEY (IdUsuarioCadastro) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TituloPagar_IdUsuarioAlteracao')
    ALTER TABLE dbo.TituloPagar ADD CONSTRAINT FK_TituloPagar_IdUsuarioAlteracao FOREIGN KEY (IdUsuarioAlteracao) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ParcelaPagar_IdUsuarioCadastro')
    ALTER TABLE dbo.ParcelaPagar ADD CONSTRAINT FK_ParcelaPagar_IdUsuarioCadastro FOREIGN KEY (IdUsuarioCadastro) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ParcelaPagar_IdUsuarioAlteracao')
    ALTER TABLE dbo.ParcelaPagar ADD CONSTRAINT FK_ParcelaPagar_IdUsuarioAlteracao FOREIGN KEY (IdUsuarioAlteracao) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BaixaPagar_IdUsuarioCadastro')
    ALTER TABLE dbo.BaixaPagar ADD CONSTRAINT FK_BaixaPagar_IdUsuarioCadastro FOREIGN KEY (IdUsuarioCadastro) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BaixaPagar_IdUsuarioAlteracao')
    ALTER TABLE dbo.BaixaPagar ADD CONSTRAINT FK_BaixaPagar_IdUsuarioAlteracao FOREIGN KEY (IdUsuarioAlteracao) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PendenciaFinanceira_IdUsuarioCadastro')
    ALTER TABLE dbo.PendenciaFinanceira ADD CONSTRAINT FK_PendenciaFinanceira_IdUsuarioCadastro FOREIGN KEY (IdUsuarioCadastro) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PendenciaFinanceira_IdUsuarioAlteracao')
    ALTER TABLE dbo.PendenciaFinanceira ADD CONSTRAINT FK_PendenciaFinanceira_IdUsuarioAlteracao FOREIGN KEY (IdUsuarioAlteracao) REFERENCES dbo.USUARIOS (ID_USUARIO);
GO

/* Permissoes do modulo Financeiro + concessao ao perfil ADMIN_SISTEMA. Idempotente. */
DECLARE @codigos TABLE (Codigo VARCHAR(80), Descricao VARCHAR(150));
INSERT INTO @codigos VALUES
 ('financeiro.receber.read',     'Financeiro - contas a receber - visualizar'),
 ('financeiro.receber.create',   'Financeiro - contas a receber - criar'),
 ('financeiro.receber.update',   'Financeiro - contas a receber - alterar'),
 ('financeiro.receber.delete',   'Financeiro - contas a receber - excluir/cancelar'),
 ('financeiro.pagar.read',       'Financeiro - contas a pagar - visualizar'),
 ('financeiro.pagar.create',     'Financeiro - contas a pagar - criar'),
 ('financeiro.pagar.update',     'Financeiro - contas a pagar - alterar'),
 ('financeiro.pagar.delete',     'Financeiro - contas a pagar - excluir/cancelar'),
 ('financeiro.cobranca.read',    'Financeiro - cobranca - visualizar'),
 ('financeiro.cobranca.create',  'Financeiro - cobranca - gerar remessa/processar retorno'),
 ('financeiro.cobranca.update',  'Financeiro - cobranca - alterar'),
 ('financeiro.cobranca.delete',  'Financeiro - cobranca - excluir'),
 ('financeiro.cadastros.read',   'Financeiro - cadastros (contas, plano, tipos) - visualizar'),
 ('financeiro.cadastros.create', 'Financeiro - cadastros - criar'),
 ('financeiro.cadastros.update', 'Financeiro - cadastros - alterar'),
 ('financeiro.cadastros.delete', 'Financeiro - cadastros - excluir'),
 ('financeiro.baixar',           'Financeiro - baixar parcelas'),
 ('financeiro.estornar',         'Financeiro - estornar baixas');

INSERT INTO dbo.PERMISSOES (CODIGO, DESCRICAO, ATIVO)
SELECT c.Codigo, c.Descricao, 1 FROM @codigos c
 WHERE NOT EXISTS (SELECT 1 FROM dbo.PERMISSOES p WHERE p.CODIGO = c.Codigo);

INSERT INTO dbo.PERFIS_PERMISSOES (ID_PERFIL, ID_PERMISSAO)
SELECT pf.ID_PERFIL, p.ID_PERMISSAO
  FROM dbo.PERFIS pf
  JOIN dbo.PERMISSOES p ON p.CODIGO IN (SELECT Codigo FROM @codigos)
 WHERE pf.NOME = 'ADMIN_SISTEMA'
   AND NOT EXISTS (SELECT 1 FROM dbo.PERFIS_PERMISSOES x WHERE x.ID_PERFIL = pf.ID_PERFIL AND x.ID_PERMISSAO = p.ID_PERMISSAO);
GO
