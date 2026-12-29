# Piano: gestione del diario come la sezione Simulazioni
Data: 2026-12-15
Stato: COMPLETATO (2026-12-15) — prova a mano della UI a cura dell'utente
Branch: plan/diario-come-simulazioni
Origine: richiesta utente 2026-12-15 ("gestione del diario come la sezione simulazioni; nella griglia, col nome, solo le calorie come su analisi diario; mi piace cosa vedo con Apri; i confronti dopo").
Agenti paralleli: 2 (Fase 2 BE e Fase 3 FE dopo il contratto della Fase 1)

## Context
Oggi `/diary` mostra un giorno alla volta (selettore data, totali, righe voce con sole kcal). Le Simulazioni hanno: griglia (Nome, Voci, Azioni "Apri") → dettaglio con form "Aggiungi voce" in alto e tabella padre-figlio sezioni → voci con **tutti i nutrienti** in colonna, totale sezione, totale giornata, riga "% Fabbisogno". L'utente vuole lo stesso schema per il diario.
Gap: l'API del diario non espone i nutrienti per voce (solo kcal). Gli snapshot esistono (`DiaryEntryNutrients`): serve un endpoint di lettura, nessuna migrazione.

## Obiettivo
1. `/diary` = **griglia delle giornate** (come `DailySimulationsList`): colonne Giorno (data + giorno della settimana), Kcal (+ % fabbisogno se impostato), Voci, Azioni "Apri". Ricerca/intervallo: ultimi 30 giorni di default con possibilità di caricare un intervallo (dati da `GET diary/days`, già esistente). Pulsante "Nuova giornata" = scelta data → apre il dettaglio (anche vuoto).
2. **Dettaglio giornata** (come `DailySimulationDetail`): header con data + giorno prec./succ. + "Chiudi"; card "Aggiungi voce" in alto (riuso `DiaryEntryForm`: alimento/ricetta, misura, sezione, ora); tabella padre-figlio sezioni → voci con Ora, Nome, Quantità (misura casalinga), tutti i nutrienti, azioni Modifica/✕; totale sezione, totale giornata, "% Fabbisogno" (frecce neutre come nelle simulazioni); voci provvisorie con tag e riconciliazione (`DiaryUnresolvedList` resta sopra la tabella).
3. Confronti: **fuori scope ora**. La pagina `/diary/analysis` resta com'è.

## Contratto API (nuovo, additivo; `GET diary` esistente invariato)
- `GET /api/v1/diary/day?day=YYYY-MM-DD` → `DiaryDayDetailDto { day, entries: DiaryEntryDto[], nutrients: DiaryAnalysisNutrientDto[] (ordine PositionOrder), values: [{ entryId, nutrientId, quantity }], target: DiaryTargetDto | null }`. Solo voci dell'utente del token; `values` dagli snapshot (assenti per le voci provvisorie). 401 senza token.

## Parere nutrizionale
Nessuna nuova decisione di dominio: stessi valori (snapshot), stessa riga "% Fabbisogno" con frecce neutre e fascia ±10% già validate per le simulazioni e per l'analisi. Kcal nella griglia = somma snapshot (come `diary/days`). Nessuna consultazione Coach necessaria.

## Scope
- `src/Dr.NutrizioNino.Api/Models/DiaryModels.cs` — `DiaryDayDetailDto`, `DiaryEntryNutrientValueDto`
- `src/Dr.NutrizioNino.Api/Endpoints/DiaryEndpoints.cs` — `GET diary/day`
- `src/Dr.NutrizioNino.Api/Services/DiaryService.cs` — `GetDayDetailAsync`
- `src/Dr.NutrizioNino.Api/Infrastructure/DrRepository.Diary.cs` — query valori per voce del giorno
- `test/Dr.NutrizioNino.Api.IntegrationTest/` — test DB (valori = snapshot, solo utente) + 401 sulla rotta
- `src/Dr.NutrizioNino.WebVue/src/Interfaces/diary/DiaryDto.ts` — interfacce TS
- `src/Dr.NutrizioNino.WebVue/src/modules/diary/api/diary.api.ts`, `modules/diary/composables/useDiary.ts` (o nuovo `useDiaryDays.ts`), `modules/diary/diaryTotals.ts` (helper puri per totali sezione/giorno, se servono)
- `src/Dr.NutrizioNino.WebVue/src/components/Diary/DiaryDaysList.vue` (nuovo), `DiaryDayDetail.vue` (nuovo); `DiaryEntryRow.vue`, `DiaryDaySelector.vue`, `DiaryTotalsPanel.vue` rimossi se non più usati
- `src/Dr.NutrizioNino.WebVue/src/views/DiaryView.vue` — lista ↔ dettaglio come `DailySimulationsView`
- `src/Dr.NutrizioNino.WebVue/src/components/Diary/DiaryEntryForm.vue` — prop opzionale `sectionId` (preselezione sezione dal "+" della riga sezione), retrocompatibile
- `docs/endpoint-diary.md` — nuovo endpoint

## Fuori scope (perimetro negativo)
- Confronto giornate (dopo), pagina `/diary/analysis` e suoi componenti
- App Android, MCP, sync
- Schema DB / migrazioni / vista
- Componenti Simulazioni (non si toccano; niente estrazione di componenti comuni ora)
- Grafico del giorno

## Fasi
- [x] **Fase 1 — Contratto**: DTO C# + interfacce TS. Dipende da: — · Modello: sessione
- [x] **Fase 2 — Backend**: repository, service, endpoint, test; `dotnet build` + `dotnet test`. Dipende da: 1 · Modello: sessione (sub-agente)
- [x] **Fase 3 — Frontend**: api, composable, `DiaryDaysList`, `DiaryDayDetail`, `DiaryView`; `npm run type-check` + `npm run lint`. Dipende da: 1 · Modello: sessione (sub-agente, parallelo alla 2)
- [x] **Fase 4 — Documentazione**: `docs/endpoint-diary.md`. Dipende da: 2
- [x] **Fase 5 — Verifica**: `/dr-verify-plan` (opus isolato). Dipende da: 2, 3, 4
- [x] **Fase 6 — Commit** sul branch (gate lint + EOL con exit code). Push/merge/deploy solo su richiesta.

## Criteri di accettazione
- [x] `/diary` mostra la griglia delle giornate con Giorno, Kcal, Voci, "Apri"; "Nuova giornata" apre un giorno scelto
- [x] Dettaglio: form in alto, tabella sezioni → voci con tutti i nutrienti, totale sezione, totale giornata, % fabbisogno; modifica/elimina/riconcilia funzionano
- [x] Somma colonne del dettaglio coerente con `diary/totals` dello stesso giorno (scarti solo da arrotondamento)
- [x] `GET diary/day` senza token → 401; mai voci di altri utenti (test)
- [x] `GET diary` e `/diary/analysis` invariati
- [x] Build, test, type-check, lint verdi

## Esito verifica finale (opus, 2026-12-15)
Tutti i file di Scope CORRISPONDONO, nessun file fuori perimetro; build, 324/324 test, type-check, lint, format verdi.
Criteri 1-2 (UI) verificati sul codice, prova a runtime a cura dell'utente.
Divergenze minori corrette: ordine colonne nel piano (Ora, Nome, Quantità); rimossi `getDiaryEntries`/`getDiaryTotals` non più usati nel FE; riga sezione apribile da tastiera (tabindex, Invio/Spazio, aria-expanded).
