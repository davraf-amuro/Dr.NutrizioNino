-- =============================================================================
-- Revisione del catalogo nutrienti — 2026-11-26
-- Fonte: Reg. UE 1169/2011 all. XIII (vitamine e minerali, unità e VNR) e all. XV,
-- revisione del nutrizionista e decisioni dell'utente
-- (piano .ai/plans/2026-11-26-revisione-catalogo-nutrienti).
--
-- 1. Backup *_bak_20261126
-- 2. Unità sbagliate su righe salvate (valore corretto, unità no): Ovomaltine, avena
-- 3. Unione dei duplicati: Acido Pantoteico → Vitamina B5, Acido Folico → Vitamina B9 (folati)
-- 4. Unità di default corrette: B1, B2, B6, C, E → mg; D, K → mcg
-- 5. Conversione di ogni riga all'unità di default (UnitConversions)
-- 6. Nuovi nutrienti e nuovo ordine (45 voci)
-- 7. Alias: Riboflavina → B2 + nomi di etichetta comuni
-- 8. Ricette con micronutrienti da ricalcolare (IsNutritionStale)
--
-- Tutto in una transazione: qualsiasi errore o conteggio inatteso → rollback completo.
-- Esecuzione: sqlcmd -S localhost -d DrNutrizioNino -E -C -b -f 65001 -i <file>
-- =============================================================================
SET XACT_ABORT ON;
SET NOCOUNT ON;
-- sqlcmd parte con QUOTED_IDENTIFIER OFF: serve ON per indici filtrati / colonne calcolate.
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;

BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.Nutrients_bak_20261126') IS NOT NULL
    THROW 50000, N'Migration già eseguita: esiste dbo.Nutrients_bak_20261126.', 1;

-- 1. Backup ------------------------------------------------------------------
SELECT * INTO dbo.Nutrients_bak_20261126 FROM dbo.Nutrients;
SELECT * INTO dbo.Foods_Nutrients_bak_20261126 FROM dbo.Foods_Nutrients;
SELECT * INTO dbo.Recipes_Nutrients_bak_20261126 FROM dbo.Recipes_Nutrients;
SELECT * INTO dbo.NutrientAlias_bak_20261126 FROM dbo.NutrientAlias;

DECLARE @g    uniqueidentifier = 'DCA98E63-9327-4AD7-8E01-04DDB5DDCF0E';
DECLARE @kcal uniqueidentifier = 'AA1D6B66-0E08-46AB-8B43-4A85BB615E17';
DECLARE @mg   uniqueidentifier = 'EB2F76AC-6E17-436B-A1F2-5BCC6F6BB0F0';
DECLARE @mcg  uniqueidentifier = '710805C4-A2F8-451B-9AEC-AE029EF1EE74';
DECLARE @rows int;

-- 2. Unità sbagliate su righe salvate ------------------------------------------
-- Ovomaltine: 1,1 / 1,4 / 1,4 / 80 / 12 sono il 100% dei VNR di B1/B2/B6/C/E in mg.
UPDATE fn SET UnitOfMeasureId = @mg
FROM dbo.Foods_Nutrients fn
JOIN dbo.Foods f ON f.Id = fn.FoodId
JOIN dbo.Nutrients n ON n.Id = fn.NutrientId
WHERE f.Name = N'Ovomaltine'
  AND n.Name IN (N'Vitamina B1', N'Vitamina B2', N'Vitamina B6', N'Vitamina C', N'Vitamina E')
  AND fn.UnitOfMeasureId = @g AND fn.Quantity <> 0;
SET @rows = @@ROWCOUNT;
IF @rows <> 5 THROW 50001, N'Ovomaltine: attese 5 righe da correggere.', 1;

-- La ricetta deriva da Ovomaltine e ne ha copiato le unità.
UPDATE rn SET UnitOfMeasureId = @mg
FROM dbo.Recipes_Nutrients rn
JOIN dbo.Recipes r ON r.Id = rn.RecipeId
JOIN dbo.Nutrients n ON n.Id = rn.NutrientId
WHERE r.Name = N'Ovomaltina Proteica'
  AND n.Name IN (N'Vitamina B1', N'Vitamina B2', N'Vitamina B6', N'Vitamina C', N'Vitamina E')
  AND rn.UnitOfMeasureId = @g AND rn.Quantity <> 0;
