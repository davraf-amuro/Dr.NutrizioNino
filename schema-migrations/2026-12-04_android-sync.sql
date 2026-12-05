-- ============================================================
-- Sincronizzazione con l'app Android (Wi-Fi di casa)
-- Piano: .ai/plans/2026-12-04-app-android (Fase 1)
-- Data: 2026-12-04
--
-- - UpdatedAt + IsDeleted su Foods, Recipes, FoodDiaryEntries: il telefono scarica solo
--   le novità dall'ultima sync (since) e riceve le cancellazioni come tombstone.
--   UpdatedAt è aggiornato dall'applicazione (interceptor EF), non da trigger.
-- - DeviceTokens: token per dispositivo, legato all'utente, revocabile. Solo l'hash SHA-256.
-- - FoodDiaryEntries.Source accetta 'android'.
-- Idempotente: si può rieseguire.
-- ============================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- 1) Foods
IF COL_LENGTH('Foods', 'UpdatedAt') IS NULL
    ALTER TABLE Foods ADD UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_Foods_UpdatedAt DEFAULT SYSUTCDATETIME();
IF COL_LENGTH('Foods', 'IsDeleted') IS NULL
    ALTER TABLE Foods ADD IsDeleted BIT NOT NULL CONSTRAINT DF_Foods_IsDeleted DEFAULT 0;

-- 2) Recipes
IF COL_LENGTH('Recipes', 'UpdatedAt') IS NULL
    ALTER TABLE Recipes ADD UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_Recipes_UpdatedAt DEFAULT SYSUTCDATETIME();
IF COL_LENGTH('Recipes', 'IsDeleted') IS NULL
    ALTER TABLE Recipes ADD IsDeleted BIT NOT NULL CONSTRAINT DF_Recipes_IsDeleted DEFAULT 0;

-- 3) FoodDiaryEntries
IF COL_LENGTH('FoodDiaryEntries', 'UpdatedAt') IS NULL
    ALTER TABLE FoodDiaryEntries ADD UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodDiaryEntries_UpdatedAt DEFAULT SYSUTCDATETIME();
IF COL_LENGTH('FoodDiaryEntries', 'IsDeleted') IS NULL
    ALTER TABLE FoodDiaryEntries ADD IsDeleted BIT NOT NULL CONSTRAINT DF_FoodDiaryEntries_IsDeleted DEFAULT 0;

-- 4) Source 'android' sul diario
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_FoodDiaryEntries_Source')
    ALTER TABLE FoodDiaryEntries DROP CONSTRAINT CK_FoodDiaryEntries_Source;
ALTER TABLE FoodDiaryEntries ADD CONSTRAINT CK_FoodDiaryEntries_Source CHECK (Source IN ('photodrop', 'web', 'android'));

-- 5) DeviceTokens
IF OBJECT_ID('DeviceTokens', 'U') IS NULL
BEGIN
    CREATE TABLE DeviceTokens (
        Id          UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_DeviceTokens_Id DEFAULT NEWID(),
        UserId      UNIQUEIDENTIFIER NOT NULL,
        Name        NVARCHAR(50)     NOT NULL,
        TokenHash   BINARY(32)       NOT NULL,
        CreatedAt   DATETIME2        NOT NULL CONSTRAINT DF_DeviceTokens_CreatedAt DEFAULT SYSUTCDATETIME(),
        LastUsedAt  DATETIME2        NULL,
        RevokedAt   DATETIME2        NULL,
        CONSTRAINT PK_DeviceTokens PRIMARY KEY (Id),
        CONSTRAINT FK_DeviceTokens_User FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
        CONSTRAINT UQ_DeviceTokens_TokenHash UNIQUE (TokenHash)
    );
END
COMMIT TRANSACTION;
GO

-- 6) Indici per il pull incrementale (fuori transazione: CREATE INDEX dopo ALTER nello stesso batch)
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Foods_UpdatedAt')
    CREATE INDEX IX_Foods_UpdatedAt ON Foods (UpdatedAt);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Recipes_UpdatedAt')
    CREATE INDEX IX_Recipes_UpdatedAt ON Recipes (UpdatedAt);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_FoodDiaryEntries_UserId_UpdatedAt')
    CREATE INDEX IX_FoodDiaryEntries_UserId_UpdatedAt ON FoodDiaryEntries (UserId, UpdatedAt);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_DeviceTokens_UserId')
    CREATE INDEX IX_DeviceTokens_UserId ON DeviceTokens (UserId);
GO

