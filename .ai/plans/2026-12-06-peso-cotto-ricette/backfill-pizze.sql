-- Peso cotto delle 34 pizze importate (Fase 4). Id da import-log.json, pesi da nutrizionista.md.
-- Richiede schema-migrations/2026-12-06_recipe-cooked-weight.sql.
-- Non sovrascrive un peso cotto già presente: rieseguibile. Se le ricette trovate non sono 34, annulla tutto.
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;

DECLARE @Pizzas TABLE (Id UNIQUEIDENTIFIER PRIMARY KEY, CookedWeightGrams NUMERIC(6, 2) NOT NULL);
INSERT INTO @Pizzas (Id, CookedWeightGrams) VALUES
    ('92f0913d-1d90-49ba-8d02-5ca1a5f79d79', 295.50) /* Pizza Marinara */,
    ('5816fb9e-d2ed-480e-88c6-cd64ae122ba0', 362.50) /* Pizza Margherita */,
    ('e6329a68-1f94-4136-9af9-0c63e81c4eb7', 362.50) /* Pizza Bufalina */,
    ('d24056ff-a38b-4f8b-a410-8d36a5f3c80a', 338.50) /* Pizza Bianca */,
    ('e69288d5-3de4-4f3c-aba2-5d9c0cb703d7', 398.50) /* Pizza Siciliana */,
    ('916b46dd-d7a0-41c2-b1c6-ff01f2a7c356', 394.20) /* Pizza Romana */,
    ('1ade24ef-3c39-4c2d-8ee0-69db180a5423', 416.50) /* Pizza Carciofini */,
    ('c83d718c-cc04-4042-94b2-b2ff002ae5e0', 418.50) /* Pizza Porcini */,
    ('c828878c-62e0-45b6-8357-394fdc43b8d3', 482.50) /* Pizza Vegetariana */,
    ('9be29167-26eb-49b9-9030-73a9da5cc556', 429.00) /* Pizza Al tonno */,
    ('08dd7386-cbee-405f-9035-c53823fd77e2', 447.50) /* Pizza Tonno e cipolla */,
    ('596293d9-72ad-46c4-8fdf-0112735cbf8f', 422.50) /* Pizza Wurstel */,
    ('a57470dc-5f0c-4c2d-8d32-e9ee92a29a2d', 407.00) /* Pizza Caprese */,
    ('a0ea905f-e67c-46db-871e-43250030f85c', 373.50) /* Pizza Frutti di mare */,
    ('db0edca6-8e92-4a6f-9726-8ff06708edbb', 446.80) /* Pizza Bresaola */,
    ('98052ea1-ffdc-466f-9b66-d39324013b7d', 410.50) /* Pizza Pugliese */,
    ('fabc95a8-cf82-4c11-a5ad-17bf98d76c84', 435.00) /* Pizza Tirolese */,
    ('b59897a1-d569-4905-842e-62560415d665', 466.80) /* Pizza Parmigiana */,
    ('fa4b7a06-a726-4494-a3d1-747200658e64', 441.00) /* Pizza Ricotta e spinaci */,
    ('95325d3d-bbbf-405f-9eb5-da19e15960fd', 407.50) /* Pizza Diavola */,
    ('b81481a2-3ee5-427f-bac3-aad1b94d8c7d', 478.50) /* Pizza Deliziosa */,
    ('ecf9037b-e1ad-4803-b79e-6cf88baaec25', 492.50) /* Pizza Contadina */,
    ('90ef3b1a-3ade-4316-8536-d4ffd9adbb37', 477.50) /* Pizza Capricciosa */,
    ('054edc20-c7b5-4547-a6cf-ac38c8ccd63b', 437.50) /* Pizza Salsiccia */,
    ('bb25cf4f-6e8d-4488-bd28-4eda14b9ff60', 392.00) /* Pizza Panna e crudo */,
    ('7cbfcd5a-9c11-418c-9c6a-8497e5d0e970', 452.50) /* Pizza Patatine */,
    ('04a77f60-172d-44ee-ab2c-5d9e1980ebbb', 367.80) /* Pizza Quattro formaggi */,
    ('2f421a11-ea3d-4c2b-944d-03b75585ec8e', 404.20) /* Pizza Carbonara */,
    ('08ec1621-9017-46cb-9d03-867f6971b97d', 459.50) /* Pizza Principessa */,
    ('4e55030d-5a5b-436d-a9e6-93e195246551', 458.50) /* Pizza Prosciutto e funghi */,
    ('83820baf-25f4-48ac-85bf-ca30cfc419cc', 452.50) /* Pizza Quattro stagioni */,
    ('a67589b0-9ecb-4a8c-b002-b324ce8bf9bf', 487.00) /* Pizza Americana */,
    ('def3c8be-f52a-422c-b4fb-5f6ab3bede80', 449.50) /* Pizza Crudaiola */,
    ('b69b89d5-8d0d-4606-954b-8f75af70260c', 427.00) /* Pizza Boscaiola */;

BEGIN TRANSACTION;

IF (SELECT COUNT(*) FROM Recipes r WITH (UPDLOCK, HOLDLOCK) JOIN @Pizzas p ON p.Id = r.Id WHERE r.IsDeleted = 0) <> 34
    THROW 50001, 'Ricette pizza trovate diverse da 34: nessuna modifica.', 1;

-- WeightGrams torna al peso cotto se un ricalcolo lo aveva riportato al crudo; UpdatedAt cambia solo in quel caso (pull del telefono)
UPDATE r
SET UpdatedAt = CASE WHEN r.WeightGrams <> p.CookedWeightGrams THEN SYSUTCDATETIME() ELSE r.UpdatedAt END,
    WeightGrams = p.CookedWeightGrams,
    CookedWeightGrams = p.CookedWeightGrams
FROM Recipes r
JOIN @Pizzas p ON p.Id = r.Id
WHERE r.CookedWeightGrams IS NULL;

DECLARE @Updated INT = @@ROWCOUNT;
COMMIT;
PRINT CONCAT('Pizze aggiornate: ', @Updated, ' su 34');