SET @rows = @@ROWCOUNT;
IF @rows <> 5 THROW 50002, N'Ovomaltina Proteica: attese 5 righe da correggere.', 1;

-- Bevanda d'avena: B12 0,38 µg (15% VNR, come B2 e D della stessa etichetta), non mg.
UPDATE fn SET UnitOfMeasureId = @mcg
FROM dbo.Foods_Nutrients fn
JOIN dbo.Foods f ON f.Id = fn.FoodId
JOIN dbo.Nutrients n ON n.Id = fn.NutrientId
WHERE f.Name = N'Bevanda vegetale a base di Avena' AND n.Name = N'Vitamina B12'
  AND fn.UnitOfMeasureId = @mg AND fn.Quantity <> 0;
SET @rows = @@ROWCOUNT;
IF @rows <> 1 THROW 50003, N'Bevanda d''avena: attesa 1 riga da correggere.', 1;

-- 3. Unione dei duplicati -------------------------------------------------------
DECLARE @merge TABLE (SourceName nvarchar(100), TargetName nvarchar(100));
INSERT INTO @merge VALUES
    (N'Acido Pantoteico', N'Vitamina B5'),
    (N'Acido Folico', N'Vitamina B9 (folati)');

DECLARE @src uniqueidentifier, @dst uniqueidentifier, @srcName nvarchar(100);
DECLARE merge_cursor CURSOR LOCAL FAST_FORWARD FOR
    SELECT s.Id, t.Id, s.Name
    FROM @merge m
    JOIN dbo.Nutrients s ON s.Name = m.SourceName
    JOIN dbo.Nutrients t ON t.Name = m.TargetName;

SELECT @rows = COUNT(*) FROM @merge m
    JOIN dbo.Nutrients s ON s.Name = m.SourceName
    JOIN dbo.Nutrients t ON t.Name = m.TargetName;
IF @rows <> 2 THROW 50004, N'Unione: nutrienti sorgente o destinazione non trovati.', 1;

OPEN merge_cursor;
FETCH NEXT FROM merge_cursor INTO @src, @dst, @srcName;
WHILE @@FETCH_STATUS = 0
BEGIN
    -- Collisione: stesso alimento/ricetta con entrambi i valori valorizzati → non si sceglie a caso.
    IF EXISTS (SELECT 1 FROM dbo.Foods_Nutrients s
               JOIN dbo.Foods_Nutrients d ON d.FoodId = s.FoodId AND d.NutrientId = @dst
               WHERE s.NutrientId = @src AND s.Quantity <> 0 AND d.Quantity <> 0)
       OR EXISTS (SELECT 1 FROM dbo.Recipes_Nutrients s
               JOIN dbo.Recipes_Nutrients d ON d.RecipeId = s.RecipeId AND d.NutrientId = @dst
               WHERE s.NutrientId = @src AND s.Quantity <> 0 AND d.Quantity <> 0)
        THROW 50005, N'Unione: collisione fra valori non nulli di sorgente e destinazione.', 1;

    UPDATE d SET Quantity = s.Quantity, UnitOfMeasureId = s.UnitOfMeasureId
    FROM dbo.Foods_Nutrients d
    JOIN dbo.Foods_Nutrients s ON s.FoodId = d.FoodId AND s.NutrientId = @src
    WHERE d.NutrientId = @dst AND s.Quantity <> 0;

    INSERT INTO dbo.Foods_Nutrients (FoodId, NutrientId, UnitOfMeasureId, Quantity)
    SELECT s.FoodId, @dst, s.UnitOfMeasureId, s.Quantity
    FROM dbo.Foods_Nutrients s
    WHERE s.NutrientId = @src
      AND NOT EXISTS (SELECT 1 FROM dbo.Foods_Nutrients d WHERE d.FoodId = s.FoodId AND d.NutrientId = @dst);

    DELETE FROM dbo.Foods_Nutrients WHERE NutrientId = @src;

    UPDATE d SET Quantity = s.Quantity, UnitOfMeasureId = s.UnitOfMeasureId
    FROM dbo.Recipes_Nutrients d
    JOIN dbo.Recipes_Nutrients s ON s.RecipeId = d.RecipeId AND s.NutrientId = @src
    WHERE d.NutrientId = @dst AND s.Quantity <> 0;

    INSERT INTO dbo.Recipes_Nutrients (RecipeId, NutrientId, UnitOfMeasureId, Quantity)
    SELECT s.RecipeId, @dst, s.UnitOfMeasureId, s.Quantity
    FROM dbo.Recipes_Nutrients s
    WHERE s.NutrientId = @src
      AND NOT EXISTS (SELECT 1 FROM dbo.Recipes_Nutrients d WHERE d.RecipeId = s.RecipeId AND d.NutrientId = @dst);

    DELETE FROM dbo.Recipes_Nutrients WHERE NutrientId = @src;

    UPDATE dbo.NutrientAlias SET NutrientId = @dst WHERE NutrientId = @src;

    -- Il vecchio nome resta riconoscibile come alias.
    IF NOT EXISTS (SELECT 1 FROM dbo.NutrientAlias WHERE AiName = @srcName)
        INSERT INTO dbo.NutrientAlias (AiName, NutrientId) VALUES (@srcName, @dst);

    DELETE FROM dbo.Nutrients WHERE Id = @src;

    FETCH NEXT FROM merge_cursor INTO @src, @dst, @srcName;
