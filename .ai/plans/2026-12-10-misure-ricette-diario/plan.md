# Piano: misure casalinghe e ricette nel diario (fase 1)
Data: 2026-12-10
Stato: COMPLETATO (2026-12-10) — prova a mano della Fase 7 a cura dell'utente
Branch: plan/misure-ricette-diario
Origine: richiesta utente 2026-12-10 ("ricette = distinta base, alimenti = materia prima; 1 cucchiaio di ovomaltina proteica = 20 g; diario con alimenti e ricette"), parere del nutrizionista e warroom (ARCH, BE, UI, UX, DBADMIN) nella stessa sessione.
Agenti paralleli: 2

## Obiettivo
1. Ogni alimento e ogni ricetta può avere **misure casalinghe** proprie ("cucchiaio = 20 g", "misurino = 30 g").
2. Il diario accetta **alimenti e ricette**, con quantità espressa in misura ("2 cucchiai") o in grammi; salva misura usata e grammi risolti.
3. Il diario diventa **storico stabile**: nutrienti fotografati (snapshot) alla registrazione; modificare un alimento o una ricetta non riscrive più il passato.

## Decisioni prese
- Food e Recipe restano entità separate (niente "Item" unificato: costo su sync, Room, MCP, FE senza beneficio in fase 1) — warroom unanime.
- Misure **per alimento/ricetta**, mai conversioni globali; raso/colmo = misure distinte; nessuna densità ml↔g; grammi della misura definiti dall'utente — nutrizionista.
- La porzione dell'etichetta (`servingSize`) diventa una misura dell'alimento proposta all'import — nutrizionista.
- Ricetta nel diario: grammi "come mangiati", scala su `WeightGrams` (peso cotto se presente) — nutrizionista.
- Voce del diario con `FoodId?` / `RecipeId?` **con FK** (`ON DELETE SET NULL`) e CHECK "non entrambi"; voce provvisoria = entrambi null — ARCH, BE, DBADMIN.
- Snapshot nutrienti in tabella figlia `DiaryEntryNutrients(EntryId, NutrientId, Quantity)`; la vista `vw_DiaryDailyTotals` somma gli snapshot — DBADMIN.
- Calcolo dei nutrienti in **un servizio C#** (`ItemNutrientCalculator`), non in una vista SQL — utente 2026-12-10.
- **Android in fase 2**; in fase 1 il sync accetta i campi nuovi come opzionali e le app vecchie non perdono dati (`AppJson { ignoreUnknownKeys = true }` verificato in `Dtos.kt:9-10`) — utente 2026-12-10.
- Nome in UI: **"misura"** (non "porzione", non "unità") per non confonderla con le unità di misura globali — UI.
- Autorizzazione delle misure = regola di modifica dell'alimento/ricetta (con proprietario: solo il proprietario; catalogo senza proprietario: utente autenticato), come `FoodEndpoints.cs:149-151`.

## Modello dati (migrazione `schema-migrations/2026-12-10_portion-measures-diary-snapshot.sql`)
- `PortionMeasures(Id uniqueidentifier PK, FoodId uniqueidentifier NULL FK Foods ON DELETE CASCADE, RecipeId uniqueidentifier NULL FK Recipes ON DELETE CASCADE, Name nvarchar(50) NOT NULL, Grams decimal(7,2) NOT NULL CHECK (Grams > 0), DisplayOrder int NOT NULL DEFAULT 0, UpdatedAt datetime2 NOT NULL)`
  - `CHECK ((FoodId IS NULL) <> (RecipeId IS NULL))`
  - `UNIQUE (FoodId, Name) WHERE FoodId IS NOT NULL`, `UNIQUE (RecipeId, Name) WHERE RecipeId IS NOT NULL`
- `FoodDiaryEntries` + colonne: `RecipeId uniqueidentifier NULL FK Recipes ON DELETE SET NULL`, `MeasureId uniqueidentifier NULL FK PortionMeasures ON DELETE SET NULL`, `MeasureQuantity decimal(6,2) NULL`, `MeasureLabel nvarchar(50) NULL` (copia del nome, resta leggibile se la misura sparisce), `NutrientsSnapshotAt datetime2 NULL`
  - `CHECK (NOT (FoodId IS NOT NULL AND RecipeId IS NOT NULL))`
  - `CHECK ((MeasureId IS NULL AND MeasureQuantity IS NULL) OR MeasureQuantity > 0)` — `MeasureId` può tornare null per cancellazione: label e quantità restano
