# Correzioni delle anomalie emerse dalla riscrittura della documentazione

Data: 2026-12-03
Stato: IN CORSO (approvato dall'utente il 2026-12-10; codice in master eb7f8fb, manca solo la prova a mano della fase 6)
Branch: plan/correzioni-anomalie (worktree isolato del subagente, da origin/master a414269)
Origine: note di esecuzione di `.ai/plans/2026-12-02-riscrittura-documentazione/plan.md`

## Obiettivo

Correggere tre comportamenti dell'API documentati come anomalie, poi allineare i documenti.

## Anomalie e correzione proposta

1. **`POST /diary/entries` risponde sempre 201** (`Endpoints/DiaryEndpoints.cs:83`), anche quando `Created = false` (id già presente, richiesta ripetuta).
   Correzione: stesso schema dell'endpoint di servizio (`Endpoints/ServiceEndpoints.cs:81-83`): 201 se creata, 200 se già esistente. Aggiungere `.Produces<DiaryEntryCreatedDto>(200)`. La SPA usa axios: qualsiasi 2xx va bene, nessun impatto.

2. **`PUT daily-simulations/{id}/entries/{entryId}` ricalcola dalla sorgente attuale** (`Services/DailySimulationService.cs:99-133`): rilegge alimento/ricetta, quindi una modifica successiva della ricetta entra nella simulazione al primo cambio di quantità, e con sorgente eliminata risponde "impossibile ricalcolare". Contraddice la regola "le simulazioni hanno una copia propria".
   Correzione: scalare la copia esistente in proporzione, `Quantity × nuoviGrammi / vecchiGrammi`, senza rileggere la sorgente. Funziona anche con sorgente eliminata (sparisce l'errore). Guardia: vecchi grammi ≤ 0 → errore 422 esplicito.
   Da decidere: serve anche un'azione esplicita "aggiorna dalla ricetta attuale"? Proposta: no in questo piano.

3. **`GET /status` espone `ex.Message` ad anonimi** (`Services/DatabaseStartupService.cs:58,92` → `Endpoints/HealthMapping.cs:42,57`): il messaggio dell'eccezione SQL può contenere nome server, database, utente.
   Correzione: `LastError` con messaggio generico ("Il database non è raggiungibile."), eccezione completa solo nel log strutturato (`logger.LogError(ex, ...)` con placeholder).
   Da decidere: `POST /status/retry-database` è anonimo; lasciarlo così (serve alla SPA prima del login) o limitarlo? Proposta: lasciarlo, fuori scope.

Non è un'anomalia: `usageCount` non conta le simulazioni con ricetta eliminata perché, una volta eliminata la ricetta, `SourceId` è null e la ricetta non esiste più. Nessuna correzione.

## Fasi

- [x] 1. Diario: 201/200 in `DiaryEndpoints.cs` + test di integrazione (POST ripetuto con stesso id → 200, `created: false`) — `DiaryEndpoints.cs:83-85` 201/200 + `.Produces<DiaryEntryCreatedDto>(200)`; test `AddDiaryEntry_RepeatedWithSameId_ReportsCreatedOnlyTheFirstTimeAsync` (livello servizio)
- [x] 2. Simulazioni: scala proporzionale in `DailySimulationService.UpdateEntryQuantityAsync` (e metodo di repository se serve) + test (modifico la ricetta dopo l'inserimento, cambio quantità → valori della copia scalati, non della ricetta nuova; sorgente eliminata → 200) — `DailySimulationService.UpdateEntryQuantityAsync` scala la copia (fattore nuovi/vecchi grammi, 4 decimali), `DrRepository.GetEntryNutrientsAsync` nuovo; vecchi grammi ≤ 0 → 422; 3 test in `EntryCorrectionsDatabaseTest.cs`
- [x] 3. Status: messaggio generico + log dell'eccezione in `DatabaseStartupService.cs` — `LastError = UnreachableMessage` sempre, `LogError`/`LogWarning` con eccezione e placeholder `{ExceptionType}`, `{TimedOut}`
- [x] 4. Documenti: `docs/endpoint-diary.md`, `docs/endpoint-daily-simulations.md`, `docs/endpoint-status.md` (togliere le note di anomalia, descrivere il comportamento nuovo, versione nel footer) — diary v1.3, daily-simulations v1.3, status v1.2
- [x] 5. Verifica: `dotnet build Dr.NutrizioNino.sln`, `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes`, `dotnet test`, controllo fine riga — 2026-12-10: build → 0 (0 errori); format → 0; `dotnet test test/Dr.NutrizioNino.Api.IntegrationTest` → 0 (242/242; nel worktree serve `appsettings.local.json`, copiato solo per il test e rimosso); fine riga pulito
- [ ] 6. Container `api` ricostruito; prova manuale: cambio quantità in una simulazione con ricetta modificata — 2026-12-10: container ricostruito da master eb7f8fb, healthy, `GET /api/v1/status` ok; prova a mano a cura dell'utente

Fasi 1-3 toccano file disgiunti: eseguibili in parallelo da sub-agenti (sonnet), fase 4 dopo.

## Perimetro negativo

- Nessuna modifica a SPA, MCP, endpoint di servizio, schema DB.
- Nessun cambio di autorizzazione su `retry-database`.
- Nessuna azione "aggiorna dalla ricetta" nelle simulazioni.
- Commit e push solo su richiesta.

## Criteri di verifica

- [x] POST diario ripetuto → 200 con `created: false`; nuovo → 201
- [x] Cambio quantità in simulazione usa solo la copia, anche con sorgente eliminata
- [x] `/status` non contiene più testo di eccezione; eccezione presente nel log
- [x] Build, format, test con exit 0; fine riga pulito
- [x] Documenti allineati

## Note di esecuzione (2026-12-10)
- Fasi 1-4 eseguite da un subagente nel worktree `.claude/worktrees/agent-a96b6c3874df8ed0b` (branch `plan/correzioni-anomalie`); il subagente si è fermato a fine sessione prima della verifica. Fase 5 e revisione del diff fatte dall'orchestratore.
- **Parere del nutrizionista** (skill `nutrizionista`): regola corretta con riserva minore. Scala lineare valida per tutti i nutrienti (composizione fissa, i "di cui" scalano coerenti). Crudo/cotto coerente: la copia della ricetta nasce da `Recipe.WeightGrams` (peso cotto se presente), quindi i grammi della voce sono "come mangiati". Riserva: arrotondamento cumulativo a 4 decimali su modifiche ripetute, trascurabile per una simulazione. Non aggiornare la simulazione quando cambia la ricetta è corretto (scenario pianificato); "aggiorna dalla ricetta" resta un'azione esplicita futura.
- Punto aperto (fuori scope, validazione input): `PUT .../entries/{entryId}` non ha un tetto massimo ai grammi (`numeric(6,2)` → max 9999,99); proporre un limite come `CompareRecipesRequestValidator` (10.000 g).
