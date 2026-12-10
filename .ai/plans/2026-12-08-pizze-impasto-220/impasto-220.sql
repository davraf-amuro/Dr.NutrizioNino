-- Impasto crudo delle 34 pizze da 250 a 220 g: ricette e alimenti "Pizza ...". Id da import-log.json.
-- Uso: sqlcmd ... -v APPLY=0 (prova: annulla tutto) oppure -v APPLY=1 (conferma).
-- Una seconda esecuzione si ferma: l'impasto non è più a 250 g.
-- Ritorno a 250 g: scambiare @OldDough e @NewDough (il peso cotto risale di 26,4 g).
-- I nutrienti possono differire di 0,01 da prima.json, che conserva i valori esatti di partenza.
-- Grassi Saturi di Vegetariana e Contadina differiscono di più: "Verdure grigliate miste" è passato da 0,67 a 0.
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;

DECLARE @DoughId UNIQUEIDENTIFIER = 'd12a018f-9aaf-44b9-88d2-5d7820b71b4a'; -- Impasto pizza crudo
DECLARE @OldDough NUMERIC(6, 2) = 250, @NewDough NUMERIC(6, 2) = 220;
DECLARE @DoughYield NUMERIC(4, 2) = 0.88; -- resa in cottura dell'impasto
DECLARE @Expected INT = 34, @Now DATETIME2 = SYSUTCDATETIME();