- `DiaryEntryNutrients(EntryId uniqueidentifier FK FoodDiaryEntries ON DELETE CASCADE, NutrientId uniqueidentifier FK Nutrients, Quantity decimal(12,4) NOT NULL, PK (EntryId, NutrientId))`
- Backfill (stessa transazione): per ogni voce con `FoodId` non nullo, `INSERT ... SELECT` con la formula attuale della vista (`fn.Quantity * d.Grams / NULLIF(f.Quantity,0)`), `NutrientsSnapshotAt = SYSUTCDATETIME()`
- `vw_DiaryDailyTotals` riscritta: `SUM(den.Quantity)` da `DiaryEntryNutrients` join `FoodDiaryEntries` (`IsDeleted = 0`), stesse colonne (`UserId, Day, NutrientId, Total`): nessun cambio in `DiaryDailyTotal.cs`
- Indice `IX_FoodDiaryEntries_UserId_EatenAt` se assente (verifica con `db-schema` prima)
- Sezione `-- DOWN:` commentata come le migrazioni precedenti

## Regole del servizio (diario)
- Inserimento/modifica con `FoodId` o `RecipeId` → snapshot ricalcolato dalla sorgente con `ItemNutrientCalculator`:
  - alimento: `fn.Quantity × grams / food.Quantity`
  - ricetta: `rn.Quantity × grams / recipe.WeightGrams`; se `IsNutritionStale` → ricalcolo della ricetta prima
