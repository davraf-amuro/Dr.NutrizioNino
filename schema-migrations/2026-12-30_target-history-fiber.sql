-- ============================================================
-- Storico dell'obiettivo giornaliero e fibre
-- Piano: .ai/plans/2026-12-30-scheda-energetica-progressi (Fase 1)
-- Data: 2026-12-30
--
-- NutritionalTargets.ValidFrom     = primo giorno (locale dell'utente) in cui vale l'obiettivo; una riga per cambio.
--   Le righe esistenti partono da 0001-01-01: i giorni passati restano confrontati con l'unico obiettivo noto.
--   Il DEFAULT lascia scrivere anche la versione dell'app precedente a questo script.
-- NutritionalTargets.FiberTarget   = fibre in grammi; recuperate dalla scheda di origine, NULL se manuale.
-- NutritionalTargets.IdealWeightKg = peso ideale al momento dell'obiettivo, base del range delle proteine.
-- UNIQUE (UserId, ValidFrom) sostituisce UNIQUE (UserId).
-- Idempotente.
-- ============================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;

IF COL_LENGTH('NutritionalTargets', 'ValidFrom') IS NULL
    ALTER TABLE NutritionalTargets ADD ValidFrom DATE NOT NULL
        CONSTRAINT DF_NutritionalTargets_ValidFrom DEFAULT ('0001-01-01');
GO

IF COL_LENGTH('NutritionalTargets', 'FiberTarget') IS NULL
    ALTER TABLE NutritionalTargets ADD FiberTarget DECIMAL(6, 1) NULL;
GO

IF COL_LENGTH('NutritionalTargets', 'IdealWeightKg') IS NULL
    ALTER TABLE NutritionalTargets ADD IdealWeightKg NUMERIC(5, 2) NULL;
GO

UPDATE t
SET FiberTarget   = COALESCE(t.FiberTarget, c.FiberG),
    IdealWeightKg = COALESCE(t.IdealWeightKg, c.IdealWeightKg)
FROM NutritionalTargets t
JOIN SciaudoneCards c ON c.Id = t.SourceCardId
WHERE t.FiberTarget IS NULL OR t.IdealWeightKg IS NULL;
GO

IF OBJECT_ID('UQ_NutritionalTargets_UserId_ValidFrom', 'UQ') IS NULL
    ALTER TABLE NutritionalTargets ADD CONSTRAINT UQ_NutritionalTargets_UserId_ValidFrom UNIQUE (UserId, ValidFrom);
GO

IF OBJECT_ID('UQ_NutritionalTargets_UserId', 'UQ') IS NOT NULL
    ALTER TABLE NutritionalTargets DROP CONSTRAINT UQ_NutritionalTargets_UserId;
GO

-- DOWN (con più righe per utente va prima scelto quale obiettivo tenere):
-- ALTER TABLE NutritionalTargets ADD CONSTRAINT UQ_NutritionalTargets_UserId UNIQUE (UserId);
-- ALTER TABLE NutritionalTargets DROP CONSTRAINT UQ_NutritionalTargets_UserId_ValidFrom;
-- ALTER TABLE NutritionalTargets DROP COLUMN IdealWeightKg;
-- ALTER TABLE NutritionalTargets DROP COLUMN FiberTarget;
-- ALTER TABLE NutritionalTargets DROP CONSTRAINT DF_NutritionalTargets_ValidFrom;
-- ALTER TABLE NutritionalTargets DROP COLUMN ValidFrom;
