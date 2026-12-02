# Modifica e clonazione delle ricette

Brief: [briefs/20261201-01.md](../../../briefs/20261201-01.md)

Data: 2026-12-02
Stato: COMPLETATO
Branch: plan/alimenti-foto-diario (nessuna scelta indicata in approvazione: branch corrente)
Esecuzione: avviata su richiesta dell'utente il 2026-12-02

## Obiettivo

In `/recipes` l'utente deve poter modificare una ricetta (nome, aggiunta e rimozione ingredienti, grammature) e clonarla per crearne di nuove. Decisione dopo due giri di `/dr-warroom` (2026-12-01): **modifica completa sempre consentita** al proprietario, con avviso "Usata in N simulazioni: restano invariate"; pulsante **Clona** nella lista. Niente broker: ricalcolo sincrono nella stessa transazione del salvataggio.

## Fatti dal codice (verificati)

- API ricette (`Endpoints/RecipeEndpoints.cs`): GET, POST, DELETE, `POST {id}/clone`, recalculate, recalculate-stale, PATCH quantity. **Manca PUT.** POST e clone non hanno validatore esplicito.
- Il clone usa il nome fisso `"<nome> (copia)"`: un secondo clone produce un duplicato (nessun indice univoco su `Recipes.Name`; il POST controlla `IsRecipeNameTakenAsync`, il clone no).
- `RecipeService.RecalculateRecipeAsync` ricalcola `RecipeNutrients` da ingredienti (millisecondi).
- Le simulazioni **copiano** nome e nutrienti (`DailySimulationEntries.SourceName`, `DailySimulationEntryNutrient`, `SnapshotAt`): modificare la ricetta non le cambia. Confronto ricette non persistito. Diario solo alimenti.
- "Usata" = esiste `DailySimulationEntries` con `SourceType = 1` e `SourceId = <RecipeId>`. Nessun indice su `(SourceType, SourceId)` (oggi solo `IX_DailySimulationEntries_SimId`).
- SPA: `views/RecipesView.vue` alterna lista / `RecipeBuilder.vue` (creazione) / `RecipeDetail.vue`; `RecipesList.vue` ha azioni Dettaglio ed Elimina; `modules/recipes/api/recipes.api.ts` senza update e clone; `useRecipes.ts` gestisce lo stato. Liste alimenti e simulazioni hanno già un pulsante "Clona" (pattern da replicare).
- Validatori: `IValidator<T>` in `Api/Validators/`, registrati in `Program.cs`; test xUnit in `test/Dr.NutrizioNino.Api.IntegrationTest/` (es. `DiaryValidatorsTest.cs`).

## Scope

### File da creare
- `schema-migrations/2026-12-02_recipe-usage-index.sql`
- `src/Dr.NutrizioNino.Api/Models/UpdateRecipeRequest.cs`
- `src/Dr.NutrizioNino.Api/Validators/UpdateRecipeRequestValidator.cs`
- `test/Dr.NutrizioNino.Api.IntegrationTest/UpdateRecipeValidatorTest.cs`

### File da modificare
- `src/Dr.NutrizioNino.Api/Endpoints/RecipeEndpoints.cs` (PUT, clone con nome unico)
- `src/Dr.NutrizioNino.Api/Services/RecipeService.cs` (update + ricalcolo, nome unico del clone, conteggio usi)
- `src/Dr.NutrizioNino.Api/Infrastructure/DrRepository.Recipe.cs` (sostituzione ingredienti in transazione, conteggio usi)
- `src/Dr.NutrizioNino.Api/Program.cs` (registrazione validatore)
- `src/Dr.NutrizioNino.Models/Dto/RecipeDetailDto.cs` (campo `UsageCount`)
- SPA: `recipes.api.ts`, `useRecipes.ts`, `RecipesView.vue`, `RecipesList.vue`, `RecipeBuilder.vue`, `Interfaces/recipes/RecipeDetailDto.ts`