- Misura indicata → `grams = MeasureQuantity × measure.Grams` calcolato **sul server** (il client può inviare i grammi solo senza misura); la misura deve appartenere all'alimento/ricetta della voce; `MeasureLabel` copiato.
- Cambio della sola quantità (stessa sorgente) → snapshot ricalcolato dalla sorgente (scelta: la modifica di una voce è una nuova registrazione; l'azione "ricalcola dalla sorgente" esplicita per le voci non toccate è fase 2).
- Voce provvisoria (nessuna sorgente) → nessuno snapshot; la riconciliazione (`DiaryService.cs:63-112`) crea lo snapshot.
- Limiti: `grams` 0 < g ≤ 5000 (oggi `decimal(7,1)`), `MeasureQuantity` 0 < q ≤ 100; validatori `IValidator<T>`.
- Le kcal della singola voce (`DrRepository.Diary.cs:132-140`) vengono dallo snapshot.
- Sync push (`SyncDiaryChange`): campi nuovi opzionali `RecipeId`, `MeasureId`, `MeasureQuantity`; se una voce esistente ha `RecipeId` e il telefono (app vecchia) invia la modifica senza `RecipeId` e senza `FoodId`, il server **conserva** `RecipeId` (non la trasforma in provvisoria). Nutrienti mai accettati dal client.
- Sync pull (`SyncDiaryEntryDto`): campi nuovi opzionali `RecipeId`, `MeasureLabel`, `MeasureQuantity`, `Kcal?`; `FoodName` resta il nome mostrato (alimento o ricetta) → l'app vecchia vede la voce di ricetta come provvisoria con il nome giusto.

## Scope
### File da creare
- `schema-migrations/2026-12-10_portion-measures-diary-snapshot.sql`
- `src/Dr.NutrizioNino.Api/Infrastructure/Models/PortionMeasure.cs`, `DiaryEntryNutrient.cs` + `Configurations/*Configuration.cs`
- `src/Dr.NutrizioNino.Api/Services/ItemNutrientCalculator.cs`, `PortionMeasureService.cs`
- `src/Dr.NutrizioNino.Api/Endpoints/PortionMeasureEndpoints.cs`
- `src/Dr.NutrizioNino.Api/Models/PortionMeasureModels.cs`; `Validators/PortionMeasureRequestValidator.cs`
- Test: `ItemNutrientCalculatorTest.cs` (Unit), `PortionMeasureValidatorTest.cs` (Unit), `DiarySnapshotDatabaseTest.cs`
- FE: `components/Common/ItemPicker.vue`, `components/Common/MeasureInput.vue`, `components/Measures/MeasuresEditor.vue`, `modules/measures/` (api + composable), `Interfaces/measures/`
- `docs/endpoint-measures.md`

### File da modificare
- `Infrastructure/Models/FoodDiaryEntry.cs`, `Food*.cs`/`Recipe.cs` (navigazioni), `DrNutrizioNinoContext*.cs`, `Configurations/FoodDiaryEntryConfiguration.cs`
- `Services/DiaryService.cs`, `Infrastructure/DrRepository.Diary.cs`, `Models/DiaryModels.cs`, `Validators/Diary*Validator.cs`, `Endpoints/DiaryEndpoints.cs` (+ `GET diary/items`: alimenti + ricette con misure e ultima misura usata)
- `Services/SyncService.cs`, `Models/SyncModels.cs`, `Validators/Sync*Validator.cs`
- `Services/FoodDraftService.cs`, `Models/FoodDraft.cs`, `Mcp/NutrizioNinoTools.cs` (misure in `preview_food`/`create_food`/`update_food`/`get_food`/`get_recipe`; `servingSize` → misura proposta "porzione (etichetta)")
- `Program.cs` (DI, validatori, endpoint)
- FE: `components/Diary/DiaryEntryForm.vue`, `DiaryEntryRow.vue`, `modules/diary/*`, `Interfaces/diary/DiaryDto.ts`, `components/Foods/FoodDetail.vue`, `components/Recipes/RecipeDetail.vue`
- Docs: `endpoint-diary.md`, `endpoint-foods.md`, `endpoint-recipes.md`, `endpoint-sync.md`, `endpoint-mcp.md`, `endpoint-units-of-measures.md` (riga 5: le "porzioni" sono ora le misure per alimento), `architettura.md`
- `.claude/skills/dr-inbox-alimenti` (se legge la porzione: proporla come misura) — solo se necessario, da verificare

### Perimetro negativo
- Nessuna modifica all'app Android (`src/Dr.NutrizioNino.Android/`): fase 2.
- Nessuna ricetta annidata, nessuna densità ml↔g, nessun tool MCP per il diario, nessuna azione "ricalcola dalla sorgente": fase 2.
- Simulazioni giornaliere invariate (il riuso di `ItemNutrientCalculator` e di `ItemPicker` lì è fase 2).
- `UnitsOfMeasures` e `UnitConversions` invariate.
- Commit e push solo su richiesta.

## Fasi

### Fase 1: Migrazione DB
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sessione
- **Azione**: leggere con `db-schema` `vw_DiaryDailyTotals`, indici di `FoodDiaryEntries`; scrivere la migrazione (sezione Modello dati), eseguirla con `sqlcmd` sul DB di sviluppo; verificare che i totali di 3 giorni campione siano **identici** prima e dopo (query salvata nel piano)
- **Verifica passo**: totali invariati; vincoli presenti; `sqlcmd` exit 0
- **Su divergenza**: STOP — `⚠️ Divergenza Fase 1` in plan.md

### Fase 2: Entità EF e misure (backend)
- **Stato**: [x]
- **Dipende da**: 1
- **Modello**: sessione
- **Azione**: entità e configurazioni; `PortionMeasureService` + endpoint `GET/POST foods/{id}/measures`, `GET/POST recipes/{id}/measures`, `PUT/DELETE measures/{id}` con autorizzazione del proprietario; validatore (nome 1-50, grammi 0 < g ≤ 5000); test
- **Verifica passo**: `dotnet build` 0; test nuovi verdi

### Fase 3: Diario con ricette, misure e snapshot (backend)
- **Stato**: [x]
- **Dipende da**: 2
- **Modello**: sessione
- **Azione**: `ItemNutrientCalculator` (+ test Unit); `DiaryService` (regole sopra); DTO e validatori; `GET diary/items`; sync push/pull con campi opzionali e conservazione di `RecipeId`; test DB (snapshot da alimento, da ricetta con peso cotto, misura → grammi, storico stabile dopo modifica dell'alimento, app vecchia che modifica una voce di ricetta)
- **Verifica passo**: `dotnet test` verde (suite completa)

### Fase 4: MCP e import da etichetta
- **Stato**: [x]
- **Dipende da**: 2
- **Modello**: sonnet
- **Azione**: misure in draft/preview/create/update/get; `servingSize` → misura proposta; skill `dr-inbox-alimenti` aggiornata solo se serve
- **Verifica passo**: test esistenti del FoodDraft verdi + test nuovo "perServing crea misura"

### Fase 5: Frontend
- **Stato**: [x]
- **Dipende da**: contratto API delle fasi 2-3 (può partire in parallelo alla Fase 3 sui DTO definiti qui)
- **Modello**: sonnet
- **Azione**: `MeasuresEditor` in `FoodDetail` e `RecipeDetail`; `ItemPicker` (gruppi Alimenti/Ricette, tipo come testo) e `MeasureInput` (quantità passo 0,25 + misura, "g" sempre presente, "= 40 g" con `aria-live`) in `DiaryEntryForm`; riga del diario "2 cucchiai (40 g)"; ultima misura usata come predefinita
- **Verifica passo**: `npm run build` 0, `npx eslint .` 0

### Fase 6: Documentazione
- **Stato**: [x]
- **Dipende da**: 3, 4, 5
- **Modello**: sonnet
- **Azione**: docs elencati in Scope, footer con versione e ora

### Fase 7: Verifica e prova a mano
- **Stato**: [x]
- **Dipende da**: 1-6
- **Azione**: build, format, test, FE build/eslint, fine riga; container `api` ricostruito; prova: ricetta "Ovomaltina proteica", misura "cucchiaio = 20 g", diario "2 cucchiai" → 40 g e nutrienti corretti; modifica dell'alimento Ovomaltina → diario di ieri invariato
- **Verifica passo**: tutti i criteri sotto

### Fase 8: Verifica finale isolata
- **Stato**: [x]
- **Modello**: opus — skill `dr-verify-plan`

Parallelismo: Fase 4 e Fase 5 dopo la Fase 2, in parallelo alla Fase 3 (file disgiunti); `Program.cs` lo tocca solo l'orchestratore. Su Copilot e Codex: serie.

## Note di esecuzione (2026-12-10)
- Diario svuotato su richiesta dell'utente prima della migrazione: 4 voci di test cancellate logicamente (`IsDeleted = 1`, così il sync le toglie anche dal telefono). Il confronto dei totali prima/dopo è quindi saltato; la vista nuova è stata provata in transazione con rollback.
- Fasi 1-3 eseguite da un subagente (opus). Migrazione `2026-12-10_portion-measures-diary-snapshot.sql` eseguita con `sqlcmd ... -I` (indici filtrati), idempotente; backfill di 144 righe in `DiaryEntryNutrients`.
- ⚠️ Divergenza Fase 1: `FK_FoodDiaryEntries_Measure` senza `ON DELETE SET NULL` (SQL Server rifiuta percorsi a cascata multipli). `DrRepository.DeleteMeasureAsync` azzera `MeasureId` delle voci e ne aggiorna `UpdatedAt` prima di cancellare la misura; etichetta e quantità restano.
- Misure lette con endpoint dedicati (`GET foods|recipes/{id}/measures`): `FoodInfo`/`RecipeDetailDto` non estesi.
- `PortionMeasure` non sincronizzata (fase 2 Android); `SyncTimestampInterceptor` aggiorna `UpdatedAt` della sorgente al cambio di una misura.
- Voce con sorgente cancellata modificata nei grammi: web → 400; sync con nome → diventa provvisoria e conserva lo snapshot vecchio.
- Verifiche Fasi 1-3: `dotnet build Dr.NutrizioNino.sln -c Release` → 0; `dotnet format Dr.NutrizioNino.sln --verify-no-changes` → 0; `dotnet test` → 0 (293/293).
- Fase 5 (subagente sonnet): `ItemPicker`, `MeasureInput`, `MeasuresEditor`, `useDiaryItems` (sostituisce `useDiaryFoodOptions`, cancellato), `formatMeasure`; `npm run build` → 0, `npx eslint .` → 0. Limiti noti (fase 2): riconciliazione delle provvisorie solo con alimenti; errori 400 del diario mostrati col testo generico di `useAsyncState`.
- Fase 4 (subagente sonnet): `FoodDraft.Measures`, misura proposta "porzione (etichetta)" da `servingSize` (saltata se esiste già una misura con stesso peso o nome), misure create dopo il salvataggio dell'alimento (errori → `measureWarnings`, l'alimento resta), `get_food`/`get_recipe`/`create_recipe` con misure (`McpRecipeDetail`). 6 test Unit; `dotnet test` → 0 (299/299). ⚠️ Divergenza: la skill `dr-inbox-alimenti` è in `~/.claude/skills/` (fuori dal repo), aggiornata lì. Nessun test automatico del collegamento `create_food` → misure.
- Fase 6 (subagente sonnet): `endpoint-measures.md` v1.0 (nuovo), `endpoint-diary.md` v1.4, `endpoint-sync.md` v1.1, `endpoint-mcp.md` v1.7, `endpoint-foods.md` v1.5, `endpoint-recipes.md` v1.5, `endpoint-units-of-measures.md` v1.2, `architettura.md` v1.4 (D27 sostituisce D12). Note: `measureId` solo nel push del sync, non nel pull; nessun tool MCP per aggiungere misure a una ricetta (si fa dalla web app).
- Fase 7 (orchestratore, codice integrato): `dotnet build Dr.NutrizioNino.sln -c Release` → 0; `dotnet format Dr.NutrizioNino.sln --verify-no-changes` → 0; `dotnet test test/Dr.NutrizioNino.Api.IntegrationTest -c Release --no-build` → 0 (299/299); WebVue `npm run build` → 0, `npx eslint .` → 0; index senza CRLF. `docker compose up -d --build api fe` → 0, entrambi healthy (necessario: la migrazione era già sul DB). Prova a mano (Ovomaltina proteica, cucchiaio 20 g, 2 cucchiai = 40 g, storico invariato) a cura dell'utente.

### Verifica finale (Fase 8, opus) — esito 1: NON completabile
- ⚠️ Divergenza: sync con misura non valida ricade su `grams` non validati → `CK_FoodDiaryEntries_Grams` → 500 sul batch.
- ⚠️ Divergenza: `PUT` dei grammi su voce con snapshot e sorgente cancellata non aggiorna lo snapshot (`DiaryService` r.325); doc diceva 400. Decisione orchestratore: **scalare lo snapshot in proporzione** (come le simulazioni), stesso comportamento nel sync.
- ⚠️ Divergenza: riga del diario "2 cucchiaio (40 g)" senza plurale. Decisione orchestratore: formato **"2 × cucchiaio (40 g)"**.
- ⚠️ Divergenza: `architettura.md` senza righe T del warroom, limiti noti incompleti, r.190 imprecisa; footer skill `dr-inbox-alimenti` non aggiornato.
- Minori da correggere: costanti duplicate (BE `MaxGrams`, FE 100/5000/50/0.25), `DeleteMeasureAsync` non atomico e con `DateTime.UtcNow`, ricalcolo ricetta che salva a metà modifica della voce, nome duplicato in concorrenza → 500, `ItemPicker`/`MeasureInput` in `components/Common` dipendenti dal dominio, filtro indici EF mancante.
- Criterio "totali identici prima/dopo": **non applicabile per decisione dell'utente** (diario di test svuotato prima della migrazione).
- Scope ampliato (file necessari non elencati): `DrRepository.Sync.cs`, `DrRepository.Measures.cs`, `SyncTimestampInterceptor.cs`, `FoodDraftCalculator.cs`, `FoodDraftValidator.cs`, FE `DiaryUnresolvedList.vue`, `DiaryView.vue`, `DiaryItemDto.ts`, `core/utils/formatMeasure.ts`, test `EntryCorrectionsDatabaseTest.cs`, `FoodDraftCalculatorTest.cs`.

### Correzioni dopo la verifica (2026-12-10)
- Backend (subagente opus): ripiego sui grammi validato in sync (singola modifica `rejected`, batch intatto); snapshot scalato in proporzione per voci senza sorgente; `Models/MeasureLimits.cs` unica fonte di `MaxGrams`/`MaxMeasureQuantity`; `DeleteMeasureAsync` atomico con orario da `TimeProvider`; `EnsureRecipeFreshAsync` prima di modificare la voce (corretto un bug: `UpdateRecipeAsync` fa `ChangeTracker.Clear()` e la modifica della voce andava persa); violazione dell'indice univoco → 409; `HasFilter` sugli indici EF. 3 test nuovi.
- Frontend e docs (subagente sonnet): "2 × cucchiaio (40 g)"; `modules/measures/measureLimits.ts`; `ItemPicker` → `components/Diary/`, `MeasureInput` → `components/Measures/`; `endpoint-diary.md` v1.5, `endpoint-sync.md` v1.2, `architettura.md` v1.5 (T8-T10, limiti noti, riga 190); footer della skill `dr-inbox-alimenti` v1.1. Il `44px` resta (nessun token di area di tocco nel progetto, scostamento preesistente in altri 5 componenti).
- Scope ampliato anche con: `Models/MeasureLimits.cs`, `Services/PortionMeasureService.cs`, `Configurations/FoodDiaryEntryConfiguration.cs`, `modules/measures/measureLimits.ts`.
- Verifiche integrate: `dotnet build Dr.NutrizioNino.sln -c Release` → 0; `dotnet format Dr.NutrizioNino.sln --verify-no-changes` → 0; `dotnet test` → 0 (302/302); `npm run build` → 0; `npx eslint .` → 0; index senza CRLF; container `api` e `fe` ricostruiti.

## Criteri di verifica finale
- [x] Migrazione eseguita; ~~totali del diario identici prima/dopo~~ non applicabile: diario di test svuotato su richiesta dell'utente prima della migrazione
- [x] Misure CRUD per alimento e ricetta; nome unico per sorgente; autorizzazione del proprietario
- [x] Diario: inserimento di alimento e di ricetta, in grammi o in misura; grammi calcolati dal server
- [x] Snapshot: modificare un alimento/ricetta non cambia i totali dei giorni già registrati
- [x] Voci provvisorie: senza snapshot finché non riconciliate; poi con snapshot
- [x] Sync: app vecchia non perde `RecipeId`; pull con campi nuovi opzionali
- [x] MCP: porzione dell'etichetta proposta come misura
- [x] FE: "2 × cucchiaio (40 g)", selettore unificato, ultima misura predefinita
- [x] `dotnet build`, `dotnet format ... --verify-no-changes`, `dotnet test` exit 0; `npm run build`, `npx eslint .` exit 0; fine riga pulito
- [x] Docs aggiornati

## Fase 2 del progetto (non in questo piano)
App Android (Room, NutrientMath, EntryEditorScreen, selettore e misure), ricette annidate (semilavorati, no cicli, max 2-3 livelli), azione "ricalcola dalla sorgente", tool MCP diario, riuso di calcolatore e selettore nelle simulazioni, avviso quando cambia molto il peso finale di una ricetta con misure.

## Esito verifica finale (giro 2, opus, 2026-12-10)
- Completabile: SÌ. Nessun problema bloccante o importante; build, format, test (302/302), `npm run build`, `npx eslint .`, fine riga: exit 0. Prova a mano: NON VERIFICABILE (a cura dell'utente).
- Minori corretti subito dall'orchestratore: `endpoint-diary.md` v1.6 (formato "2 × cucchiaio" ovunque), `endpoint-measures.md` v1.1 (solo creazione e modifica aggiornano `UpdatedAt` della sorgente), minimo 0,1 g per i grammi del diario (`DIARY_GRAMS_MIN` in `measureLimits.ts`); `npm run build` → 0, `npx eslint .` → 0; container `fe` ricostruito.
- Minori rinviati (fase 2): letterali "5000"/"1-50" nelle descrizioni OpenAPI e MCP da agganciare a `MeasureLimits`; `GetDiaryItemsAsync` legge tutte le misure invece di quelle delle sorgenti visibili; `MeasuresEditor` visibile anche ai non proprietari nel dettaglio ricetta (scrittura → 403); voce di una ricetta cancellata logicamente conserva `RecipeId` (da gestire nel pull Android); token di area di tocco e `--color-border` (scostamenti preesistenti).

Piano 2026-12-10-misure-ricette-diario verificato. Tutti i criteri soddisfatti.