-- ============================================================
-- Scheda Sciaudone sul peso ideale: peso attuale facoltativo
-- Piano: .ai/plans/2026-12-29-sciaudone-peso-ideale (Fase 1)
-- Data: 2026-12-29
--
-- Dalla FormulaVersion 3 la scheda si calcola sul peso ideale (richiesti peso ideale e altezza):
-- il peso attuale si copia solo se presente nella misurazione. Le schede storiche lo hanno sempre.
-- Idempotente.
-- ============================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;

IF EXISTS (SELECT 1 FROM sys.columns
           WHERE object_id = OBJECT_ID('SciaudoneCards') AND name = 'WeightKg' AND is_nullable = 0)
    ALTER TABLE SciaudoneCards ALTER COLUMN WeightKg NUMERIC(5, 2) NULL;
GO

-- DOWN (solo se nessuna scheda ha WeightKg NULL):
-- ALTER TABLE SciaudoneCards ALTER COLUMN WeightKg NUMERIC(5, 2) NOT NULL;
