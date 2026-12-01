/*
  Estados de CONSUMOLOTE.NOTAFISCAL (compativel com o Delphi legado):
    1234567890 = LIBERADO (vendedor liberou lotes; aguardando separacao)
    0          = SEPARADO (expedicao separou as etiquetas; pronto para faturar)
    > 0 (outro) = numero da NF (faturado)
  O web antigo usava -1 como "liberado" e baixava a etiqueta ja na liberacao.
  Este script migra o estado antigo: devolve o saldo das etiquetas (a baixa agora ocorre
  na Separacao) e marca os consumos como LIBERADO. Idempotente.
*/
SET XACT_ABORT ON;
BEGIN TRAN;

IF OBJECT_ID(N'dbo.CONSUMOLOTE_ETIQUETA', N'U') IS NOT NULL
BEGIN
    -- devolve a quantidade das etiquetas baixadas pela liberacao antiga (so onde a etiqueta ainda existe)
    UPDATE a
       SET a.QTD = a.QTD + x.Q
      FROM dbo.ALOCACAO_MATERIAL a
      JOIN (SELECT ce.ID_LOTE, ce.ETQ, SUM(ce.QUANTIDADE) AS Q
              FROM dbo.CONSUMOLOTE_ETIQUETA ce
              JOIN dbo.CONSUMOLOTE c ON c.ID_CONSUMOLOTE = ce.ID_CONSUMOLOTE
             WHERE c.NOTAFISCAL = -1
             GROUP BY ce.ID_LOTE, ce.ETQ) x
        ON x.ID_LOTE = a.ID_LOTE AND x.ETQ = a.ETQ;

    DELETE ce
      FROM dbo.CONSUMOLOTE_ETIQUETA ce
      JOIN dbo.CONSUMOLOTE c ON c.ID_CONSUMOLOTE = ce.ID_CONSUMOLOTE
     WHERE c.NOTAFISCAL = -1
       AND EXISTS (SELECT 1 FROM dbo.ALOCACAO_MATERIAL a WHERE a.ID_LOTE = ce.ID_LOTE AND a.ETQ = ce.ETQ);
END

-- migra o estado antigo do web (-1) para LIBERADO
UPDATE dbo.CONSUMOLOTE SET NOTAFISCAL = 1234567890 WHERE NOTAFISCAL = -1;

COMMIT;
GO
