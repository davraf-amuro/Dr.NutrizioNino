-- ============================================================
-- Indice per contare in quante simulazioni è usata una ricetta
-- Piano: .ai/plans/2026-12-02-ricette-modifica-clona (Fase 1)
-- Data: 2026-12-02
-- Idempotente: si può rieseguire.
-- ============================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_DailySimulationEntries_Source'
      AND object_id = OBJECT_ID('dbo.DailySimulationEntries')
)
BEGIN
    CREATE INDEX IX_DailySimulationEntries_Source
        ON dbo.DailySimulationEntries (SourceType, SourceId);
END;
