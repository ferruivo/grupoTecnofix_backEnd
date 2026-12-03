/*
  DIFAL (EC 87/2015, LC 190/2022): parametros por UF de destino para a venda interestadual a consumidor final
  nao contribuinte do ICMS. Idempotente. Entidade NAO scaffoldada (Models/TributacaoEntidades.cs).

  ALIQUOTA_INTERNA : aliquota interna da UF de destino (sem FCP), em %.
  ALIQUOTA_FCP     : adicional do Fundo de Combate a Pobreza da UF de destino, em % (0 se nao houver).
  BASE_DUPLA       : 1 = UF adota base dupla ("por dentro"); 0 = base unica.

  SEM SEED de proposito: as aliquotas mudam por lei estadual. Cadastre via PUT /api/tributacao/difal-uf
  (conferir com o contador). Sem cadastro da UF, a emissao interestadual para nao contribuinte e bloqueada.
*/

IF OBJECT_ID('dbo.TRIBUTACAO_DIFAL_UF', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.TRIBUTACAO_DIFAL_UF (
        UF                CHAR(2)      NOT NULL,
        ALIQUOTA_INTERNA  DECIMAL(9,4) NOT NULL,
        ALIQUOTA_FCP      DECIMAL(9,4) NOT NULL CONSTRAINT DF_TRIB_DIFAL_FCP DEFAULT 0,
        BASE_DUPLA        BIT          NOT NULL CONSTRAINT DF_TRIB_DIFAL_BASE_DUPLA DEFAULT 0,
        ATIVO             BIT          NOT NULL CONSTRAINT DF_TRIB_DIFAL_ATIVO DEFAULT 1,
        CONSTRAINT PK_TRIBUTACAO_DIFAL_UF PRIMARY KEY (UF)
    );
END
GO
