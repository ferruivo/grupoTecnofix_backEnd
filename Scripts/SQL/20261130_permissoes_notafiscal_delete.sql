/*
  Permissoes de Nota Fiscal (excluir nota nao transmitida e transmitir) + concessao ao perfil ADMIN_SISTEMA. Idempotente.
  (O mesmo e feito no startup por Auth/DbSeed.cs; use este script se preferir aplicar manualmente.)
*/
DECLARE @codigos TABLE (Codigo VARCHAR(80), Descricao VARCHAR(150));
INSERT INTO @codigos VALUES
 ('notafiscal.delete',   'Nota fiscal - excluir (nao transmitida)'),
 ('notafiscal.transmit', 'Nota fiscal - transmitir');

INSERT INTO dbo.PERMISSOES (CODIGO, DESCRICAO, ATIVO)
SELECT c.Codigo, c.Descricao, 1 FROM @codigos c
 WHERE NOT EXISTS (SELECT 1 FROM dbo.PERMISSOES p WHERE p.CODIGO = c.Codigo);

INSERT INTO dbo.PERFIS_PERMISSOES (ID_PERFIL, ID_PERMISSAO)
SELECT pf.ID_PERFIL, p.ID_PERMISSAO
  FROM dbo.PERFIS pf
  JOIN dbo.PERMISSOES p ON p.CODIGO IN (SELECT Codigo FROM @codigos)
 WHERE pf.NOME = 'ADMIN_SISTEMA'
   AND NOT EXISTS (SELECT 1 FROM dbo.PERFIS_PERMISSOES x WHERE x.ID_PERFIL = pf.ID_PERFIL AND x.ID_PERMISSAO = p.ID_PERMISSAO);
GO
