SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

/* Permite o tipo CANCELAMENTO_FALHOU em PendenciaFinanceira. Idempotente. */
IF OBJECT_ID('dbo.PendenciaFinanceira', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.check_constraints
                   WHERE name = 'CK_PendenciaFinanceira_Tipo'
                     AND parent_object_id = OBJECT_ID('dbo.PendenciaFinanceira')
                     AND definition LIKE '%CANCELAMENTO_FALHOU%')
BEGIN
    IF EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE name = 'CK_PendenciaFinanceira_Tipo'
                 AND parent_object_id = OBJECT_ID('dbo.PendenciaFinanceira'))
        ALTER TABLE dbo.PendenciaFinanceira DROP CONSTRAINT CK_PendenciaFinanceira_Tipo;

    ALTER TABLE dbo.PendenciaFinanceira WITH CHECK
        ADD CONSTRAINT CK_PendenciaFinanceira_Tipo
        CHECK (Tipo IN ('GERACAO_FALHOU','CANCELADA_COM_BAIXA','CANCELAMENTO_FALHOU'));
END
GO
