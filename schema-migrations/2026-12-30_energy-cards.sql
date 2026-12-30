-- ============================================================
-- Scheda energetica (Mifflin-St Jeor x attività - deficit)
-- Piano: .ai/plans/2026-12-30-scheda-energetica-progressi (Fase 4)
-- Data: 2026-12-30
--
-- Ogni riga congela dati di partenza e risultati. Nessun UNIQUE su ProfileEntryId: cambiare ritmo
-- ricalcola la stessa misurazione. UserId in NO ACTION: la cancellazione dell'utente passa da
-- UserProfileEntries (errore 1785 con due percorsi di cascata).
-- NutritionalTargets.SourceEnergyCardId = scheda energetica da cui è stato copiato l'obiettivo.
-- Idempotente.
-- ============================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;

IF OBJECT_ID('EnergyCards', 'U') IS NULL
CREATE TABLE EnergyCards (
    Id             UNIQUEIDENTIFIER NOT NULL,
    UserId         UNIQUEIDENTIFIER NOT NULL,
    ProfileEntryId UNIQUEIDENTIFIER NOT NULL,
    WeightKg       NUMERIC(5, 2) NOT NULL,
    IdealWeightKg  NUMERIC(5, 2) NOT NULL,
    HeightCm       NUMERIC(5, 2) NOT NULL,
    Sex            NVARCHAR(1)   NOT NULL,
    AgeYears       INT           NOT NULL,
    ActivityCode   NVARCHAR(20)  NOT NULL,
    ActivityFactor DECIMAL(4, 3) NOT NULL,
    Pace           NVARCHAR(10)  NOT NULL,
    DeficitPct     INT           NOT NULL,
    BmrKcal        DECIMAL(6, 1) NOT NULL,
    TdeeKcal       DECIMAL(6, 1) NOT NULL,
    Kcal           DECIMAL(6, 1) NOT NULL,
    CarbsG         DECIMAL(6, 1) NOT NULL,
    ProteinG       DECIMAL(6, 1) NOT NULL,
    FiberG         DECIMAL(6, 1) NOT NULL,
    FatG           DECIMAL(6, 1) NOT NULL,
    FormulaVersion INT           NOT NULL,
    ComputedAt     DATETIME2     NOT NULL,
    CONSTRAINT PK_EnergyCards PRIMARY KEY (Id),
    CONSTRAINT FK_EnergyCards_User FOREIGN KEY (UserId) REFERENCES AspNetUsers (Id),
    CONSTRAINT FK_EnergyCards_ProfileEntry FOREIGN KEY (ProfileEntryId) REFERENCES UserProfileEntries (Id) ON DELETE CASCADE,
    CONSTRAINT CK_EnergyCards_DeficitPct CHECK (DeficitPct BETWEEN 0 AND 25)
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_EnergyCards_UserId_ComputedAt' AND object_id = OBJECT_ID('EnergyCards'))
    CREATE INDEX IX_EnergyCards_UserId_ComputedAt ON EnergyCards (UserId, ComputedAt);
GO

IF COL_LENGTH('NutritionalTargets', 'SourceEnergyCardId') IS NULL
    ALTER TABLE NutritionalTargets ADD SourceEnergyCardId UNIQUEIDENTIFIER NULL;
GO

IF OBJECT_ID('FK_NutritionalTargets_SourceEnergyCard', 'F') IS NULL
    ALTER TABLE NutritionalTargets ADD CONSTRAINT FK_NutritionalTargets_SourceEnergyCard
        FOREIGN KEY (SourceEnergyCardId) REFERENCES EnergyCards (Id);
GO

-- DOWN:
-- ALTER TABLE NutritionalTargets DROP CONSTRAINT FK_NutritionalTargets_SourceEnergyCard;
-- ALTER TABLE NutritionalTargets DROP COLUMN SourceEnergyCardId;
-- DROP TABLE EnergyCards;
