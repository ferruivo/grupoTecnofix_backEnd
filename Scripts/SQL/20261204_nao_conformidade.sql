/*
  Modulo NAO CONFORMIDADE (legado: tabelas nc e inc, tela UNaoConformidade).
  Cria NAO_CONFORMIDADES (cabecalho) e NAO_CONFORMIDADES_ACOES (plano de acao 5W2H: o que/como/quem/quando).
  Idempotente. Rodar ANTES de subir a API.
  Entidades adicionadas manualmente (Models/NaoConformidade*.cs + Data/AppDbContext.NaoConformidade.cs,
  parte NAO scaffoldada do contexto) - reaplicar apos re-scaffold se necessario.
  As permissoes naoconformidades.read/create/update/delete sao semeadas no start da API (Auth/DbSeed.cs).
*/

IF OBJECT_ID('dbo.NAO_CONFORMIDADES', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.NAO_CONFORMIDADES (
        ID_NAO_CONFORMIDADE          INT IDENTITY(1,1) NOT NULL,
        PRAZO                        DATE          NULL,
        ORIGEM                       VARCHAR(40)   NOT NULL,
        TIPO_DESTINATARIO            CHAR(1)       NOT NULL,   -- C = cliente, F = fornecedor
        ID_DESTINATARIO              INT           NULL,       -- CLIENTES.ID_CLIENTE ou FORNECEDORES.ID_FORNECEDOR
        ID_LOTE                      INT           NULL,
        QTD                          DECIMAL(18,4) NULL,
        NF                           BIGINT        NULL,
        TIPO_ACAO                    VARCHAR(30)   NULL,       -- N. C REAL / N. C POTENCIAL / MELHORIA / CLIENTE
        CLASSE                       VARCHAR(10)   NULL,       -- MAIOR / MENOR
        RECORRENCIA                  BIT           NOT NULL CONSTRAINT DF_NC_RECORRENCIA DEFAULT 0,
        NUM_OCORRENCIA_ANTERIOR      VARCHAR(30)   NULL,
        DESCRICAO                    VARCHAR(MAX)  NULL,
        PARECER                      VARCHAR(20)   NULL,       -- AUTORIZADO / RECUSADO (parecer do cliente)
        QTD_PARECER                  DECIMAL(18,4) NULL,
        AUTORIZADO_POR               VARCHAR(100)  NULL,
        DT_AUTORIZACAO               DATE          NULL,
        CONTENCAO                    VARCHAR(MAX)  NULL,
        MAO_OBRA                     VARCHAR(500)  NULL,
        MAQUINA                      VARCHAR(500)  NULL,
        METODO                       VARCHAR(500)  NULL,
        MEIO_AMBIENTE                VARCHAR(500)  NULL,
        MEDICAO                      VARCHAR(500)  NULL,
        MATERIAIS                    VARCHAR(500)  NULL,
        ANALISE_EFICACIA             VARCHAR(MAX)  NULL,
        DATA_VERIFICACAO_EFICACIA    DATE          NULL,
        STATUS                       VARCHAR(20)   NOT NULL CONSTRAINT DF_NC_STATUS DEFAULT 'ABERTA',  -- ABERTA / ENCERRADA
        SETOR_PREENCHIMENTO          VARCHAR(60)   NULL,
        ID_USUARIO_CADASTRO          INT           NULL,
        DATA_CADASTRO                DATETIME      NOT NULL CONSTRAINT DF_NC_DATA_CADASTRO DEFAULT GETDATE(),
        ID_USUARIO_ALTERACAO         INT           NULL,
        DATA_ALTERACAO               DATETIME      NULL,
        CONSTRAINT PK_NAO_CONFORMIDADES PRIMARY KEY (ID_NAO_CONFORMIDADE)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_NAO_CONFORMIDADES_PRAZO' AND object_id = OBJECT_ID('dbo.NAO_CONFORMIDADES'))
    CREATE INDEX IX_NAO_CONFORMIDADES_PRAZO ON dbo.NAO_CONFORMIDADES (PRAZO);
GO

IF OBJECT_ID('dbo.NAO_CONFORMIDADES_ACOES', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.NAO_CONFORMIDADES_ACOES (
        ID_ACAO              INT IDENTITY(1,1) NOT NULL,
        ID_NAO_CONFORMIDADE  INT           NOT NULL,
        O_QUE                VARCHAR(500)  NOT NULL,
        COMO                 VARCHAR(500)  NULL,
        QUEM                 VARCHAR(100)  NULL,
        QUANDO               VARCHAR(60)   NULL,
        CONSTRAINT PK_NAO_CONFORMIDADES_ACOES PRIMARY KEY (ID_ACAO),
        CONSTRAINT FK_NC_ACOES_NC FOREIGN KEY (ID_NAO_CONFORMIDADE)
            REFERENCES dbo.NAO_CONFORMIDADES (ID_NAO_CONFORMIDADE) ON DELETE CASCADE
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_NC_ACOES_NC' AND object_id = OBJECT_ID('dbo.NAO_CONFORMIDADES_ACOES'))
    CREATE INDEX IX_NC_ACOES_NC ON dbo.NAO_CONFORMIDADES_ACOES (ID_NAO_CONFORMIDADE);
GO
