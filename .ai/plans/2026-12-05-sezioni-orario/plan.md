# Piano: orario di inizio delle sezioni dei pasti, regola unica server + app
Data: 2026-12-05
Stato: COMPLETATO (2026-12-05) — controllo orario duplicato verificato solo nel codice (richiede DB); prova sul telefono a carico dell'utente
Branch: plan/app-android (stesso branch dell'app Android, non ancora committato)
Collegato a: [.ai/plans/2026-12-04-app-android/plan.md](../2026-12-04-app-android/plan.md)

## Obiettivo
Oggi la sezione del pasto si deduce dall'ora con due regole diverse e scritte nel codice: il server (`DiarySectionNames.ForHour`, 4 fasce legate ai nomi Colazione/Pranzo/Spuntino/Cena) e l'app Android (`SectionPicker`, parole chiave). Divergono in metà delle fasce; "Merenda" e "Pasto notturno" non sono mai proposte. Si passa a **un orario di inizio per sezione**, salvato nel DB, modificabile dalla pagina Sezioni, usato con la **stessa regola** da server e app.

## Regola (unica)
Fra le sezioni **attive con orario**: si sceglie quella con l'orario di inizio più alto ≤ ora locale del pasto. Se nessuna (es. 02:00, prima della prima sezione) → quella con l'orario più alto (giro di mezzanotte: il pasto notturno copre 22:30–05:00). Nessuna sezione con orario → nessuna sezione dedotta (server) / prima sezione per ordine di visualizzazione (app, solo come proposta modificabile).

## Valori iniziali (scelti dall'utente, 2026-12-05)
| Sezione | Inizio |
|---|---|
| Colazione | 05:00 |
| Spuntino | 10:00 |
| Pranzo | 12:00 |
| Merenda | 16:00 |
| Cena | 19:00 |
| Pasto notturno | 22:30 |

## Scope
- `schema-migrations/2026-12-05_section-start-time.sql` — colonna `StartTime time(0) NULL` su `DailySimulationSections`, valori iniziali per nome; eseguita con sqlcmd
- API: `DailySimulationSection` + configurazione; `SimulationSectionDto` / `CreateSimulationSectionDto` / `UpdateSimulationSectionDto` con `StartTime` (TimeOnly?); `DailySimulationSectionService` e endpoint (validazione: orario duplicato fra sezioni attive → 400); nuova regola pura `SectionClock.Pick(...)` che sostituisce `DiarySectionNames`; `DiaryService.ResolveSectionAsync` la usa
- Contratto sync: `SyncLookupsDto.Sections` diventa `IList<SyncSectionDto>(Id, Name, DisplayOrder, StartTime)` (l'app non è ancora rilasciata)
- Web Vue: pagina Sezioni con campo orario (crea/modifica), interfaccia TS
- Android: DTO, Room (versione DB 2 con migrazione che aggiunge la colonna), `SectionPicker` riscritto con la stessa regola, test
- Test .NET: regola (fasce, giro di mezzanotte, sezioni senza orario o inattive), validazione orario duplicato

### Perimetro negativo
Non tocco: simulazioni giornaliere (oltre al DTO condiviso delle sezioni), photodrop, MCP, `ci.yml`, `tools/`. Nessun commit senza richiesta.

## Fasi
### Fase 1: Migration
- **Stato**: [x]
- **Azione**: script idempotente, `UPDATE` per nome (CI) dei 6 valori; eseguito sul DB di sviluppo
- **Verifica**: `SELECT Name, StartTime` → 6 valori attesi

### Fase 2: Backend + contratto + web
- **Stato**: [x]
- **Dipende da**: 1
- **Modello**: sessione
- **Azione**: come Scope (API, sync, Vue, test)
- **Verifica**: build 0 errori, test verdi, `dotnet format --verify-no-changes` exit 0, `npm run lint` + `npm run build` exit 0

### Fase 3: Android
- **Stato**: [x]
- **Dipende da**: contratto della Fase 2 (in parallelo al resto)
- **Modello**: agente dedicato (solo `src/Dr.NutrizioNino.Android/`)
- **Azione**: come Scope
- **Verifica**: `gradlew assembleDebug testDebugUnitTest` exit 0

## Criteri di verifica finale
- [x] Stesse sezioni proposte da server e app per le ore 04:00, 05:00, 10:45, 12:00, 15:59, 16:00, 18:15, 19:00, 22:30, 02:00
- [x] "Merenda" e "Pasto notturno" proposte nelle loro fasce
- [ ] Orario modificabile dalla pagina Sezioni e ricevuto dal telefono al sync successivo (da provare sul telefono)
- [x] Build, test, format e lint con exit 0; fine riga LF
