# Piano: correzioni dall'audit funzionale (web + Android), poi documentazione
Data: 2026-12-05
Stato: COMPLETATO (2026-12-06)
Branch: plan/audit-fix-sync (da master; a fine lavoro PR verso master e cancellazione del branch)

## Obiettivo
Richiesta utente: commit, audit di web e Android con due agenti, e "quando sei certo che tutto funziona" `/dr-professor` per ricostruire tutta la documentazione, OpenAPI compreso. Esito degli audit: entrambi **"funziona con riserve"**, con nessun problema bloccante o alto. Le correzioni sotto chiudono le riserve; la documentazione arriva dopo.

## Correzioni

### Server (.NET) — agente A
| # | Problema (audit) | Correzione |
|---|---|---|
| S1 | Paginazione del pull con `Skip(page*500)`: una riga modificata fra due pagine fa scalare le altre e una può non arrivare mai (`DrRepository.Sync.cs` 52-53, 82-83, 113-114) | Cursore keyset su `(UpdatedAt, Id)`: query `cursor` opzionale, risposta con `nextCursor` (stringa opaca, null sull'ultima pagina). `page` resta accettato per compatibilità ma, con `cursor`, è ignorato. Confronto su Guid tradotto in SQL (stesso ordinamento dell'`ORDER BY`) |
| S2 | Finestra di race sul `serverTime`: una transazione con `UpdatedAt` < `serverTime` ma commit successivo sfugge (`SyncService.cs` 31, 51) | `serverTime` dei pull = ora − margine (`SyncLimits.ServerTimeMarginSeconds = 5`); la sovrapposizione è innocua (upsert idempotenti) |
| S3 | Orario delle sezioni unico solo nell'applicazione | Migration `schema-migrations/2026-12-05_section-start-time-unique.sql`: indice univoco filtrato su `StartTime` (`WHERE StartTime IS NOT NULL AND IsActive = 1`), applicata subito con sqlcmd dopo un controllo dei duplicati esistenti |
| S4 | `EnableSensitiveDataLogging` + `LogTo(Console)` sempre attivi in `OnConfiguring` (parametri SQL nei log) | Attivi solo in Development |

Test: integrazione per il keyset (pagine stabili con una riga modificata a metà), per il margine di `serverTime` e per l'indice.

### App Android (Kotlin) — agente B
| # | Problema (audit) | Correzione |
|---|---|---|
| A1 | La seconda copia di una ricetta con lo stesso nome viene rifiutata dal server; troncando a 50 caratteri il suffisso "(copia)" sparisce | Nome proposto univoco rispetto alle ricette locali, senza distinguere maiuscole/minuscole: "(copia)", "(copia 2)", ...; tronca la base prima del suffisso; controllo del nome già esistente anche al salvataggio |
| A2 | Ricetta locale rifiutata = ricetta "morta" | Ricetta mai arrivata al PC e rifiutata: azione "Elimina" (solo locale) e possibilità di correggerla e reinviarla |
| A3 | Editor ricetta: stesso alimento due volte, peso > 9999,99 g, > 100 ingredienti → rifiuto del server | Stesso alimento → somma delle quantità; limiti controllati in `canSave` con messaggio |
| A4 | Grammi del diario non validati (server: 0,1–5000) | Limiti in `parseGrams`/`canSave` con messaggio nell'editor |
| A5 | Last-write-wins e orologi sfasati: una correzione subito dopo un pull può sparire (`SyncEngine.kt:304` + `SyncService.cs:178`) | Alla modifica locale `modifiedAt = max(ora del telefono, modifiedAt noto della voce + 1 ms)`: la modifica di una versione già vista vince sempre su quella versione |
| A6 | Pull con `page` → cursore | `SyncApi`/`pullPages` usano `cursor`/`nextCursor` (contratto di S1); `since` = `serverTime` della prima pagina, come oggi |
| A7 | Un dato non leggibile blocca tutto il giro senza dire quale | Errore con tipo ed `id` della riga nel log (mai il token) |
| A8 | Contatore "N pasti inviati" impreciso | Conta solo le voci davvero tolte dall'outbox |

