-- ============================================================
-- Misure casalinghe e diario con snapshot dei nutrienti
-- Piano: .ai/plans/2026-12-10-misure-ricette-diario (Fase 1)
-- Data: 2026-12-10
--
-- - PortionMeasures: misure per alimento o ricetta ("cucchiaio = 20 g"), nome unico per sorgente.
-- - FoodDiaryEntries: RecipeId, MeasureId, MeasureQuantity, MeasureLabel, NutrientsSnapshotAt.
-- - DiaryEntryNutrients: nutrienti fotografati alla registrazione (storico stabile).
-- - Backfill: snapshot delle voci con alimento, con la formula della vista precedente.
-- - vw_DiaryDailyTotals: somma gli snapshot (stesse colonne).
-- Idempotente: si può rieseguire.
-- ============================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;
GO

-- 1) PortionMeasures
IF OBJECT_ID('PortionMeasures', 'U') IS NULL
BEGIN
    CREATE TABLE PortionMeasures (
        Id           UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_PortionMeasures_Id DEFAULT NEWID(),
        FoodId       UNIQUEIDENTIFIER NULL,
        RecipeId     UNIQUEIDENTIFIER NULL,
        Name         NVARCHAR(50)     NOT NULL,
        Grams        DECIMAL(7, 2)    NOT NULL,
        DisplayOrder INT              NOT NULL CONSTRAINT DF_PortionMeasures_DisplayOrder DEFAULT 0,
        UpdatedAt    DATETIME2        NOT NULL CONSTRAINT DF_PortionMeasures_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_PortionMeasures PRIMARY KEY (Id),
        CONSTRAINT FK_PortionMeasures_Food   FOREIGN KEY (FoodId)   REFERENCES Foods(Id)   ON DELETE CASCADE,
        CONSTRAINT FK_PortionMeasures_Recipe FOREIGN KEY (RecipeId) REFERENCES Recipes(Id) ON DELETE CASCADE,
        CONSTRAINT CK_PortionMeasures_Grams  CHECK (Grams > 0),
        CONSTRAINT CK_PortionMeasures_Source CHECK ((FoodId IS NULL AND RecipeId IS NOT NULL) OR (FoodId IS NOT NULL AND RecipeId IS NULL))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_PortionMeasures_Food_Name' AND object_id = OBJECT_ID('PortionMeasures'))
    CREATE UNIQUE INDEX UX_PortionMeasures_Food_Name ON PortionMeasures (FoodId, Name) WHERE FoodId IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_PortionMeasures_Recipe_Name' AND object_id = OBJECT_ID('PortionMeasures'))
    CREATE UNIQUE INDEX UX_PortionMeasures_Recipe_Name ON PortionMeasures (RecipeId, Name) WHERE RecipeId IS NOT NULL;
GO

-- 2) FoodDiaryEntries: colonne nuove
IF COL_LENGTH('FoodDiaryEntries', 'RecipeId') IS NULL
    ALTER TABLE FoodDiaryEntries ADD RecipeId UNIQUEIDENTIFIER NULL;
IF COL_LENGTH('FoodDiaryEntries', 'MeasureId') IS NULL
    ALTER TABLE FoodDiaryEntries ADD MeasureId UNIQUEIDENTIFIER NULL;
IF COL_LENGTH('FoodDiaryEntries', 'MeasureQuantity') IS NULL
    ALTER TABLE FoodDiaryEntries ADD MeasureQuantity DECIMAL(6, 2) NULL;
IF COL_LENGTH('FoodDiaryEntries', 'MeasureLabel') IS NULL
    ALTER TABLE FoodDiaryEntries ADD MeasureLabel NVARCHAR(50) NULL;
IF COL_LENGTH('FoodDiaryEntries', 'NutrientsSnapshotAt') IS NULL
    ALTER TABLE FoodDiaryEntries ADD NutrientsSnapshotAt DATETIME2 NULL;
GO

-- 3) Vincoli (batch separato: le colonne devono già esistere)
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_FoodDiaryEntries_Recipe')
    ALTER TABLE FoodDiaryEntries ADD CONSTRAINT FK_FoodDiaryEntries_Recipe
        FOREIGN KEY (RecipeId) REFERENCES Recipes(Id) ON DELETE SET NULL;
-- MeasureId: FK senza ON DELETE SET NULL (SQL Server rifiuta i percorsi a cascata multipli
-- Foods -> PortionMeasures -> FoodDiaryEntries e Foods -> FoodDiaryEntries). Prima di cancellare una misura
-- il servizio azzera MeasureId delle voci che la usano (etichetta e quantità restano).
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_FoodDiaryEntries_Measure')
    ALTER TABLE FoodDiaryEntries ADD CONSTRAINT FK_FoodDiaryEntries_Measure
        FOREIGN KEY (MeasureId) REFERENCES PortionMeasures(Id);
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_FoodDiaryEntries_FoodOrRecipe')
    ALTER TABLE FoodDiaryEntries ADD CONSTRAINT CK_FoodDiaryEntries_FoodOrRecipe
        CHECK (NOT (FoodId IS NOT NULL AND RecipeId IS NOT NULL));
