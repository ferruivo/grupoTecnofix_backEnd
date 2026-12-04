/*
  MODELO (nao executar como esta): carga do SEGMENTO dos clientes a partir do legado (MySQL).
  Rodar DEPOIS de 20261204_clientes_segmento.sql.

  Passos:
   1) No MySQL legado (base Fixadores/Tecnofix), exporte para CSV (cabecalho: idclientes;segmento):
        SELECT idclientes, segmento FROM clientes WHERE segmento IS NOT NULL AND segmento <> '';
   2) No SQL Server, crie a tabela temporaria e importe o CSV (SSMS: Tasks > Import Flat File,
      ou BULK INSERT) em dbo.TMP_CLIENTES_SEGMENTO.
   3) Confira o mapeamento de ids (ID_CLIENTE do novo banco precisa corresponder a idclientes do legado;
      se a migracao reaproveitou os ids, o JOIN abaixo funciona; senao, case por CNPJ/CPF).
   4) Rode o UPDATE abaixo e, por fim, valide.
*/

/*
IF OBJECT_ID('dbo.TMP_CLIENTES_SEGMENTO') IS NOT NULL DROP TABLE dbo.TMP_CLIENTES_SEGMENTO;
CREATE TABLE dbo.TMP_CLIENTES_SEGMENTO (idclientes INT NOT NULL, segmento VARCHAR(50) NULL);
-- (importar o CSV aqui)

UPDATE c
   SET c.SEGMENTO = UPPER(LTRIM(RTRIM(t.segmento)))
  FROM dbo.CLIENTES c
  JOIN dbo.TMP_CLIENTES_SEGMENTO t ON t.idclientes = c.ID_CLIENTE
 WHERE UPPER(LTRIM(RTRIM(t.segmento))) IN
       ('AGRICOLA','AUTOMOTIVO','COLAS','ELETOELETRONICOS','ELETRODOMESTICOS','MECANICA','SIDERURGIA');

-- Valores fora da lista (nao carregados) para tratar manualmente:
SELECT t.idclientes, t.segmento FROM dbo.TMP_CLIENTES_SEGMENTO t
 WHERE UPPER(LTRIM(RTRIM(t.segmento))) NOT IN
       ('AGRICOLA','AUTOMOTIVO','COLAS','ELETOELETRONICOS','ELETRODOMESTICOS','MECANICA','SIDERURGIA');

DROP TABLE dbo.TMP_CLIENTES_SEGMENTO;
*/