### Perimetro negativo
- Simulazioni esistenti: né `SourceName` né nutrienti copiati vengono aggiornati (sono storico)
- Vista `vw_RecipeNutrients` al posto dello snapshot: piano separato, eventuale
- RabbitMQ / broker / `Channel<T>` per i ricalcoli di massa
- Ricette nel diario
- `rowversion` / concorrenza ottimistica: pochi utenti, ultimo salvataggio vince (dichiarato)
- Validatore del POST di creazione: segnalato, non toccato
- Indice univoco su `Recipes.Name`: non introdotto (rischio su dati esistenti); unicità garantita dal servizio
- Nessun commit, nessun deploy dei container

## Fasi

Serie: 1 → 2 → 3 → 4 → 5. (Fase 3 e 4 hanno file disgiunti ma dipendono entrambe dalla 2: eseguite in serie per semplicità, dichiarato.)

### Fase 1: indice per il conteggio degli usi
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sessione
- **Precondizione**: indice `IX_DailySimulationEntries_Source` assente
- **File**: `schema-migrations/2026-12-02_recipe-usage-index.sql`
- **Operazione**: CREATE + comando (sqlcmd)
- **Azione**: `CREATE INDEX IX_DailySimulationEntries_Source ON dbo.DailySimulationEntries (SourceType, SourceId)` idempotente (`IF NOT EXISTS`), con `SET QUOTED_IDENTIFIER ON`; eseguito con `sqlcmd -S localhost -d DrNutrizioNino -E -C -b -f 65001 -i <file>`
- **Tool ammessi**: sqlcmd
- **Verifica passo**: `sys.indexes` mostra l'indice
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 1: <cosa>` in plan.md, non procedere

### Fase 2: backend — PUT, conteggio usi, clone con nome unico
- **Stato**: [x]
- **Dipende da**: 1
- **Modello**: sessione
- **Precondizione**: build verde
- **File**: `UpdateRecipeRequest.cs`, `UpdateRecipeRequestValidator.cs`, `RecipeEndpoints.cs`, `RecipeService.cs`, `DrRepository.Recipe.cs`, `Program.cs`, `RecipeDetailDto.cs`
- **Operazione**: CREATE + EDIT
- **Azione**:
  - `UpdateRecipeRequest(string Name, IList<RecipeIngredientDto> Ingredients)`; validatore: nome obbligatorio, trim, max lunghezza come la colonna; almeno 1 ingrediente, max 100; `FoodId` non vuoto e non duplicato; `QuantityGrams > 0`
  - `PUT /recipes/{id}`: 404 se non esiste; 403 se il chiamante non è il proprietario (stesso schema di DELETE); `ValidationProblem` se il validatore fallisce; 409 se il nome è usato da un'altra ricetta; in una transazione: nome, sostituzione ingredienti, ricalcolo `RecipeNutrients` (riuso della logica di `RecalculateRecipeAsync`), `IsNutritionStale = false`; 422 se un `FoodId` non esiste; restituisce `RecipeDetailDto`
  - `RecipeDetailDto.UsageCount`: numero di voci di simulazione con `SourceType = Recipe` e `SourceId = id`
  - Clone: nome `"<nome> (copia)"`, poi `(copia 2)`, `(copia 3)`… finché libero
  - Log strutturato con `Subject=RecipeId=<id>` sul PUT
- **Tool ammessi**: dotnet
- **Verifica passo**: `dotnet build Dr.NutrizioNino.sln` exit 0
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 2: <cosa>` in plan.md, non procedere