-- MeasureId può tornare NULL per cancellazione della misura: etichetta e quantità restano
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_FoodDiaryEntries_Measure')
    ALTER TABLE FoodDiaryEntries ADD CONSTRAINT CK_FoodDiaryEntries_Measure
        CHECK ((MeasureId IS NULL AND MeasureQuantity IS NULL) OR MeasureQuantity > 0);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_FoodDiaryEntries_RecipeId' AND object_id = OBJECT_ID('FoodDiaryEntries'))
    CREATE INDEX IX_FoodDiaryEntries_RecipeId ON FoodDiaryEntries (RecipeId) WHERE RecipeId IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_FoodDiaryEntries_MeasureId' AND object_id = OBJECT_ID('FoodDiaryEntries'))
    CREATE INDEX IX_FoodDiaryEntries_MeasureId ON FoodDiaryEntries (MeasureId) WHERE MeasureId IS NOT NULL;
GO

-- 4) DiaryEntryNutrients
IF OBJECT_ID('DiaryEntryNutrients', 'U') IS NULL
BEGIN
    CREATE TABLE DiaryEntryNutrients (
        EntryId    UNIQUEIDENTIFIER NOT NULL,
        NutrientId UNIQUEIDENTIFIER NOT NULL,
        Quantity   DECIMAL(12, 4)   NOT NULL,
        CONSTRAINT PK_DiaryEntryNutrients PRIMARY KEY (EntryId, NutrientId),
        CONSTRAINT FK_DiaryEntryNutrients_Entry    FOREIGN KEY (EntryId)    REFERENCES FoodDiaryEntries(Id) ON DELETE CASCADE,
        CONSTRAINT FK_DiaryEntryNutrients_Nutrient FOREIGN KEY (NutrientId) REFERENCES Nutrients(Id)
    );
END
GO

-- 5) Backfill (una transazione): snapshot delle voci con alimento, formula della vista precedente.
--    Le voci cancellate logicamente sono incluse; un diario vuoto non è un errore.
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

INSERT INTO DiaryEntryNutrients (EntryId, NutrientId, Quantity)
SELECT d.Id, fn.NutrientId, CAST(fn.Quantity * d.Grams / NULLIF(f.Quantity, 0) AS DECIMAL(12, 4))
FROM FoodDiaryEntries d
JOIN Foods f            ON f.Id = d.FoodId
JOIN Foods_Nutrients fn ON fn.FoodId = d.FoodId
WHERE d.FoodId IS NOT NULL
  AND d.NutrientsSnapshotAt IS NULL
  AND NOT EXISTS (SELECT 1 FROM DiaryEntryNutrients x WHERE x.EntryId = d.Id AND x.NutrientId = fn.NutrientId)
  AND fn.Quantity * d.Grams / NULLIF(f.Quantity, 0) IS NOT NULL;

UPDATE d SET NutrientsSnapshotAt = SYSUTCDATETIME()
FROM FoodDiaryEntries d
WHERE d.FoodId IS NOT NULL AND d.NutrientsSnapshotAt IS NULL;

COMMIT TRANSACTION;
GO

-- 6) Vista dei totali: somma degli snapshot (stesse colonne di prima)
CREATE OR ALTER VIEW vw_DiaryDailyTotals AS
SELECT
    d.UserId,
    CAST(d.EatenAt AS DATE) AS [Day],
    n.NutrientId,
    SUM(n.Quantity)         AS Total
FROM FoodDiaryEntries d
JOIN DiaryEntryNutrients n ON n.EntryId = d.Id
WHERE d.IsDeleted = 0
GROUP BY d.UserId, CAST(d.EatenAt AS DATE), n.NutrientId;
GO

-- DOWN:
-- CREATE OR ALTER VIEW vw_DiaryDailyTotals AS
-- SELECT d.UserId, CAST(d.EatenAt AS DATE) AS [Day], fn.NutrientId,
--        SUM(fn.Quantity * d.Grams / NULLIF(f.Quantity, 0)) AS Total
-- FROM FoodDiaryEntries d
-- JOIN Foods f ON f.Id = d.FoodId
-- JOIN Foods_Nutrients fn ON fn.FoodId = d.FoodId
-- WHERE d.IsDeleted = 0
-- GROUP BY d.UserId, CAST(d.EatenAt AS DATE), fn.NutrientId;
-- DROP TABLE DiaryEntryNutrients;
-- DROP INDEX IX_FoodDiaryEntries_RecipeId ON FoodDiaryEntries;
-- DROP INDEX IX_FoodDiaryEntries_MeasureId ON FoodDiaryEntries;
-- ALTER TABLE FoodDiaryEntries DROP CONSTRAINT CK_FoodDiaryEntries_Measure, CK_FoodDiaryEntries_FoodOrRecipe, FK_FoodDiaryEntries_Measure, FK_FoodDiaryEntries_Recipe;
-- ALTER TABLE FoodDiaryEntries DROP COLUMN RecipeId, MeasureId, MeasureQuantity, MeasureLabel, NutrientsSnapshotAt;
-- DROP TABLE PortionMeasures;
