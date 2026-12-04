/*
  Modulo INVENTARIO (legado: tela UInventario - conferencia e ajuste de saldo por lote).
  Cria INVENTARIOS (cabecalho) e INVENTARIOS_ITENS (foto do saldo, contagem, diferenca e trilha do ajuste).
  Idempotente. Rodar ANTES de subir a API. NAO altera nenhuma tabela existente (LOTES e alterada somente
  em runtime, na confirmacao de um inventario, de forma transacional e registrada em INVENTARIOS_ITENS).
  Entidades adicionadas manualmente (Models/Inventario.cs + Data/AppDbContext.Inventario.cs) - reaplicar
  apos re-scaffold se necessario. Permissoes inventario.read/create/update semeadas no start (Auth/DbSeed.cs).
*/

IF OBJECT_ID('dbo.INVENTARIOS', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INVENTARIOS (
        ID_INVENTARIO         INT IDENTITY(1,1) NOT NULL,
        DATA_ABERTURA         DATETIME     NOT NULL CONSTRAINT DF_INVENTARIOS_DATA_ABERTURA DEFAULT GETDATE(),
        ID_USUARIO_ABERTURA   INT          NULL,
        STATUS                VARCHAR(12)  NOT NULL CONSTRAINT DF_INVENTARIOS_STATUS DEFAULT 'ABERTO',  -- ABERTO / CONFIRMADO / ABANDONADO
        OBSERVACAO            VARCHAR(500) NULL,
        FILTRO_ID_PRODUTO     INT          NULL,
        FILTRO_ID_LOTE        INT          NULL,
        FILTRO_PRATELEIRA     VARCHAR(45)  NULL,
        DATA_FECHAMENTO       DATETIME     NULL,
        ID_USUARIO_FECHAMENTO INT          NULL,
        CONSTRAINT PK_INVENTARIOS PRIMARY KEY (ID_INVENTARIO),
        CONSTRAINT CK_INVENTARIOS_STATUS CHECK (STATUS IN ('ABERTO','CONFIRMADO','ABANDONADO'))
    );
END
GO

IF OBJECT_ID('dbo.INVENTARIOS_ITENS', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.INVENTARIOS_ITENS (
        ID_INVENTARIO_ITEM       INT IDENTITY(1,1) NOT NULL,
        ID_INVENTARIO            INT           NOT NULL,
        ID_LOTE                  INT           NOT NULL,
        ID_PRODUTO               INT           NOT NULL,
        SALDO_SISTEMA            DECIMAL(16,3) NOT NULL,   -- foto na abertura: LOTES.Quantidade - LOTES.QtdUtilizada
        SALDO_CONTADO            DECIMAL(16,3) NULL,       -- NULL = nao contado (nao gera ajuste)
        DIFERENCA                DECIMAL(16,3) NULL,       -- SALDO_CONTADO - SALDO_SISTEMA
        DATA_CONTAGEM            DATETIME      NULL,
        ID_USUARIO_CONTAGEM      INT           NULL,
        AJUSTE_APLICADO          DECIMAL(16,3) NULL,       -- preenchido so na confirmacao: delta somado a LOTES.Quantidade
        QUANTIDADE_LOTE_ANTERIOR DECIMAL(16,3) NULL,       -- LOTES.Quantidade antes do ajuste
        QUANTIDADE_LOTE_NOVA     DECIMAL(16,3) NULL,       -- LOTES.Quantidade depois do ajuste
        CONSTRAINT PK_INVENTARIOS_ITENS PRIMARY KEY (ID_INVENTARIO_ITEM),
        CONSTRAINT FK_INVENTARIOS_ITENS_INVENTARIO FOREIGN KEY (ID_INVENTARIO) REFERENCES dbo.INVENTARIOS (ID_INVENTARIO),
        CONSTRAINT UQ_INVENTARIOS_ITENS_LOTE UNIQUE (ID_INVENTARIO, ID_LOTE)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_INVENTARIOS_ITENS_LOTE' AND object_id = OBJECT_ID('dbo.INVENTARIOS_ITENS'))
    CREATE INDEX IX_INVENTARIOS_ITENS_LOTE ON dbo.INVENTARIOS_ITENS (ID_LOTE);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_INVENTARIOS_STATUS' AND object_id = OBJECT_ID('dbo.INVENTARIOS'))
    CREATE INDEX IX_INVENTARIOS_STATUS ON dbo.INVENTARIOS (STATUS, DATA_ABERTURA);
GO