END
CLOSE merge_cursor;
DEALLOCATE merge_cursor;

-- 4. Unità di default (all. XIII) ---------------------------------------------
UPDATE dbo.Nutrients SET DefaultUnitOfMeasureId = @mg
WHERE Name IN (N'Vitamina B1', N'Vitamina B2', N'Vitamina B6', N'Vitamina C', N'Vitamina E');
SET @rows = @@ROWCOUNT;
IF @rows <> 5 THROW 50006, N'Unità di default: attesi 5 nutrienti in mg.', 1;

UPDATE dbo.Nutrients SET DefaultUnitOfMeasureId = @mcg
WHERE Name IN (N'Vitamina D', N'Vitamina K');
SET @rows = @@ROWCOUNT;
IF @rows <> 2 THROW 50007, N'Unità di default: attesi 2 nutrienti in mcg.', 1;

-- 5. Conversione delle righe all'unità di default --------------------------------
UPDATE fn SET Quantity = ROUND(fn.Quantity * uc.Factor, 3), UnitOfMeasureId = n.DefaultUnitOfMeasureId
FROM dbo.Foods_Nutrients fn
JOIN dbo.Nutrients n ON n.Id = fn.NutrientId
JOIN dbo.UnitsOfMeasures uf ON uf.Id = fn.UnitOfMeasureId
JOIN dbo.UnitsOfMeasures ut ON ut.Id = n.DefaultUnitOfMeasureId
JOIN dbo.UnitConversions uc ON uc.FromUnit = uf.Abbreviation AND uc.ToUnit = ut.Abbreviation
WHERE fn.UnitOfMeasureId <> n.DefaultUnitOfMeasureId;

UPDATE rn SET Quantity = ROUND(rn.Quantity * uc.Factor, 2), UnitOfMeasureId = n.DefaultUnitOfMeasureId
FROM dbo.Recipes_Nutrients rn
JOIN dbo.Nutrients n ON n.Id = rn.NutrientId
JOIN dbo.UnitsOfMeasures uf ON uf.Id = rn.UnitOfMeasureId
JOIN dbo.UnitsOfMeasures ut ON ut.Id = n.DefaultUnitOfMeasureId
JOIN dbo.UnitConversions uc ON uc.FromUnit = uf.Abbreviation AND uc.ToUnit = ut.Abbreviation
WHERE rn.UnitOfMeasureId <> n.DefaultUnitOfMeasureId;

