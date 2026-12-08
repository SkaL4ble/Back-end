-- MIGRAÇÃO 2026-12-08_02 — Restaura a regra 1:1 de UsuarioEmailGit
--
-- Motivo: o modelo EF trata Usuario -> UsuarioEmailGit como 1:1, mas o banco
-- pode estar sem a UNIQUE(UsuarioId) prevista no DDL. Com mais de um e-mail
-- git por usuário, o Include 1:1 gera um JOIN com várias linhas e o mesmo
-- usuário aparece duplicado nas listagens.
--
-- Passos:
--   1) Remove e-mails git extras de cada usuário, mantendo o que coincide com
--      Usuario.EmailGitPrincipal (ou o de menor UsuarioEmailGitId).
--   2) Recria a constraint UQ_UsuarioEmailGit_Usuario (UNIQUE em UsuarioId).
--
-- Idempotente: rodar novamente não altera nada.

SET XACT_ABORT ON;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes i
    JOIN sys.index_columns ic
      ON ic.object_id = i.object_id AND ic.index_id = i.index_id
    JOIN sys.columns c
      ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE i.object_id = OBJECT_ID('dbo.UsuarioEmailGit')
      AND i.is_unique = 1
      AND c.name = 'UsuarioId'
      AND (SELECT COUNT(*) FROM sys.index_columns ic2
           WHERE ic2.object_id = ic.object_id AND ic2.index_id = i.index_id) = 1)
BEGIN
    BEGIN TRAN;

    ;WITH ranqueado AS (
        SELECT e.UsuarioEmailGitId,
               ROW_NUMBER() OVER (
                   PARTITION BY e.UsuarioId
                   ORDER BY CASE WHEN e.EmailGit = u.EmailGitPrincipal THEN 0 ELSE 1 END,
                            e.UsuarioEmailGitId
               ) AS r
        FROM dbo.UsuarioEmailGit e
        INNER JOIN dbo.Usuario u ON u.UsuarioId = e.UsuarioId
    )
    DELETE e
    FROM dbo.UsuarioEmailGit e
    INNER JOIN ranqueado r ON r.UsuarioEmailGitId = e.UsuarioEmailGitId
    WHERE r.r > 1;

    COMMIT;

    ALTER TABLE dbo.UsuarioEmailGit
        ADD CONSTRAINT UQ_UsuarioEmailGit_Usuario UNIQUE (UsuarioId);
END
GO
