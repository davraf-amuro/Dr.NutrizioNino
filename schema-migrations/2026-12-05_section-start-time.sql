-- ============================================================
-- Orario di inizio delle sezioni dei pasti
-- Piano: .ai/plans/2026-12-05-sezioni-orario (Fase 1)
-- Data: 2026-12-05
--
-- La sezione di un pasto si deduce dall'ora locale: la sezione attiva con l'orario di inizio
-- più alto <= ora; prima della prima sezione si "gira" su quella con l'orario più alto.
-- Stessa regola nel server (SectionClock) e nell'app Android (SectionPicker).
-- NULL = sezione mai dedotta automaticamente. Idempotente.
-- ============================================================
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;

IF COL_LENGTH('DailySimulationSections', 'StartTime') IS NULL
    ALTER TABLE DailySimulationSections ADD StartTime TIME(0) NULL;
GO

-- Valori iniziali scelti dall'utente (2026-12-05); solo dove l'orario non è già impostato
UPDATE s SET StartTime = v.StartTime
FROM DailySimulationSections s
JOIN (VALUES
    (N'Colazione',      CAST('05:00' AS TIME(0))),
    (N'Spuntino',       CAST('10:00' AS TIME(0))),
    (N'Pranzo',         CAST('12:00' AS TIME(0))),
    (N'Merenda',        CAST('16:00' AS TIME(0))),
    (N'Cena',           CAST('19:00' AS TIME(0))),
    (N'Pasto notturno', CAST('22:30' AS TIME(0)))
) AS v(Name, StartTime) ON LTRIM(RTRIM(s.Name)) = v.Name COLLATE Latin1_General_CI_AI
WHERE s.StartTime IS NULL;
GO

-- DOWN:
-- ALTER TABLE DailySimulationSections DROP COLUMN StartTime;