Test unitari: nome della copia, limiti, `modifiedAt` monotono, cursore.

### Contratto condiviso (fissato prima, così A e B lavorano in parallelo)
- Request: `GET api/v1/sync/{foods|recipes|diary}?since=<ISO>&cursor=<string>` (senza cursor = prima pagina)
- Response: `SyncPageDto<T>(Items, Page, HasMore, ServerTime, NextCursor)`; `NextCursor` = `"<UpdatedAt ISO 8601 UTC con 7 decimali>|<Id>"` dell'ultima riga, null se `HasMore = false`
- `ServerTime` già con il margine di S2

### Aggiunta dalla prova sul telefono (2026-12-06, richiesta utente, approvata)
| # | Richiesta | Correzione |
|---|---|---|
| A9 | "Devo poter cancellare una ricetta non sincronizzata" (oggi solo le rifiutate) | `deleteRejectedRecipe` → `deleteUnsyncedRecipe`: ammessa per ricette `isLocal` mai arrivate al PC (`pending` oppure rifiutate). Eseguita sotto il mutex di `SyncEngine`, così non si cancella una ricetta mentre un giro la sta inviando (altrimenti tornerebbe col pull successivo). Pulsante "Elimina dal telefono" anche per le ricette "da inviare", con conferma. Test unitario sulla regola |

- **Stato A9**: [x] — gradlew assembleDebug testDebugUnitTest lint exit 0 (50 test, 4 nuovi in `RecipeUnsyncedTest`); dotnet format exit 0; npm run lint exit 0; EOL index pulito

