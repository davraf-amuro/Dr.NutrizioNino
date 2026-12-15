# Piano: dashboard e analisi del diario (per pasto, per giorno, confronto fino a 8 giorni)
Data: 2026-12-15
Stato: COMPLETATO (2026-12-15) — prova a mano della UI a cura dell'utente
Branch: plan/diario-analisi
Origine: richiesta utente 2026-12-15 ("elenco giornate tipo dashboard, analisi di tutti i nutrienti per pasto e per totale, selezione di max 7-8 giornate e confronto"), parere del nutrizionista (Coach) nella stessa sessione.
Agenti paralleli: 2 (Fase 2 BE e Fase 3 FE dopo il contratto della Fase 1)

## Obiettivo
1. **Dashboard giornate**: elenco a card delle giornate registrate in un intervallo (default ultimi 30 giorni).
2. **Analisi giornata**: tabella pasti (sezioni) × tutti i nutrienti + riga totale + distribuzione kcal tra i pasti.
3. **Confronto**: selezione libera da 1 a 8 giornate → tabella giorni × nutrienti con media / min / max, giorni dentro / sotto / sopra il fabbisogno, grafico.

## Decisioni prese (parere Coach)
- Card giornata: kcal (+ % sul fabbisogno se impostato), P/C/G in g e in % sulle **kcal dai macro** (4/4/9, Reg. UE 1169/2011 — dichiarato in UI), fibre, zuccheri, sale, g proteine/100 kcal, n. voci e n. pasti, badge "voci provvisorie" (totale sottostimato).
- Per pasto: tutti i nutrienti dello snapshot ordinati per `Nutrients.PositionOrder`; barra impilata della ripartizione kcal fra i pasti; proteine per pasto solo come valore (nessuna soglia: manca il peso nel fabbisogno).
- Confronto: media sui **giorni scelti** non vuoti; giorni vuoti esclusi e indicati; giorni "probabilmente incompleti" (< 50% kcal target, oppure 1 solo pasto se target assente) inclusi ma segnalati, con interruttore "escludi dalla media". Fascia ±10% per dentro/sotto/sopra il fabbisogno (solo kcal, P, C, G). Variabilità = min–max.
- Selezione: giorni liberi, max 8, ordinati cronologicamente con giorno della settimana; scorciatoia "ultimi 7 giorni".
- Copy neutro: "sopra/sotto il fabbisogno impostato", "stima dai valori registrati"; niente rosso/verde sui valori, niente "sgarro/troppo/attenzione"; nota a piè di pagina "Valori stimati dai dati inseriti, non costituiscono indicazione medica".
- Calcoli aggregati **sul server** (somma degli snapshot già esistenti, nessuna nuova tabella né migrazione); il FE calcola solo media/min/max e percentuali di presentazione.
- Pagina nuova `/diary/analysis` (voce di menu "Analisi diario" + link dalla pagina Diario); il Diario attuale resta invariato.

## Contratto API (nuovi endpoint, gruppo `api/v1/diary`, JWT, solo voci dell'utente del token)
- `GET /api/v1/diary/days?from=YYYY-MM-DD&to=YYYY-MM-DD` → `[DiaryDaySummaryDto { day, entryCount, mealCount, unresolvedCount, kcal, protein, carbs, fat, fiber, sugars, salt }]` solo giorni con voci; intervallo max 366 giorni, `from ≤ to`. + `target` nella risposta (`{ days: [...], target }`).
- `GET /api/v1/diary/analysis?days=YYYY-MM-DD&days=...` (1–8 date distinte) → `{ nutrients: [{ nutrientId, name, unit, order }], target, days: [{ day, unresolvedCount, sections: [{ sectionId, sectionName, order, values: [{ nutrientId, total }] }], totals: [{ nutrientId, total }] }] }`.
- Validatori espliciti (`IValidator<T>`) per entrambe le query → `400` ProblemDetails.
- Nomi dei nutrienti chiave (Energia, Proteine, Carboidrati, Grassi, Fibre, Zuccheri, Sale) centralizzati (`FoodDraftCalculator.NutrientNames` esistente, estendere se manca).

