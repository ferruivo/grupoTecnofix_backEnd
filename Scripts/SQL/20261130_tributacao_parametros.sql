/*
  Motor de tributacao (Simples / Lucro Presumido / Lucro Real). Idempotente.
  Cria: TRIBUTACAO_EXCECAO_PRODUTO, TRIBUTACAO_MVA, TRIBUTACAO_CLIENTE_ST.
  NOTA: a tabela TRIBUTACAO_PARAMETROS foi SUBSTITUIDA (removida por 20261130_tributacao_remove_parametros.sql).
  A configuracao vem de EMPRESA.REGIME ('S' Simples, 'P' Presumido, 'R' Real; 'N' legado = Presumido) e
  EMPRESA.ALIQUOTA_REC_ICMS (credito do Simples); as aliquotas padrao ficam no codigo (TributacaoDefaults.cs).
  Este script NAO recria TRIBUTACAO_PARAMETROS.
*/

IF OBJECT_ID('dbo.TRIBUTACAO_EXCECAO_PRODUTO', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.TRIBUTACAO_EXCECAO_PRODUTO (
        ID_TRIBUTACAO_EXCECAO_PRODUTO INT IDENTITY(1,1) NOT NULL,
        CODIGO_PRODUTO                VARCHAR(40) NOT NULL,
        CST_PIS                       VARCHAR(3) NOT NULL,
        CST_COFINS                    VARCHAR(3) NOT NULL,
        OBSERVACAO                    VARCHAR(200) NULL,
        ATIVO                         BIT NOT NULL CONSTRAINT DF_TRIB_EXC_ATIVO DEFAULT 1,
        CONSTRAINT PK_TRIBUTACAO_EXCECAO_PRODUTO PRIMARY KEY (ID_TRIBUTACAO_EXCECAO_PRODUTO)
    );
    CREATE UNIQUE INDEX UX_TRIBUTACAO_EXCECAO_PRODUTO_CODIGO ON dbo.TRIBUTACAO_EXCECAO_PRODUTO (CODIGO_PRODUTO);
END
GO

-- Seed: codigos hardcoded no Delphi (UComunicaSefaz.pas): PIS/COFINS CST 09, base/aliquota 0.
INSERT INTO dbo.TRIBUTACAO_EXCECAO_PRODUTO (CODIGO_PRODUTO, CST_PIS, CST_COFINS, OBSERVACAO, ATIVO)
SELECT v.Codigo, '09', '09', 'Legado Delphi: PIS/COFINS CST 09 (base e aliquota zero)', 1
  FROM (VALUES ('00.701.022.34.20'), ('00.701.024.03.20'), ('00.701.025.34.20'),
               ('00.701.043.34.20'), ('00.913.012.50.94')) v(Codigo)
 WHERE NOT EXISTS (SELECT 1 FROM dbo.TRIBUTACAO_EXCECAO_PRODUTO x WHERE x.CODIGO_PRODUTO = v.Codigo);
GO

-- MVA / ICMS-ST (equivalente ao ZqryMVA do legado: mva, icms_int, icms). Nao havia tabela equivalente no modelo web.
IF OBJECT_ID('dbo.TRIBUTACAO_MVA', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.TRIBUTACAO_MVA (
        ID_TRIBUTACAO_MVA    INT IDENTITY(1,1) NOT NULL,
        UF                   CHAR(2) NOT NULL,
        NCM                  VARCHAR(10) NOT NULL,
        MVA                  DECIMAL(9,4) NOT NULL,
        ICMS_INTERNO         DECIMAL(9,4) NOT NULL,
        ICMS_INTERESTADUAL   DECIMAL(9,4) NOT NULL,
        ATIVO                BIT NOT NULL CONSTRAINT DF_TRIB_MVA_ATIVO DEFAULT 1,
        CONSTRAINT PK_TRIBUTACAO_MVA PRIMARY KEY (ID_TRIBUTACAO_MVA)
    );
    CREATE UNIQUE INDEX UX_TRIBUTACAO_MVA_UF_NCM ON dbo.TRIBUTACAO_MVA (UF, NCM);
END
GO

-- Clientes sujeitos a ICMS-ST (flag 'st' do legado; a tabela CLIENTES do web nao tem o campo).
IF OBJECT_ID('dbo.TRIBUTACAO_CLIENTE_ST', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.TRIBUTACAO_CLIENTE_ST (
        ID_CLIENTE  INT NOT NULL,
        ATIVO       BIT NOT NULL CONSTRAINT DF_TRIB_CLI_ST_ATIVO DEFAULT 1,
        CONSTRAINT PK_TRIBUTACAO_CLIENTE_ST PRIMARY KEY (ID_CLIENTE)
    );
END
GO
