-- ============================================================
-- Peso cotto delle ricette
-- Piano: .ai/plans/2026-12-06-peso-cotto-ricette (Fase 1)
-- Data: 2026-12-06
--
-- CookedWeightGrams = peso finale dopo la cottura, facoltativo. WeightGrams resta il peso effettivo:
-- CookedWeightGrams se presente, altrimenti la somma degli ingredienti. Il ricalcolo conserva il peso cotto.
-- NULL = nessun peso cotto. Idempotente.
-- ============================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;

IF COL_LENGTH('Recipes', 'CookedWeightGrams') IS NULL
    ALTER TABLE Recipes ADD CookedWeightGrams NUMERIC(6, 2) NULL;
GO

-- DOWN:
-- ALTER TABLE Recipes DROP COLUMN CookedWeightGrams;