DECLARE @Pizzas TABLE (RecipeId UNIQUEIDENTIFIER PRIMARY KEY, FoodId UNIQUEIDENTIFIER NOT NULL UNIQUE);
INSERT INTO @Pizzas (RecipeId, FoodId) VALUES
    ('92f0913d-1d90-49ba-8d02-5ca1a5f79d79', 'a5ef155d-c40b-4f39-9621-53147864a9bb') /* Pizza Marinara */,
    ('5816fb9e-d2ed-480e-88c6-cd64ae122ba0', 'fd7e702f-1711-4a94-9342-5dffb9f7cd27') /* Pizza Margherita */,
    ('e6329a68-1f94-4136-9af9-0c63e81c4eb7', '336dced4-df62-4392-b93c-1685e3b4f480') /* Pizza Bufalina */,
    ('d24056ff-a38b-4f8b-a410-8d36a5f3c80a', 'e4aadb3d-3f77-43ae-b3ec-44376fb80163') /* Pizza Bianca */,
    ('e69288d5-3de4-4f3c-aba2-5d9c0cb703d7', 'eecbb460-38e1-4cb6-b1ec-a1276b2f1f04') /* Pizza Siciliana */,
    ('916b46dd-d7a0-41c2-b1c6-ff01f2a7c356', '7323717d-ec37-4175-849e-733eaaef96db') /* Pizza Romana */,
    ('1ade24ef-3c39-4c2d-8ee0-69db180a5423', 'ddff557c-d469-4137-b221-89204513bf76') /* Pizza Carciofini */,
    ('c83d718c-cc04-4042-94b2-b2ff002ae5e0', '3b7cb927-6609-47e4-8694-8a0aecc78136') /* Pizza Porcini */,
    ('c828878c-62e0-45b6-8357-394fdc43b8d3', 'd7d5310a-ace7-44e4-879e-1aa540d41c5c') /* Pizza Vegetariana */,
    ('9be29167-26eb-49b9-9030-73a9da5cc556', 'f46d4f08-b838-4f5a-8bdf-c9ac9358828e') /* Pizza Al tonno */,
    ('08dd7386-cbee-405f-9035-c53823fd77e2', '8ba20049-521b-4099-97c6-56d80b8d831b') /* Pizza Tonno e cipolla */,
    ('596293d9-72ad-46c4-8fdf-0112735cbf8f', '9711f481-57ea-4ef7-b210-086f1f0a2232') /* Pizza Wurstel */,
    ('a57470dc-5f0c-4c2d-8d32-e9ee92a29a2d', '2fa28e3a-5e7f-453a-9e19-e41a342f1c58') /* Pizza Caprese */,
    ('a0ea905f-e67c-46db-871e-43250030f85c', '626e3824-4877-405a-9d0f-00ece17ccfaf') /* Pizza Frutti di mare */,
    ('db0edca6-8e92-4a6f-9726-8ff06708edbb', 'e1067e65-8660-469a-8c1a-b8f98cae9ea1') /* Pizza Bresaola */,
    ('98052ea1-ffdc-466f-9b66-d39324013b7d', '3fea54cd-333c-40ef-b93b-01c473e67783') /* Pizza Pugliese */,
    ('fabc95a8-cf82-4c11-a5ad-17bf98d76c84', '390b4d61-c41b-4465-9b49-993fe1739863') /* Pizza Tirolese */,
    ('b59897a1-d569-4905-842e-62560415d665', '4f041ab6-abbb-48f5-99d4-edea8beebec6') /* Pizza Parmigiana */,
    ('fa4b7a06-a726-4494-a3d1-747200658e64', 'f763b87f-82a2-47d4-9d1d-c33c8d292958') /* Pizza Ricotta e spinaci */,
    ('95325d3d-bbbf-405f-9eb5-da19e15960fd', '960b9adc-b784-41aa-9c26-51db197d7b95') /* Pizza Diavola */,
    ('b81481a2-3ee5-427f-bac3-aad1b94d8c7d', 'c32c9b2b-153a-47b8-87a5-43395218c2b9') /* Pizza Deliziosa */,
    ('ecf9037b-e1ad-4803-b79e-6cf88baaec25', '0c9d2913-ffd6-4365-9b40-36d7953e68e1') /* Pizza Contadina */,
    ('90ef3b1a-3ade-4316-8536-d4ffd9adbb37', '2994e858-4dbf-4ed0-9d24-20a4631995e1') /* Pizza Capricciosa */,
    ('054edc20-c7b5-4547-a6cf-ac38c8ccd63b', 'd511194b-b60d-40ce-8893-4033e3264add') /* Pizza Salsiccia */,
    ('bb25cf4f-6e8d-4488-bd28-4eda14b9ff60', '16f94406-8881-4b1a-9fcc-81e4989524ca') /* Pizza Panna e crudo */,
    ('7cbfcd5a-9c11-418c-9c6a-8497e5d0e970', '6b04756a-19f7-4cc3-8c4b-f4e6572d9959') /* Pizza Patatine */,
    ('04a77f60-172d-44ee-ab2c-5d9e1980ebbb', '8cb56bf3-9ab0-4eb6-a149-9ec5a5e48a11') /* Pizza Quattro formaggi */,
    ('2f421a11-ea3d-4c2b-944d-03b75585ec8e', '10ab89af-481d-4a3c-bb7c-4deaa4761336') /* Pizza Carbonara */,
    ('08ec1621-9017-46cb-9d03-867f6971b97d', '377e735d-42d2-4565-ab10-d70c5a553a73') /* Pizza Principessa */,
    ('4e55030d-5a5b-436d-a9e6-93e195246551', '75a1c2c9-5e6a-4f1b-b2a7-1d1e3338850a') /* Pizza Prosciutto e funghi */,
    ('83820baf-25f4-48ac-85bf-ca30cfc419cc', 'c4fabe03-3f6c-418e-aaf1-8a48daa81c01') /* Pizza Quattro stagioni */,
    ('a67589b0-9ecb-4a8c-b002-b324ce8bf9bf', 'ae1a1894-7d82-4e05-b6a7-b79fff6e409f') /* Pizza Americana */,
    ('def3c8be-f52a-422c-b4fb-5f6ab3bede80', '3b4133fa-d30e-451b-9898-32d361105f5d') /* Pizza Crudaiola */,
    ('b69b89d5-8d0d-4606-954b-8f75af70260c', 'd5965b9d-4cbb-4fdb-8952-8281adb87291') /* Pizza Boscaiola */;