IF EXISTS (SELECT 1 FROM dbo.Foods_Nutrients fn JOIN dbo.Nutrients n ON n.Id = fn.NutrientId
           WHERE fn.UnitOfMeasureId <> n.DefaultUnitOfMeasureId)
   OR EXISTS (SELECT 1 FROM dbo.Recipes_Nutrients rn JOIN dbo.Nutrients n ON n.Id = rn.NutrientId
           WHERE rn.UnitOfMeasureId <> n.DefaultUnitOfMeasureId)
    THROW 50008, N'Conversione: restano righe con unità diversa dal default (conversione mancante).', 1;

-- 6. Nuovi nutrienti e ordine ------------------------------------------------------
DECLARE @catalog TABLE (Name nvarchar(100) PRIMARY KEY, Pos int, UnitId uniqueidentifier);
INSERT INTO @catalog (Name, Pos, UnitId) VALUES
    (N'Energia', 1, @kcal),
    (N'Grassi', 2, @g),
    (N'Grassi Saturi', 3, @g),
    (N'Grassi Monoinsaturi', 4, @g),
    (N'Grassi Polinsaturi', 5, @g),
    (N'Colesterolo', 6, @mg),
    (N'Carboidrati', 7, @g),
    (N'Zuccheri', 8, @g),
    (N'Polioli', 9, @g),
    (N'Amido', 10, @g),
    (N'Fibre', 11, @g),
    (N'Proteine', 12, @g),
    (N'Alcol', 13, @g),
    (N'Sale', 14, @g),
    (N'Vitamina A', 15, @mcg),
    (N'Vitamina B1', 16, @mg),
    (N'Vitamina B2', 17, @mg),
    (N'Vitamina B3', 18, @mg),
    (N'Vitamina B5', 19, @mg),
    (N'Vitamina B6', 20, @mg),
    (N'Vitamina B9 (folati)', 21, @mcg),
    (N'Vitamina B12', 22, @mcg),
    (N'Biotina', 23, @mcg),
    (N'Vitamina C', 24, @mg),
    (N'Vitamina D', 25, @mcg),
    (N'Vitamina E', 26, @mg),
    (N'Vitamina K', 27, @mcg),
    (N'Colina', 28, @mg),
    (N'Calcio', 29, @mg),
    (N'Fosforo', 30, @mg),
    (N'Magnesio', 31, @mg),
    (N'Sodio', 32, @mg),
    (N'Potassio', 33, @mg),
    (N'Cloruro', 34, @mg),
    (N'Ferro', 35, @mg),
    (N'Zinco', 36, @mg),
    (N'Rame', 37, @mg),
    (N'Manganese', 38, @mg),
    (N'Fluoro', 39, @mg),
    (N'Selenio', 40, @mcg),
    (N'Cromo', 41, @mcg),
    (N'Molibdeno', 42, @mcg),
    (N'Iodio', 43, @mcg),
    (N'Caffeina', 44, @mg),
    (N'Creatina', 45, @g);

INSERT INTO dbo.Nutrients (Id, Name, PositionOrder, DefaultUnitOfMeasureId, DefaultQuantity)
SELECT NEWID(), c.Name, c.Pos, c.UnitId, 0
FROM @catalog c
WHERE NOT EXISTS (SELECT 1 FROM dbo.Nutrients n WHERE n.Name = c.Name);
SET @rows = @@ROWCOUNT;
IF @rows <> 13 THROW 50009, N'Nuovi nutrienti: attese 13 voci.', 1;

UPDATE n SET PositionOrder = c.Pos
FROM dbo.Nutrients n JOIN @catalog c ON c.Name = n.Name;

IF (SELECT COUNT(*) FROM dbo.Nutrients) <> 45
   OR EXISTS (SELECT 1 FROM dbo.Nutrients n LEFT JOIN @catalog c ON c.Name = n.Name
              WHERE c.Name IS NULL OR n.DefaultUnitOfMeasureId <> c.UnitId)
    THROW 50010, N'Catalogo finale: nomi o unità non corrispondono alle 45 voci attese.', 1;

