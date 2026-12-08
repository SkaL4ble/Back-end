-- =============================================================================
-- MIGRAÇÃO 2026-12-08_01 — Sincroniza Usuario/UsuarioEmailGit com o modelo EF
--
-- Banco de origem estava 3 colunas atrás do DDL.sql:
--   * dbo.Usuario.NomeUsuarioGit
--   * dbo.Usuario.EmailGitPrincipal
--   * dbo.UsuarioEmailGit.NomeGit
--
-- Somente aditivo: adiciona colunas, faz backfill e cria os índices únicos
-- já previstos no DDL.sql. Idempotente (pode ser executada mais de uma vez).
-- =============================================================================
USE SkaL4ble;
GO

-- -----------------------------------------------------------------------------
-- 1) Usuario.NomeUsuarioGit (VARCHAR(20), NOT NULL, UNIQUE)
--    Backfill: local-part do email Git principal (ou nome do usuário),
--    desduplicado com sufixo do UsuarioId quando necessário.
-- -----------------------------------------------------------------------------
IF COL_LENGTH('dbo.Usuario', 'NomeUsuarioGit') IS NULL
    ALTER TABLE dbo.Usuario ADD NomeUsuarioGit VARCHAR(20) NULL;
GO

;WITH base AS (
    SELECT
        u.UsuarioId,
        LOWER(LEFT(COALESCE(
            (SELECT TOP 1
                    CASE WHEN CHARINDEX('@', e.EmailGit) > 1
                         THEN LEFT(e.EmailGit, CHARINDEX('@', e.EmailGit) - 1)
                         ELSE e.EmailGit END
             FROM dbo.UsuarioEmailGit e
             WHERE e.UsuarioId = u.UsuarioId),
            REPLACE(u.NomeUsuario, ' ', '.')), 20)) AS b
    FROM dbo.Usuario u
    WHERE u.NomeUsuarioGit IS NULL
), rn AS (
    SELECT UsuarioId, b,
           ROW_NUMBER() OVER (PARTITION BY b ORDER BY UsuarioId) AS r
    FROM base
)
UPDATE u
SET u.NomeUsuarioGit = CASE
        WHEN r.r = 1 THEN r.b
        ELSE LEFT(r.b, 13) + '.' + RIGHT(CONVERT(VARCHAR(36), r.UsuarioId), 6)
    END
FROM dbo.Usuario u
INNER JOIN rn r ON r.UsuarioId = u.UsuarioId;
GO

ALTER TABLE dbo.Usuario ALTER COLUMN NomeUsuarioGit VARCHAR(20) NOT NULL;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.key_constraints
    WHERE name = 'UQ_Usuario_NomeUsuarioGit'
      AND parent_object_id = OBJECT_ID('dbo.Usuario'))
    ALTER TABLE dbo.Usuario
        ADD CONSTRAINT UQ_Usuario_NomeUsuarioGit UNIQUE (NomeUsuarioGit);
GO

-- -----------------------------------------------------------------------------
-- 2) Usuario.EmailGitPrincipal (VARCHAR(100), NOT NULL, UNIQUE)
--    Backfill: primeiro EmailGit de UsuarioEmailGit; fallback EmailPessoal.
-- -----------------------------------------------------------------------------
IF COL_LENGTH('dbo.Usuario', 'EmailGitPrincipal') IS NULL
    ALTER TABLE dbo.Usuario ADD EmailGitPrincipal VARCHAR(100) NULL;
GO

UPDATE u
SET u.EmailGitPrincipal = COALESCE(
        (SELECT TOP 1 e.EmailGit
         FROM dbo.UsuarioEmailGit e
         WHERE e.UsuarioId = u.UsuarioId),
        u.EmailPessoal)
FROM dbo.Usuario u
WHERE u.EmailGitPrincipal IS NULL;
GO

ALTER TABLE dbo.Usuario ALTER COLUMN EmailGitPrincipal VARCHAR(100) NOT NULL;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.key_constraints
    WHERE name = 'UQ_Usuario_EmailGitPrincipal'
      AND parent_object_id = OBJECT_ID('dbo.Usuario'))
    ALTER TABLE dbo.Usuario
        ADD CONSTRAINT UQ_Usuario_EmailGitPrincipal UNIQUE (EmailGitPrincipal);
GO

-- -----------------------------------------------------------------------------
-- 3) UsuarioEmailGit.NomeGit (VARCHAR(50), NOT NULL, UNIQUE)
--    Backfill: local-part do EmailGit, desduplicado com sufixo do UsuarioId.
-- -----------------------------------------------------------------------------
IF COL_LENGTH('dbo.UsuarioEmailGit', 'NomeGit') IS NULL
    ALTER TABLE dbo.UsuarioEmailGit ADD NomeGit VARCHAR(50) NULL;
GO

;WITH base AS (
    SELECT
        e.UsuarioEmailGitId,
        e.UsuarioId,
        LOWER(LEFT(
            CASE WHEN CHARINDEX('@', e.EmailGit) > 1
                 THEN LEFT(e.EmailGit, CHARINDEX('@', e.EmailGit) - 1)
                 ELSE e.EmailGit END, 50)) AS b
    FROM dbo.UsuarioEmailGit e
    WHERE e.NomeGit IS NULL
), rn AS (
    SELECT UsuarioEmailGitId, UsuarioId, b,
           ROW_NUMBER() OVER (PARTITION BY b ORDER BY UsuarioEmailGitId) AS r
    FROM base
)
UPDATE e
SET e.NomeGit = CASE
        WHEN r.r = 1 THEN r.b
        ELSE LEFT(r.b, 43) + '.' + RIGHT(CONVERT(VARCHAR(36), r.UsuarioId), 6)
    END
FROM dbo.UsuarioEmailGit e
INNER JOIN rn r ON r.UsuarioEmailGitId = e.UsuarioEmailGitId;
GO

ALTER TABLE dbo.UsuarioEmailGit ALTER COLUMN NomeGit VARCHAR(50) NOT NULL;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.key_constraints
    WHERE name = 'UQ_UsuarioEmailGit_Nome'
      AND parent_object_id = OBJECT_ID('dbo.UsuarioEmailGit'))
    ALTER TABLE dbo.UsuarioEmailGit
        ADD CONSTRAINT UQ_UsuarioEmailGit_Nome UNIQUE (NomeGit);
GO