BEGIN TRANSACTION;

-- Ricette attive con peso cotto e impasto al valore di partenza
IF (SELECT COUNT(*)
    FROM @Pizzas p
    JOIN Recipes r WITH (UPDLOCK, HOLDLOCK) ON r.Id = p.RecipeId
    JOIN RecipeIngredients i ON i.RecipeId = r.Id AND i.FoodId = @DoughId
    WHERE r.IsDeleted = 0 AND r.CookedWeightGrams IS NOT NULL AND i.QuantityGrams = @OldDough) <> @Expected
    THROW 50001, 'Ricette pizza con impasto al valore di partenza diverse da 34: nessuna modifica.', 1;

-- Alimenti attivi con valori per 100 g
IF (SELECT COUNT(*)
    FROM @Pizzas p
    JOIN Foods f WITH (UPDLOCK, HOLDLOCK) ON f.Id = p.FoodId
    WHERE f.IsDeleted = 0 AND f.Quantity = 100) <> @Expected
    THROW 50002, 'Alimenti pizza attivi diversi da 34: nessuna modifica.', 1;

-- Grammi di impasto
UPDATE i SET QuantityGrams = @NewDough
FROM RecipeIngredients i
JOIN @Pizzas p ON p.RecipeId = i.RecipeId
WHERE i.FoodId = @DoughId;

-- Peso cotto ed effettivo; UpdatedAt per il pull del telefono
UPDATE r
SET CookedWeightGrams = r.CookedWeightGrams + (@NewDough - @OldDough) * @DoughYield,
    WeightGrams = r.CookedWeightGrams + (@NewDough - @OldDough) * @DoughYield,
    IsNutritionStale = 0,
    NutrientsCalculatedAt = @Now,
    UpdatedAt = @Now
FROM Recipes r
JOIN @Pizzas p ON p.RecipeId = r.Id;

-- Nutrienti totali dagli ingredienti, come RecipeService.RecalculateRecipeAsync (ROUND porta i mezzi per eccesso, Math.Round al pari: scarto massimo 0,01)
UPDATE rn SET Quantity = ROUND(c.Total, 2)
FROM Recipes_Nutrients rn
JOIN (SELECT i.RecipeId, n.NutrientId, SUM(n.Quantity * i.QuantityGrams / 100.0) AS Total
      FROM RecipeIngredients i
      JOIN @Pizzas p ON p.RecipeId = i.RecipeId
      JOIN Foods_Nutrients n ON n.FoodId = i.FoodId
      GROUP BY i.RecipeId, n.NutrientId) c ON c.RecipeId = rn.RecipeId AND c.NutrientId = rn.NutrientId;

-- Alimenti: valori della ricetta per 100 g di pizza cotta
UPDATE fn SET Quantity = ROUND(rn.Quantity * 100.0 / r.WeightGrams, 2)
FROM Foods_Nutrients fn
JOIN @Pizzas p ON p.FoodId = fn.FoodId
JOIN Recipes r ON r.Id = p.RecipeId
JOIN Recipes_Nutrients rn ON rn.RecipeId = r.Id AND rn.NutrientId = fn.NutrientId;

UPDATE f SET UpdatedAt = @Now
FROM Foods f
JOIN @Pizzas p ON p.FoodId = f.Id;

-- Riepilogo dopo la modifica
SELECT r.Name, r.CookedWeightGrams AS Cotto, rn.Quantity AS KcalTotali, fn.Quantity AS Kcal100
FROM @Pizzas p
JOIN Recipes r ON r.Id = p.RecipeId
JOIN Nutrients n ON n.Name = 'Energia'
JOIN Recipes_Nutrients rn ON rn.RecipeId = r.Id AND rn.NutrientId = n.Id
JOIN Foods_Nutrients fn ON fn.FoodId = p.FoodId AND fn.NutrientId = n.Id
ORDER BY r.Name;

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