-- 7. Alias -------------------------------------------------------------------------
UPDATE dbo.NutrientAlias
SET NutrientId = (SELECT Id FROM dbo.Nutrients WHERE Name = N'Vitamina B2')
WHERE AiName = N'Riboflavina';
SET @rows = @@ROWCOUNT;
IF @rows <> 1 THROW 50011, N'Alias Riboflavina non trovato.', 1;

DECLARE @aliases TABLE (AiName nvarchar(200), NutrientName nvarchar(100));
INSERT INTO @aliases VALUES
    (N'Valore energetico', N'Energia'),
    (N'Acidi grassi saturi', N'Grassi Saturi'),
    (N'Saturi', N'Grassi Saturi'),
    (N'Acidi grassi monoinsaturi', N'Grassi Monoinsaturi'),
    (N'Monoinsaturi', N'Grassi Monoinsaturi'),
    (N'Acidi grassi polinsaturi', N'Grassi Polinsaturi'),
    (N'Polinsaturi', N'Grassi Polinsaturi'),
    (N'Fibra', N'Fibre'),
    (N'Fibra alimentare', N'Fibre'),
    (N'Fibre alimentari', N'Fibre'),
    (N'Proteina', N'Proteine'),
    (N'Alcool', N'Alcol'),
    (N'Etanolo', N'Alcol'),
    (N'Retinolo', N'Vitamina A'),
    (N'Tiamina', N'Vitamina B1'),
    (N'Niacina', N'Vitamina B3'),
    (N'Niacinamide', N'Vitamina B3'),
    (N'Nicotinamide', N'Vitamina B3'),
    (N'Vitamina PP', N'Vitamina B3'),
    (N'Acido pantotenico', N'Vitamina B5'),
    (N'Piridossina', N'Vitamina B6'),
    (N'Vitamina B9', N'Vitamina B9 (folati)'),
    (N'Folati', N'Vitamina B9 (folati)'),
    (N'Folato', N'Vitamina B9 (folati)'),
    (N'Cobalamina', N'Vitamina B12'),
    (N'Vitamina B7', N'Biotina'),
    (N'Vitamina B8', N'Biotina'),
    (N'Vitamina H', N'Biotina'),
    (N'Acido ascorbico', N'Vitamina C'),
    (N'Colecalciferolo', N'Vitamina D'),
    (N'Vitamina D3', N'Vitamina D'),
    (N'Tocoferolo', N'Vitamina E'),
    (N'Alfa-tocoferolo', N'Vitamina E'),
    (N'Fillochinone', N'Vitamina K'),
    (N'Vitamina K1', N'Vitamina K'),
    (N'Cloruri', N'Cloruro'),
    (N'Fluoruro', N'Fluoro'),
    (N'Caffeine', N'Caffeina');

INSERT INTO dbo.NutrientAlias (AiName, NutrientId)
SELECT a.AiName, n.Id
FROM @aliases a
JOIN dbo.Nutrients n ON n.Name = a.NutrientName
WHERE NOT EXISTS (SELECT 1 FROM dbo.NutrientAlias x WHERE x.AiName = a.AiName);

IF EXISTS (SELECT 1 FROM @aliases a LEFT JOIN dbo.Nutrients n ON n.Name = a.NutrientName WHERE n.Id IS NULL)
    THROW 50012, N'Alias: nutriente di destinazione inesistente.', 1;

-- 8. Ricette con micronutrienti da ricalcolare ----------------------------------------
UPDATE dbo.Recipes SET IsNutritionStale = 1
WHERE Id IN (SELECT DISTINCT rn.RecipeId
             FROM dbo.Recipes_Nutrients rn
             JOIN dbo.Nutrients n ON n.Id = rn.NutrientId
             WHERE rn.Quantity <> 0 AND n.PositionOrder >= 15);

COMMIT TRANSACTION;
PRINT N'Revisione catalogo nutrienti completata.';
