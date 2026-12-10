-- Ricalcola Pizza Vegetariana e Pizza Contadina (ricetta e alimento) dopo la modifica di "Verdure grigliate miste":
-- Grassi Saturi a 0, valore confermato dall'utente il 2026-12-08. Pesi e grammi non cambiano.
-- Uso: sqlcmd ... -v APPLY=0 (prova: annulla tutto) oppure -v APPLY=1 (conferma).
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;

DECLARE @Now DATETIME2 = SYSUTCDATETIME(), @Expected INT = 2;
DECLARE @Pizzas TABLE (RecipeId UNIQUEIDENTIFIER PRIMARY KEY, FoodId UNIQUEIDENTIFIER NOT NULL UNIQUE);
INSERT INTO @Pizzas (RecipeId, FoodId) VALUES
    ('c828878c-62e0-45b6-8357-394fdc43b8d3', 'd7d5310a-ace7-44e4-879e-1aa540d41c5c') /* Pizza Vegetariana */,
    ('ecf9037b-e1ad-4803-b79e-6cf88baaec25', '0c9d2913-ffd6-4365-9b40-36d7953e68e1') /* Pizza Contadina */;
DECLARE @Changes TABLE (Kind NVARCHAR(10), OwnerId UNIQUEIDENTIFIER, NutrientId UNIQUEIDENTIFIER, OldValue NUMERIC(9, 3), NewValue NUMERIC(9, 3));

BEGIN TRANSACTION;

-- Ricette e alimenti attivi, ricette ancora da ricalcolare
IF (SELECT COUNT(*)
    FROM @Pizzas p
    JOIN Recipes r WITH (UPDLOCK, HOLDLOCK) ON r.Id = p.RecipeId
    JOIN Foods f WITH (UPDLOCK, HOLDLOCK) ON f.Id = p.FoodId
    WHERE r.IsDeleted = 0 AND r.IsNutritionStale = 1 AND f.IsDeleted = 0 AND f.Quantity = 100) <> @Expected
    THROW 50001, 'Pizze da ricalcolare diverse da 2: nessuna modifica.', 1;

-- Nutrienti totali dagli ingredienti, solo quelli cambiati
UPDATE rn SET Quantity = ROUND(c.Total, 2)
OUTPUT 'ricetta', inserted.RecipeId, inserted.NutrientId, deleted.Quantity, inserted.Quantity INTO @Changes
FROM Recipes_Nutrients rn
JOIN (SELECT i.RecipeId, n.NutrientId, SUM(n.Quantity * i.QuantityGrams / 100.0) AS Total
      FROM RecipeIngredients i
      JOIN @Pizzas p ON p.RecipeId = i.RecipeId
      JOIN Foods_Nutrients n ON n.FoodId = i.FoodId
      GROUP BY i.RecipeId, n.NutrientId) c ON c.RecipeId = rn.RecipeId AND c.NutrientId = rn.NutrientId
WHERE rn.Quantity <> ROUND(c.Total, 2);

UPDATE r SET IsNutritionStale = 0, NutrientsCalculatedAt = @Now, UpdatedAt = @Now
FROM Recipes r
JOIN @Pizzas p ON p.RecipeId = r.Id;

-- Alimenti: valori della ricetta per 100 g di pizza cotta
UPDATE fn SET Quantity = ROUND(rn.Quantity * 100.0 / r.WeightGrams, 2)
OUTPUT 'alimento', inserted.FoodId, inserted.NutrientId, deleted.Quantity, inserted.Quantity INTO @Changes
FROM Foods_Nutrients fn
JOIN @Pizzas p ON p.FoodId = fn.FoodId
JOIN Recipes r ON r.Id = p.RecipeId
JOIN Recipes_Nutrients rn ON rn.RecipeId = r.Id AND rn.NutrientId = fn.NutrientId
WHERE fn.Quantity <> ROUND(rn.Quantity * 100.0 / r.WeightGrams, 2);

UPDATE f SET UpdatedAt = @Now
FROM Foods f
JOIN @Pizzas p ON p.FoodId = f.Id;

-- Valori cambiati
SELECT c.Kind, COALESCE(r.Name, f.Name) AS Pizza, n.Name AS Nutriente, c.OldValue, c.NewValue
FROM @Changes c
JOIN Nutrients n ON n.Id = c.NutrientId
LEFT JOIN Recipes r ON r.Id = c.OwnerId
LEFT JOIN Foods f ON f.Id = c.OwnerId
ORDER BY Pizza, c.Kind;

IF $(APPLY) = 1
BEGIN
    COMMIT;
    PRINT 'Modifiche confermate.';
END
ELSE
BEGIN
    ROLLBACK;
    PRINT 'Prova: modifiche annullate.';
END
