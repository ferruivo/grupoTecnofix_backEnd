/*
  Regime normal a partir de 2027: alíquotas de IBS/CBS por ano de emissão (pIBSUF, pIBSMun, pCBS).
  2026 (ano de teste: 0,1% / 0% / 0,9%) fica no código. 2027-2028: IBS 0,05% UF + 0,05% Municipal (LC 214 art. 344);
  CBS = alíquota de referência do ano, a publicar (NÃO há seed: sem o ano cadastrado a emissão no regime normal é
  bloqueada). Cadastrar via PUT /api/tributacao/ibscbs-aliquotas. Idempotente.
  Entidade NAO scaffoldada (Models/TributacaoEntidades.cs).
*/

IF OBJECT_ID('dbo.TRIBUTACAO_IBSCBS_ALIQUOTA', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.TRIBUTACAO_IBSCBS_ALIQUOTA (
        ANO               INT          NOT NULL,
        ALIQUOTA_IBS_UF   DECIMAL(9,4) NOT NULL,
        ALIQUOTA_IBS_MUN  DECIMAL(9,4) NOT NULL,
        ALIQUOTA_CBS      DECIMAL(9,4) NOT NULL,
        CONSTRAINT PK_TRIBUTACAO_IBSCBS_ALIQUOTA PRIMARY KEY (ANO),
        CONSTRAINT CK_TRIB_IBSCBS_ANO CHECK (ANO >= 2027)
    );
END
GO
