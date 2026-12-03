/*
  Comércio exterior na NF-e (exportação CFOP 7xxx e importação CFOP 3xxx). Idempotente.
  Entidades NAO scaffoldadas (Models/NotaFiscalComercioExterior.cs, Models/NotaFiscalItemImportacao.cs).

  NotaFiscalComercioExterior (1 por nota): país do estrangeiro (código BACEN), ID estrangeiro, local de embarque
  da exportação (grupo exporta) e dados da DI da importação (grupo DI).
  NotaFiscalItemImportacao (1 por item): valores da planilha do despachante (mesmas colunas do leitor legado
  "Leitor planilha importacao"), usados sem recálculo na emissão.
*/

IF OBJECT_ID('dbo.NotaFiscalComercioExterior', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.NotaFiscalComercioExterior (
        IdNotaFiscal      BIGINT       NOT NULL,
        CodigoPais        VARCHAR(4)   NULL,
        NomePais          VARCHAR(60)  NULL,
        IdEstrangeiro     VARCHAR(20)  NULL,
        UfEmbarque        CHAR(2)      NULL,
        LocalEmbarque     VARCHAR(60)  NULL,
        LocalDespacho     VARCHAR(60)  NULL,
        DataDi            DATE         NULL,
        LocalDesembaraco  VARCHAR(60)  NULL,
        UfDesembaraco     CHAR(2)      NULL,
        DataDesembaraco   DATE         NULL,
        ViaTransporte     INT          NULL,
        Intermediacao     INT          NULL,
        CnpjAdquirente    VARCHAR(14)  NULL,
        UfAdquirente      CHAR(2)      NULL,
        CONSTRAINT PK_NotaFiscalComercioExterior PRIMARY KEY (IdNotaFiscal),
        CONSTRAINT FK_NotaFiscalComercioExterior_NotaFiscal FOREIGN KEY (IdNotaFiscal)
            REFERENCES dbo.NotaFiscal (IdNotaFiscal) ON DELETE CASCADE
    );
END
GO

IF OBJECT_ID('dbo.NotaFiscalItemImportacao', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.NotaFiscalItemImportacao (
        IdNotaFiscalItem   BIGINT        NOT NULL,
        NumeroDi           VARCHAR(15)   NOT NULL,
        Adicao             INT           NOT NULL,
        SequencialAdicao   INT           NOT NULL,
        CodigoFabricante   VARCHAR(60)   NOT NULL,
        PesoBruto          DECIMAL(16,4) NOT NULL,
        PesoLiquido        DECIMAL(16,4) NOT NULL,
        Vmle               DECIMAL(16,2) NOT NULL,
        Frete              DECIMAL(16,2) NOT NULL,
        Seguro             DECIMAL(16,2) NOT NULL,
        ValorAduaneiro     DECIMAL(16,2) NOT NULL,
        PercentualIi       DECIMAL(9,4)  NOT NULL,
        ValorIi            DECIMAL(16,2) NOT NULL,
        BaseIpi            DECIMAL(16,2) NOT NULL,
        PercentualIpi      DECIMAL(9,4)  NOT NULL,
        ValorIpi           DECIMAL(16,2) NOT NULL,
        BasePisCofins      DECIMAL(16,2) NOT NULL,
        PercentualPis      DECIMAL(9,4)  NOT NULL,
        ValorPis           DECIMAL(16,2) NOT NULL,
        PercentualCofins   DECIMAL(9,4)  NOT NULL,
        ValorCofins        DECIMAL(16,2) NOT NULL,
        TaxaSiscomex       DECIMAL(16,2) NOT NULL,
        Afrmm              DECIMAL(16,2) NOT NULL,
        BaseIcms           DECIMAL(16,2) NOT NULL,
        PercentualIcms     DECIMAL(9,4)  NOT NULL,
        ValorIcms          DECIMAL(16,2) NOT NULL,
        CONSTRAINT PK_NotaFiscalItemImportacao PRIMARY KEY (IdNotaFiscalItem),
        CONSTRAINT FK_NotaFiscalItemImportacao_NotaFiscalItem FOREIGN KEY (IdNotaFiscalItem)
            REFERENCES dbo.NotaFiscalItem (IdNotaFiscalItem) ON DELETE CASCADE
    );
END
GO
