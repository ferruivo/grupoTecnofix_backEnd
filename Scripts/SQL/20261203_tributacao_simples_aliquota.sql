/*
  Simples Nacional a partir de 2027 (NT 2026.005): alíquotas EFETIVAS de IBS (pIBSSN) e CBS (pCBSSN) por mês de
  emissão, vindas da apuração do Simples (RBT12/anexo/partilha) informada pelo contador. Idempotente.
  Entidade NAO scaffoldada (Models/TributacaoEntidades.cs). Sem seed: sem cadastro do mês, a emissão do Simples
  a partir de 2027 é bloqueada.
*/

IF OBJECT_ID('dbo.TRIBUTACAO_SIMPLES_ALIQUOTA', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.TRIBUTACAO_SIMPLES_ALIQUOTA (
        ANO           INT          NOT NULL,
        MES           INT          NOT NULL,
        ALIQUOTA_IBS  DECIMAL(9,4) NOT NULL,
        ALIQUOTA_CBS  DECIMAL(9,4) NOT NULL,
        CONSTRAINT PK_TRIBUTACAO_SIMPLES_ALIQUOTA PRIMARY KEY (ANO, MES),
        CONSTRAINT CK_TRIB_SIMPLES_MES CHECK (MES BETWEEN 1 AND 12)
    );
END
GO
