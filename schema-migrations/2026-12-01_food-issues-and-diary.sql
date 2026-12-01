-- ============================================================
-- Problemi sui nutrienti degli alimenti + diario alimentare
-- Piano: .ai/plans/2026-12-01-alimenti-foto-e-diario (Fase 1)
-- Data: 2026-12-01
-- ============================================================
-- Necessari per gli indici filtrati (sqlcmd di default ha QUOTED_IDENTIFIER OFF)
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- 1) Supermarkets.Name: unicità insensibile anche agli accenti (CI_AI)
--    "Eurospin" = "EUROSPIN" = "Eurospìn". Verificato prima: nessun duplicato CI_AI.
ALTER TABLE Supermarkets DROP CONSTRAINT UQ_Supermarkets_Name;
ALTER TABLE Supermarkets ALTER COLUMN Name NVARCHAR(50) COLLATE Latin1_General_CI_AI NOT NULL;
ALTER TABLE Supermarkets ADD CONSTRAINT UQ_Supermarkets_Name UNIQUE (Name);

-- 2) FoodIssues: problemi rilevati sui nutrienti (warning della preview MCP, valori visti sulla foto)
--    Visibili solo nel backoffice (pagina Problemi). Un problema aperto per (alimento, codice, nutriente).
CREATE TABLE FoodIssues (
    Id          UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_FoodIssues_Id DEFAULT NEWID(),
    FoodId      UNIQUEIDENTIFIER NOT NULL,
    Code        NVARCHAR(40)     NOT NULL,
    NutrientId  UNIQUEIDENTIFIER NULL,
    Message     NVARCHAR(400)    NOT NULL,
    Severity    NVARCHAR(10)     NOT NULL,
    Source      NVARCHAR(20)     NOT NULL,
    BatchId     UNIQUEIDENTIFIER NULL,
    CreatedAt   DATETIME2        NOT NULL CONSTRAINT DF_FoodIssues_CreatedAt DEFAULT SYSUTCDATETIME(),
    ResolvedAt  DATETIME2        NULL,
    ResolvedBy  NVARCHAR(100)    NULL,
    CONSTRAINT PK_FoodIssues PRIMARY KEY (Id),
    CONSTRAINT FK_FoodIssues_Food FOREIGN KEY (FoodId) REFERENCES Foods(Id) ON DELETE CASCADE,
    CONSTRAINT FK_FoodIssues_Nutrient FOREIGN KEY (NutrientId) REFERENCES Nutrients(Id),
    CONSTRAINT CK_FoodIssues_Severity CHECK (Severity IN ('info', 'warning', 'error')),
    CONSTRAINT CK_FoodIssues_Source CHECK (Source IN ('mcp', 'skill', 'manual')),
    CONSTRAINT CK_FoodIssues_Resolved CHECK (
        (ResolvedAt IS NULL AND ResolvedBy IS NULL) OR (ResolvedAt IS NOT NULL AND ResolvedBy IS NOT NULL))
);

-- Idempotenza: reimport dello stesso alimento non duplica i problemi aperti
CREATE UNIQUE INDEX UQ_FoodIssues_Open ON FoodIssues (FoodId, Code, NutrientId) WHERE ResolvedAt IS NULL;
CREATE INDEX IX_FoodIssues_BatchId ON FoodIssues (BatchId) WHERE BatchId IS NOT NULL;

-- 3) FoodDiaryEntries: diario alimentare reale (cosa ho mangiato, quando)
--    Id generato dal telefono (idempotenza sui retry). EatenAt con offset: il "giorno" è quello locale.
--    FoodName sempre valorizzato (nome alimento o testo libero); FoodId NULL = voce provvisoria da riconciliare.
CREATE TABLE FoodDiaryEntries (
    Id          UNIQUEIDENTIFIER  NOT NULL CONSTRAINT DF_FoodDiaryEntries_Id DEFAULT NEWID(),
    UserId      UNIQUEIDENTIFIER  NOT NULL,
    EatenAt     DATETIMEOFFSET(0) NOT NULL,
    SectionId   UNIQUEIDENTIFIER  NULL,
    FoodId      UNIQUEIDENTIFIER  NULL,
    FoodName    NVARCHAR(100)     NOT NULL,
    Grams       DECIMAL(7,1)      NOT NULL,
    Source      NVARCHAR(20)      NOT NULL,
    CreatedAt   DATETIME2         NOT NULL CONSTRAINT DF_FoodDiaryEntries_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_FoodDiaryEntries PRIMARY KEY (Id),
    CONSTRAINT FK_FoodDiaryEntries_User FOREIGN KEY (UserId) REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
    CONSTRAINT FK_FoodDiaryEntries_Section FOREIGN KEY (SectionId) REFERENCES DailySimulationSections(Id) ON DELETE SET NULL,
    CONSTRAINT FK_FoodDiaryEntries_Food FOREIGN KEY (FoodId) REFERENCES Foods(Id) ON DELETE SET NULL,
    CONSTRAINT CK_FoodDiaryEntries_Grams CHECK (Grams > 0),
    CONSTRAINT CK_FoodDiaryEntries_Source CHECK (Source IN ('photodrop', 'web'))
);

CREATE INDEX IX_FoodDiaryEntries_UserId_EatenAt ON FoodDiaryEntries (UserId, EatenAt) INCLUDE (FoodId, Grams, SectionId);

COMMIT TRANSACTION;
GO

-- 4) Totali giornalieri del diario per nutriente, calcolati da Foods_Nutrients (nessuno snapshot:
--    correggere un alimento corregge anche il diario). Le voci provvisorie (FoodId NULL) non contano.
--    Foods_Nutrients.Quantity è riferito a Foods.Quantity (di norma 100 g/ml).
CREATE VIEW vw_DiaryDailyTotals AS
SELECT
    d.UserId,
    CAST(d.EatenAt AS DATE)                          AS [Day],
    fn.NutrientId,
    SUM(fn.Quantity * d.Grams / NULLIF(f.Quantity, 0)) AS Total
FROM FoodDiaryEntries d
JOIN Foods f            ON f.Id = d.FoodId
JOIN Foods_Nutrients fn ON fn.FoodId = d.FoodId
GROUP BY d.UserId, CAST(d.EatenAt AS DATE), fn.NutrientId;
GO

-- DOWN:
-- DROP VIEW vw_DiaryDailyTotals;
-- DROP TABLE FoodDiaryEntries;
-- DROP TABLE FoodIssues;
-- ALTER TABLE Supermarkets DROP CONSTRAINT UQ_Supermarkets_Name;
-- ALTER TABLE Supermarkets ALTER COLUMN Name NVARCHAR(50) COLLATE Latin1_General_CI_AS NOT NULL;
-- ALTER TABLE Supermarkets ADD CONSTRAINT UQ_Supermarkets_Name UNIQUE (Name);