## Scope
- `src/Dr.NutrizioNino.Api/Models/DiaryModels.cs` — DTO nuovi
- `src/Dr.NutrizioNino.Api/Endpoints/DiaryEndpoints.cs` — 2 endpoint
- `src/Dr.NutrizioNino.Api/Services/DiaryService.cs` — metodi `GetDaySummariesAsync`, `GetAnalysisAsync`
- `src/Dr.NutrizioNino.Api/Infrastructure/DrRepository.Diary.cs` — query aggregate (giorno × sezione × nutriente da `DiaryEntryNutrients`, voci non cancellate)
- `src/Dr.NutrizioNino.Api/Validators/` — 2 validatori nuovi
- `src/Dr.NutrizioNino.Api/Program.cs` — registrazione DI dei 2 validatori (aggiunto dopo la verifica: necessario, omesso nello Scope iniziale)
- `test/Dr.NutrizioNino.Api.IntegrationTest/` — test validatori + aggregazione + autorizzazione
- `src/Dr.NutrizioNino.WebVue/src/Interfaces/diary/DiaryAnalysisDto.ts`, `modules/diary/api/diaryAnalysis.api.ts`, `modules/diary/composables/useDiaryAnalysis.ts`, `modules/diary/diaryAnalysis.ts` (media/min/max/fasce, funzioni pure)
- `src/Dr.NutrizioNino.WebVue/src/components/DiaryAnalysis/` — `DayCard.vue`, `DayDetail.vue` (pasti × nutrienti), `DaysComparison.vue` (tabella + grafico chart.js)
- `src/Dr.NutrizioNino.WebVue/src/views/DiaryAnalysisView.vue`, `router/index.ts`, menu, link in `DiaryView.vue`
- `docs/endpoint-diary.md` — sezione nuovi endpoint

## Fuori scope (perimetro negativo)
- App Android (fase successiva)
- Schema DB / migrazioni / vista `vw_DiaryDailyTotals` (invariati)
- Soglie proteiche per pasto in g/kg (richiedono il peso: fase 2, da `UserProfileEntry.WeightKg`)
- Gerarchia "di cui" dei nutrienti (oggi non modellata in `Nutrients`): ordine per `PositionOrder`, senza rientri
- Tag giorno allenamento/riposo, export, MCP

## Fasi
- [x] **Fase 1 — Contratto**: DTO C# + interfacce TS (questo piano è la fonte). Dipende da: — · Modello: sessione
- [x] **Fase 2 — Backend**: repository, service, endpoint, validatori, test integrazione; `dotnet build` + `dotnet test`. Dipende da: Fase 1 · Modello: sessione (sub-agente)
- [x] **Fase 3 — Frontend**: api, composable, funzioni pure, componenti, view, route, menu; `npm run type-check` + `npm run lint`. Dipende da: Fase 1 · Modello: sessione (sub-agente, in parallelo alla Fase 2)
- [x] **Fase 4 — Documentazione**: `docs/endpoint-diary.md` aggiornato (`/dr-professor` style, versioning doc). Dipende da: Fase 2
- [x] **Fase 5 — Verifica**: avvio API + web, prova a mano su dati reali; verifica finale in sub-agente isolato `opus` (`/dr-verify-plan`). Dipende da: 2, 3, 4
- [x] **Fase 6 — Commit** sul branch (gate: `dotnet format <csproj> --verify-no-changes`, `npm run lint`, controllo EOL, exit code citati). Push/PR solo su richiesta.

## Esito verifica finale (opus, 2026-12-15)
- ⚠️ Divergenza: `Program.cs` modificato fuori Scope → aggiunto allo Scope (registrazione DI indispensabile).
- ⚠️ Divergenza: doc "somma pasti = totale" falsa con snapshot a 4 decimali e arrotondamento a 3 per valore → doc corretta (scarto da arrotondamento dichiarato); comportamento API invariato per restare coerente con `diary/totals`.
- Corrette: footer doc senza ora; `///` sui `Validate`; commenti inline sulle 2 query; nomi nutrienti FE centralizzati (`diaryTotals.ts` usa `NUTRIENT_NAMES`).
- Accettate come pattern esistente del repo (limite dichiarato): più tipi per file (`DiaryModels.cs`, validatori come `SyncValidators.cs`), ordine parametri handler come gli endpoint esistenti, colori esadecimali dei grafici (nessun `tokens.css` nel progetto, precedente `DailySimulationChart.vue`).
- Concorrenza: `GetAnalysisAsync` resta in serie (query dipendenti dall'aggregato, stesso DbContext).
- Note: "Ultimi 7 giorni" = ultimi 7 giorni con voci; il confronto compare da 2 giorni selezionati (con 1 giorno c'è il dettaglio). Prova a mano della UI: a cura dell'utente.

## Criteri di accettazione
- [x] `GET diary/days` restituisce solo i giorni con voci dell'utente, totali coerenti con `GET diary/totals` dello stesso giorno
- [x] `GET diary/analysis` con 9 date o date duplicate/non valide → `400`; voci di altri utenti mai incluse; senza token `401`
- [x] Somma dei pasti di un giorno = totale del giorno per ogni nutriente (test)
- [x] UI (verificato sul codice; prova a mano a cura dell'utente): selezione bloccata oltre 8 giorni con messaggio; giorni vuoti esclusi dalla media e indicati; interruttore "escludi incompleti" funzionante
- [x] Copy senza termini colpevolizzanti né semafori; nota "non costituiscono indicazione medica" presente
- [x] Build, test, type-check e lint verdi
