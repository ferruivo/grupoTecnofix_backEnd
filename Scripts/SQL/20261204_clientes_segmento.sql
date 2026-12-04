/*
  Campo SEGMENTO no cadastro de clientes (legado: clientes.segmento, lista fixa:
  AGRICOLA, AUTOMOTIVO, COLAS, ELETOELETRONICOS, ELETRODOMESTICOS, MECANICA, SIDERURGIA).
  Usado pelo relatorio "Vendas por Segmento". Idempotente. Rodar ANTES de subir a API.
  Entidade scaffoldada editada manualmente (Models/Cliente.cs + AppDbContext) - reaplicar apos re-scaffold.
*/

IF COL_LENGTH('dbo.CLIENTES', 'SEGMENTO') IS NULL
    ALTER TABLE dbo.CLIENTES ADD SEGMENTO VARCHAR(50) NULL;
GO
