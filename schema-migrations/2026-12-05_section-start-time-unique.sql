-- ============================================================
-- Indice univoco sugli orari di inizio delle sezioni attive
-- Piano: .ai/plans/2026-12-05-audit-fix-sync
-- Data: 2026-12-05
--
-- Due sezioni attive con lo stesso orario di inizio renderebbero ambigua la deduzione dall'ora (SectionClock).
-- Il service controlla già il conflitto (400 chiaro); l'indice chiude la race fra due richieste concorrenti.
-- Le sezioni sono globali (nessuna colonna utente): la chiave è il solo StartTime.
-- Indice filtrato: le sezioni senza orario o disattivate non vincolano. Idempotente.
-- ============================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'UX_DailySimulationSections_StartTime' AND object_id = OBJECT_ID('DailySimulationSections'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_DailySimulationSections_StartTime
        ON DailySimulationSections (StartTime)
        WHERE StartTime IS NOT NULL AND IsActive = 1;
GO

-- DOWN:
-- DROP INDEX UX_DailySimulationSections_StartTime ON DailySimulationSections;