-- 7) Viste: le righe cancellate logicamente non compaiono (stessa definizione + WHERE IsDeleted = 0)
CREATE OR ALTER VIEW Foods_Dashboard AS
SELECT
    f.Id,
    f.Name,
    f.Barcode,
    f.Quantity,
    b.Name                                          AS BrandDescription,
    CAST(ISNULL((
        SELECT fn.Quantity
        FROM Foods_Nutrients fn
        JOIN Nutrients n ON n.Id = fn.NutrientId
        WHERE fn.FoodId = f.Id AND n.Name = 'Energia'
    ), 0) AS NUMERIC(6,2))                          AS Calorie,
    u.Name                                          AS UnitOfMeasureDescription,
    u.Abbreviation,
    CAST(0 AS BIT)                                  AS IsRecipe,
    (
        SELECT STRING_AGG(s.Name, ', ') WITHIN GROUP (ORDER BY s.Name)
        FROM FoodSupermarket fs
        JOIN Supermarkets s ON s.Id = fs.SupermarketId
        WHERE fs.FoodId = f.Id
    )                                               AS SupermarketsText,
    CAST(0 AS BIT)                                  AS IsNutritionStale,
    CAST(NULL AS DATETIME2)                         AS NutrientsCalculatedAt,
    f.OwnerId,
    (
        SELECT STRING_AGG(c.Name, ', ') WITHIN GROUP (ORDER BY c.Name)
        FROM FoodCategory fc
        JOIN Categories c ON c.Id = fc.CategoryId
        WHERE fc.FoodId = f.Id
    )                                               AS CategoriesText
FROM Foods f
LEFT JOIN Brands b ON b.Id = f.BrandId
LEFT JOIN UnitsOfMeasures u ON u.Id = f.UnitOfMeasureId
WHERE f.IsDeleted = 0;
GO

CREATE OR ALTER VIEW Recipes_Dashboard AS
SELECT
    r.Id,
    r.Name,
    r.WeightGrams                                   AS Quantity,
    CAST(ISNULL((
        SELECT rn.Quantity
        FROM Recipes_Nutrients rn
        JOIN Nutrients n ON n.Id = rn.NutrientId
        WHERE rn.RecipeId = r.Id AND n.Name = 'Energia'
    ), 0) AS NUMERIC(6,2))                          AS Calorie,
    u.Name                                          AS UnitOfMeasureDescription,
    u.Abbreviation,
    r.IsNutritionStale,
    r.NutrientsCalculatedAt,
    r.OwnerId
FROM Recipes r
LEFT JOIN UnitsOfMeasures u ON u.Id = r.UnitOfMeasureId
WHERE r.IsDeleted = 0;
GO

CREATE OR ALTER VIEW vw_DiaryDailyTotals AS
SELECT
    d.UserId,
    CAST(d.EatenAt AS DATE)                          AS [Day],
    fn.NutrientId,
    SUM(fn.Quantity * d.Grams / NULLIF(f.Quantity, 0)) AS Total
FROM FoodDiaryEntries d
JOIN Foods f            ON f.Id = d.FoodId
JOIN Foods_Nutrients fn ON fn.FoodId = d.FoodId
WHERE d.IsDeleted = 0
GROUP BY d.UserId, CAST(d.EatenAt AS DATE), fn.NutrientId;
GO

-- DOWN:
-- DROP INDEX IX_DeviceTokens_UserId ON DeviceTokens;
-- DROP INDEX IX_FoodDiaryEntries_UserId_UpdatedAt ON FoodDiaryEntries;
-- DROP INDEX IX_Recipes_UpdatedAt ON Recipes;
-- DROP INDEX IX_Foods_UpdatedAt ON Foods;
-- DROP TABLE DeviceTokens;
-- ALTER TABLE FoodDiaryEntries DROP CONSTRAINT CK_FoodDiaryEntries_Source;
-- ALTER TABLE FoodDiaryEntries ADD CONSTRAINT CK_FoodDiaryEntries_Source CHECK (Source IN ('photodrop', 'web'));
-- ALTER TABLE FoodDiaryEntries DROP CONSTRAINT DF_FoodDiaryEntries_IsDeleted, DF_FoodDiaryEntries_UpdatedAt;
-- ALTER TABLE FoodDiaryEntries DROP COLUMN IsDeleted, UpdatedAt;
-- ALTER TABLE Recipes DROP CONSTRAINT DF_Recipes_IsDeleted, DF_Recipes_UpdatedAt;
-- ALTER TABLE Recipes DROP COLUMN IsDeleted, UpdatedAt;
-- ALTER TABLE Foods DROP CONSTRAINT DF_Foods_IsDeleted, DF_Foods_UpdatedAt;
-- ALTER TABLE Foods DROP COLUMN IsDeleted, UpdatedAt;
