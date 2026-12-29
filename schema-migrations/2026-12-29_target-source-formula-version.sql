-- ============================================================
-- Obiettivo collegato alla scheda e carboidrati a quota residua
-- Piano: .ai/plans/2026-12-29-obiettivi-macro-profilo (Fase 1)
-- Data: 2026-12-29
--
-- NutritionalTargets.Source       = origine dell'obiettivo: 'Manual' (inserito a mano) o 'Card' (copiato dalla scheda).
-- NutritionalTargets.SourceCardId = scheda da cui è stato copiato l'obiettivo, NULL se manuale.
--   FK in NO ACTION: SET NULL darebbe errore 1785 (più percorsi di cascata verso AspNetUsers);
--   le schede non si cancellano singolarmente e la cancellazione dell'utente elimina in cascata
--   sia le schede sia l'obiettivo nello stesso statement.
-- SciaudoneCards.CarbsResidualG   = carboidrati a quota residua (kcal - 4P - 9F) / 4; NULL sulle schede storiche.
-- SciaudoneCards.FormulaVersion   = 1 schede storiche (solo formula 990), 2 con quota residua.
-- Idempotente.
-- ============================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;

IF COL_LENGTH('NutritionalTargets', 'Source') IS NULL
    ALTER TABLE NutritionalTargets ADD Source NVARCHAR(10) NOT NULL
        CONSTRAINT DF_NutritionalTargets_Source DEFAULT ('Manual');
GO

IF COL_LENGTH('NutritionalTargets', 'SourceCardId') IS NULL
    ALTER TABLE NutritionalTargets ADD SourceCardId UNIQUEIDENTIFIER NULL;
GO

IF OBJECT_ID('FK_NutritionalTargets_SourceCard', 'F') IS NULL
    ALTER TABLE NutritionalTargets ADD CONSTRAINT FK_NutritionalTargets_SourceCard
        FOREIGN KEY (SourceCardId) REFERENCES SciaudoneCards (Id);
GO

IF COL_LENGTH('SciaudoneCards', 'CarbsResidualG') IS NULL
    ALTER TABLE SciaudoneCards ADD CarbsResidualG DECIMAL(6, 1) NULL;
GO

IF COL_LENGTH('SciaudoneCards', 'FormulaVersion') IS NULL
    ALTER TABLE SciaudoneCards ADD FormulaVersion INT NOT NULL
        CONSTRAINT DF_SciaudoneCards_FormulaVersion DEFAULT (1);
GO

-- DOWN:
-- ALTER TABLE NutritionalTargets DROP CONSTRAINT FK_NutritionalTargets_SourceCard;
-- ALTER TABLE NutritionalTargets DROP COLUMN SourceCardId;
-- ALTER TABLE NutritionalTargets DROP CONSTRAINT DF_NutritionalTargets_Source;
-- ALTER TABLE NutritionalTargets DROP COLUMN Source;
-- ALTER TABLE SciaudoneCards DROP CONSTRAINT DF_SciaudoneCards_FormulaVersion;
-- ALTER TABLE SciaudoneCards DROP COLUMN FormulaVersion;
-- ALTER TABLE SciaudoneCards DROP COLUMN CarbsResidualG;