### Fase 3: test del validatore
- **Stato**: [x]
- **Dipende da**: 2
- **Modello**: sonnet (test di un validatore già scritto, pattern in `DiaryValidatorsTest.cs`)
- **Precondizione**: Fase 2 [x]
- **File**: `test/Dr.NutrizioNino.Api.IntegrationTest/UpdateRecipeValidatorTest.cs`
- **Operazione**: CREATE
- **Azione**: casi validi e non validi (nome vuoto, lista vuota, quantità 0, FoodId duplicato/vuoto, oltre il massimo)
- **Tool ammessi**: dotnet
- **Verifica passo**: `dotnet test` verde (118 + nuovi)
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 3: <cosa>` in plan.md, non procedere

### Fase 4: frontend — Modifica e Clona
- **Stato**: [x]
- **Dipende da**: 2
- **Modello**: sessione
- **Precondizione**: Fase 2 [x]
- **File**: `recipes.api.ts`, `useRecipes.ts`, `RecipesView.vue`, `RecipesList.vue`, `RecipeBuilder.vue`, `Interfaces/recipes/RecipeDetailDto.ts`
- **Operazione**: EDIT
- **Azione**:
  - api: `updateRecipe(id, dto)`, `cloneRecipe(id)`
  - `RecipesList`: pulsanti "Modifica" (solo se `isOwner`) e "Clona" nella colonna Azioni, stesso stile delle liste alimenti/simulazioni
  - `RecipeBuilder` in modalità modifica (prop con la ricetta iniziale): nome e ingredienti precompilati, anteprima nutrizionale invariata, titolo e pulsante "Salva modifiche"
  - Se `usageCount > 0`: `n-alert` informativo in cima, testo "Usata in N simulazioni: restano invariate.", in regione `role="status"`
  - Dopo Clona: toast di conferma e apertura della copia in modifica
  - Errori 409/403/422 mostrati con il messaggio del server, come nelle altre pagine
- **Tool ammessi**: npm
- **Verifica passo**: `npm run build` exit 0, `npx eslint .` (senza `--fix`) exit 0
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 4: <cosa>` in plan.md, non procedere

### Fase 5: verifica complessiva
- **Stato**: [x]
- **Dipende da**: 3, 4
- **Modello**: sessione
- **Precondizione**: fasi 1–4 [x]
- **File**: —
- **Operazione**: comando (verifica)
- **Azione**: `dotnet build Dr.NutrizioNino.sln`; `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes`; `dotnet test test/Dr.NutrizioNino.Api.IntegrationTest/Dr.NutrizioNino.Api.IntegrationTest.csproj`; `npm run build`; `npx eslint .`; controllo fine riga (`git ls-files --eol`) sui file toccati
- **Tool ammessi**: dotnet, npm, git
- **Verifica passo**: tutti exit 0
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 5: <cosa>` in plan.md, non procedere

## Criteri di verifica finale
- [x] `PUT /recipes/{id}` con validatore, controllo proprietario, 409 su nome duplicato, ricalcolo nella stessa transazione
- [x] `RecipeDetailDto.UsageCount` valorizzato; indice `IX_DailySimulationEntries_Source` presente
- [x] Clone genera nomi unici; pulsanti Modifica (solo proprietario) e Clona in `/recipes`
- [x] Avviso "Usata in N simulazioni: restano invariate" nel form di modifica
- [x] Simulazioni esistenti invariate (SourceName e nutrienti non toccati)
- [x] build, format, test, build SPA ed eslint con esito riportato
- [x] Nessun commit automatico, nessun deploy

## Prova manuale per l'utente (dopo il deploy, non in questo piano)
Modifica di una ricetta usata in una simulazione → valori ricetta aggiornati, simulazione invariata; Clona due volte → "(copia)" e "(copia 2)".

## Note di esecuzione
- Fase 1: `sqlcmd ... -i schema-migrations/2026-12-02_recipe-usage-index.sql` exit 0, indice presente in `sys.indexes`.
- `dotnet build Dr.NutrizioNino.sln` exit 0; `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes` exit 0; `dotnet test` 131/131 (118 + test del validatore, scritti da subagente sonnet); `npm run build` exit 0; `npx eslint .` exit 0; fine riga puliti (working tree e index).
- Log del PUT: proprietà strutturata `RecipeId` invece di `Subject`. La regola `Subject` vale quando l'utente indica il soggetto dei log, e qui non l'ha indicato (nessun uso di `Subject` nel progetto).
- `UsageCount` conta le **simulazioni distinte** (non le voci), coerente con il testo "Usata in N simulazioni".
- Avvisi CS8602/CS8604 nei metodi nuovi di `DrRepository.Recipe.cs`: stesso schema dei metodi esistenti (DbSet dichiarati nullable nel contesto), non introdotto un pattern nuovo.
- Il pulsante "Modifica" compare solo con `isOwner`; le ricette senza proprietario restano modificabili via API ma non dalla lista. Il pulsante "Elimina" visibile anche ai non proprietari è preesistente (l'API risponde 403): segnalato, non toccato.
- Container non ricostruiti: per provare serve il rebuild di `api` e `fe`.