File: `AppRepository.kt`, `SyncEngine.kt` (esposizione del mutex), `RecipesScreens.kt`, `Entities.kt`, `NutrizioNinoApp.kt` (cablaggio), test. Lavoro in un worktree su `plan/audit-fix-sync` (la cartella principale è sul branch `plan/import-pizze` di un'altra sessione, non va toccata). Poi gradle build/test/lint, commit, push sulla PR #5, nuovo APK.

## Fuori perimetro (motivato)
- `eatenAt` senza offset accettato: lo mandano già con offset sia il frontend sia l'app; riguarda solo client esterni
- Warning EF sul filtro globale di `Food` verso i figli: l'audit lo giudica non rischioso
- `ChangeTracker.Clear()` in `UpdateRecipeAsync`: nessun chiamante ha modifiche in sospeso
- `docs/endpoint-service.md` obsoleto: lo rifà `/dr-professor` nella fase 5

## Fasi
### Fase 1: Server (agente A, sonnet) — file: `src/Dr.NutrizioNino.Api/**`, `test/**`, `schema-migrations/**`
- **Stato**: [x] — dotnet build/test (204/204)/format exit 0; migration UX_DailySimulationSections_StartTime applicata; sezioni globali; cursore SyncCursor "yyyy-MM-ddTHH:mm:ss.fffffffZ|id"
- **Verifica**: `dotnet build` e `dotnet test` exit 0; `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes` exit 0; migration applicata
### Fase 2: App Android (agente B, sonnet, in parallelo) — file: `src/Dr.NutrizioNino.Android/**`
- **Stato**: [x] — gradle assembleDebug testDebugUnitTest lint exit 0, 46 test (12 nuovi); nessuna migrazione Room (rifiutata = isLocal && !pending && lastError)
- **Verifica**: `gradlew assembleDebug testDebugUnitTest lint` exit 0
### Fase 3: Integrazione
- **Stato**: [x] — 2026-12-06: prova dal telefono riuscita (sync, pasto, copie, limite grammi, A9 "Elimina dal telefono"); container ricostruiti su v1.3.0, /api/v1/status 200 diretto e via proxy
- Ricostruzione dei container (`docker compose up -d --build api fe`, poi `docker restart nginx-proxy` se il proxy torna a puntare al container sbagliato); prova GET con cursore; nuovo APK da reinstallare sul telefono
- **Verifica**: `/api/v1/status` 200; utente: sincronizzazione dal telefono riuscita
### Fase 4: Ri-audit rapido mirato alle correzioni (un agente, sola lettura)
- **Stato**: [x] — verdetto "funziona" (2 note basse: rilettura righe per il margine di 5 s, arrotondamento grammi < 0,005 g non raggiungibile)
- **Verifica**: verdetto "funziona"
### Fase 5: Documentazione — `/dr-professor`
- **Stato**: [x] — commit ec03991: 4 documenti nuovi, 14 aggiornati, OpenAPI 113 operazioni con summary/description + Transformers/AddSecurity.cs (schemi Bearer/DeviceKey/ServiceKey); nessun documento OpenAPI esportato nel repo (generato a runtime)
- Ricostruzione di tutta la documentazione (`docs/`, README, guida dell'app Android) e dell'OpenAPI (summary/description degli endpoint, documento esportato se il progetto ne prevede uno); segue la soglia del piano della skill
### Fase 6: Gate di push, PR verso master, merge, cancellazione del branch
- **Stato**: [x] — 2026-12-06 merge su master insieme a import-pizze e peso-cotto (piano `2026-12-06-tutto-su-master`): dotnet test 238/238, gradle exit 0, format/lint exit 0; branch cancellato. prova A9 e logging chiusi dall'utente
- **Verifica**: comandi del gate con exit 0 citati; CI verde; solo `master` rimasto

## Criteri di verifica finale
- [x] Test API e Android verdi; lint verdi
- [x] Prova reale dal telefono dopo la reinstallazione
- [x] Ri-audit con verdetto "funziona"
- [x] Documentazione e OpenAPI rigenerate
- [x] Merge su master, nessun altro branch

## Verifica a freddo (dr-verify-plan, opus) — 2026-12-05
Nessuna affermazione dei documenti DIVERGENTE (10 confermate).
- ⚠️ Divergenza: manca il test di integrazione dell'indice univoco `UX_DailySimulationSections_StartTime` (richiesto a riga 19); i test su DB passano senza verificare nulla se SQL Server non risponde, anche quello del margine `serverTime` che non ha bisogno del DB
- ⚠️ Divergenza: `logging` — `SyncEngine.kt` `readRow` usa interpolazione nel `Log.w`
- ⚠️ Divergenza: `code-organization` R1 — `RecipeRules.kt` (RecipeRules + GramsRules), `AppRepository.kt` (`SaveRecipeResult`), `Daos.kt` (`RecipeIdName`)
- ⚠️ Divergenza: `no-hardcoded-values` — messaggi con 9999,99 e 0,1–5000 in `RecipeRules.kt`, letterale in `RecipesScreens.kt`, `"AdminOnly"` duplicato in `AddSecurity.cs`
- Fuori perimetro, preesistente: `tools/dr-mcp-dbschema` modificato nel working tree (binari locali) — non incluso nei commit

### Chiusura delle divergenze (commit 47ce9c9 + successivo; ri-verifica opus)
- ✅ Test indice univoco: `SectionStartTimeUniqueIndexTest.cs` (la configurazione EF delle sezioni non era registrata: ora lo è, coerente con lo schema reale; `IsActive` con `HasSentinel(true)`); margine `serverTime` in `SyncServerTimeTest.cs` (unitario); test su DB con avviso "SALTATO" se SQL Server manca (xUnit 2.9.3 senza skip dinamico)
- ✅ `code-organization` R1 sui tre tipi citati; violazioni R1 preesistenti in `Daos.kt`/`AppRepository.kt` fuori perimetro
- ✅ `no-hardcoded-values`: messaggi da `Config`, `AuthPolicies.AdminOnly` unico
- ✅ `logging` in `SyncEngine.kt` `readRow`: eccezione dichiarata nel codice (`android.util.Log` non ha placeholder) — accettata dall'utente il 2026-12-06 ("lascia")
- Verifiche: `dotnet build` exit 0; `dotnet test` 206/206 exit 0; `dotnet format ... --verify-no-changes` exit 0; `gradlew testDebugUnitTest lint` exit 0 (46 test)
