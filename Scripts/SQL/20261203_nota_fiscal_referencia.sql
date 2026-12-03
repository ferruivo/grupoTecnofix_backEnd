/*
  Documentos referenciados da NF-e (grupo ide/NFref, refNFe): chave de acesso (44) da NF-e de origem.
  Obrigatório na devolução (finNFe 4), complementar (2) e ajuste (3); opcional no retorno (ex.: 5916).
  Idempotente. Entidade NAO scaffoldada (Models/NotaFiscalReferencia.cs).
*/

IF OBJECT_ID('dbo.NotaFiscalReferencia', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.NotaFiscalReferencia (
        IdNotaFiscalReferencia BIGINT IDENTITY(1,1) NOT NULL,
        IdNotaFiscal           BIGINT      NOT NULL,
        ChaveAcesso            VARCHAR(44) NOT NULL,
        CONSTRAINT PK_NotaFiscalReferencia PRIMARY KEY (IdNotaFiscalReferencia),
        CONSTRAINT FK_NotaFiscalReferencia_NotaFiscal FOREIGN KEY (IdNotaFiscal)
            REFERENCES dbo.NotaFiscal (IdNotaFiscal) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX UX_NotaFiscalReferencia_Nota_Chave ON dbo.NotaFiscalReferencia (IdNotaFiscal, ChaveAcesso);
END
GO
