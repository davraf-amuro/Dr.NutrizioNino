# Correzioni delle anomalie emerse dalla riscrittura della documentazione

Data: 2026-12-03
Stato: PROPOSTO
Branch: da decidere (proposto: plan/correzioni-anomalie)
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

- [ ] 1. Diario: 201/200 in `DiaryEndpoints.cs` + test di integrazione (POST ripetuto con stesso id → 200, `created: false`)
- [ ] 2. Simulazioni: scala proporzionale in `DailySimulationService.UpdateEntryQuantityAsync` (e metodo di repository se serve) + test (modifico la ricetta dopo l'inserimento, cambio quantità → valori della copia scalati, non della ricetta nuova; sorgente eliminata → 200)
- [ ] 3. Status: messaggio generico + log dell'eccezione in `DatabaseStartupService.cs`
- [ ] 4. Documenti: `docs/endpoint-diary.md`, `docs/endpoint-daily-simulations.md`, `docs/endpoint-status.md` (togliere le note di anomalia, descrivere il comportamento nuovo, versione nel footer)
- [ ] 5. Verifica: `dotnet build Dr.NutrizioNino.sln`, `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes`, `dotnet test`, controllo fine riga
- [ ] 6. Container `api` ricostruito; prova manuale: cambio quantità in una simulazione con ricetta modificata

Fasi 1-3 toccano file disgiunti: eseguibili in parallelo da sub-agenti (sonnet), fase 4 dopo.

## Perimetro negativo

- Nessuna modifica a SPA, MCP, endpoint di servizio, schema DB.
- Nessun cambio di autorizzazione su `retry-database`.
- Nessuna azione "aggiorna dalla ricetta" nelle simulazioni.
- Commit e push solo su richiesta.

## Criteri di verifica

- [ ] POST diario ripetuto → 200 con `created: false`; nuovo → 201
- [ ] Cambio quantità in simulazione usa solo la copia, anche con sorgente eliminata
- [ ] `/status` non contiene più testo di eccezione; eccezione presente nel log
- [ ] Build, format, test con exit 0; fine riga pulito
- [ ] Documenti allineati
