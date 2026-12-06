# Piano: peso cotto permanente delle ricette
Data: 2026-12-06
Stato: COMPLETATO (approvato dall'utente il 2026-12-06)
Branch: plan/peso-cotto-ricette, da `plan/import-pizze` (scelta utente)
Collegato a: [.ai/plans/2026-12-06-import-pizze/plan.md](../2026-12-06-import-pizze/plan.md)

## Obiettivo
Il peso cotto di una ricetta sopravvive a ricalcolo, modifica e clonazione, e si può impostare dal web.

**Problema.** Oggi `create_recipe` scrive il peso cotto in `Recipes.WeightGrams`, l'unico peso salvato. Correggere un ingrediente marca le ricette da ricalcolare (`DrRepository.Food.cs:190`); ricalcolo, PUT e clone rimettono la somma dei crudi. La Margherita passerebbe da 362,5 a 425 g e da 232 a circa 197 kcal/100 g. Riguarda le 34 pizze importate, e 15 ingredienti hanno valori incerti da correggere.

## Regola
- Nuova colonna `Recipes.CookedWeightGrams numeric(6,2) NULL`. NULL = nessun peso cotto.
- `WeightGrams` resta il **peso effettivo** letto da tutti: `CookedWeightGrams ?? somma degli ingredienti`. Simulazioni, confronto, dashboard, sync e app Android non cambiano.
- I nutrienti totali dipendono solo dagli ingredienti, mai dal peso cotto.
- Il peso cotto può superare il crudo (pasta e riso assorbono acqua): validazione solo > 0 e ≤ 9999,99.

| Operazione | Effetto sul peso cotto |
|---|---|
| POST, `create_recipe` | salvato se presente |
| PUT | sostituito dal valore inviato; assente o null = rimosso (il PUT sostituisce tutto) |
| Ricalcolo singolo e `recalculate-stale` | conservato |
| Clone | copiato |
| `PATCH {id}/quantity` senza ricalcolo | non toccato: cambia la porzione; un ricalcolo successivo torna alla ricetta intera col suo peso cotto |
| Ricetta creata dal telefono | null, come oggi |

**Scelta: grammi, non percentuale di resa.** La resa si adatterebbe da sola ai cambi di ingredienti, ma introduce arrotondamenti ed è meno immediata di un peso letto sulla bilancia. Se gli ingredienti cambiano, il form web avvisa di ricontrollare il peso cotto.

## Scope
### File da modificare
- [x] `schema-migrations/2026-12-06_recipe-cooked-weight.sql` (nuovo) — colonna, idempotente, con DOWN
- [x] `.ai/plans/2026-12-06-peso-cotto-ricette/backfill-pizze.sql` (nuovo) — peso cotto delle 34 pizze
- [x] `src/Dr.NutrizioNino.Models/Dto/CreateRecipeDto.cs`, `RecipeDetailDto.cs` — campo facoltativo `CookedWeightGrams`
- [x] `src/Dr.NutrizioNino.Api/Models/UpdateRecipeRequest.cs` — stesso campo
- [x] `src/Dr.NutrizioNino.Api/Infrastructure/Models/Recipe.cs`, `Configurations/RecipeConfiguration.cs` — proprietà e tipo colonna
- [x] `src/Dr.NutrizioNino.Api/Infrastructure/DrRepository.Recipe.cs` — dettaglio, `UpdateRecipeAsync`
- [x] `src/Dr.NutrizioNino.Api/Services/RecipeService.cs` — creazione, modifica, ricalcolo; il parametro `finalWeightGrams` sparisce
- [x] `src/Dr.NutrizioNino.Api/Services/SyncService.cs` — solo la chiamata a `CreateRecipeWithIdAsync`
- [x] `src/Dr.NutrizioNino.Api/Validators/` — `UpdateRecipeRequestValidator`, `McpCreateRecipeRequestValidator`, nuovo `CreateRecipeDtoValidator`
- [x] `src/Dr.NutrizioNino.Api/Endpoints/RecipeEndpoints.cs`, `Program.cs` — validatore sul POST, clone
- [x] `src/Dr.NutrizioNino.Api/Mcp/NutrizioNinoTools.cs` — chiamata e descrizioni (via il limite sul ricalcolo)
- [x] `test/Dr.NutrizioNino.Api.IntegrationTest/RecipeFinalWeightDatabaseTest.cs`, `UpdateRecipeValidatorTest.cs`, `McpCreateRecipeValidatorTest.cs`, `CreateRecipeDtoValidatorTest.cs` (nuovo)
- [x] `src/Dr.NutrizioNino.WebVue/src/components/Recipes/RecipeBuilder.vue`, `RecipeDetail.vue`, `Interfaces/recipes/RecipeDetailDto.ts`, `modules/recipes/api/recipes.api.ts`; nuovo `modules/recipes/recipeWeight.ts` (aggiunto dopo la verifica: costanti di arrotondamento comuni)
- [x] `docs/endpoint-recipes.md`, `docs/endpoint-mcp.md`, `docs/architettura.md`; conteggio dei test in `README.md` e `docs/onboarding.md`

### Perimetro negativo
- Non toccherò: app Android e contratto di sync, `RescaleRecipeAsync`, simulazioni, confronto, viste SQL, alimenti.
- **Non risolve:** le pizze salvate come alimenti sono copie; se correggi un ingrediente si aggiorna la ricetta, non l'alimento omonimo.
- Nessun push né PR senza richiesta.

## Fasi

### Fase 1: Migration della colonna
- **Stato**: [x] eseguita due volte con ok dell'utente, exit 0
- **Dipende da**: —
- **Modello**: sessione
- **Precondizione**: modifiche in sospeso di `plan/import-pizze` committate; branch scelto creato
- **File**: `schema-migrations/2026-12-06_recipe-cooked-weight.sql`
- **Operazione**: CREATE
- **Azione**: `ALTER TABLE Recipes ADD CookedWeightGrams numeric(6,2) NULL` se la colonna manca; eseguire lo script sul DB `DrNutrizioNino`. Colonna annullabile: il container attuale continua a funzionare
- **Tool ammessi**: sqlcmd
- **Verifica passo**: colonna presente; una seconda esecuzione non dà errori
- **Su divergenza**: STOP — nota in plan.md

### Fase 2: Backend, MCP e test
- **Stato**: [x] 238 test superati, `dotnet format` exit 0 su API, Models e test. Clone spostato in `RecipeService.CloneRecipeAsync` per poterlo provare
- **Dipende da**: 1
- **Modello**: sessione
- **Precondizione**: regola approvata
- **File**: quelli in `src/Dr.NutrizioNino.Api`, `src/Dr.NutrizioNino.Models`, `test`
- **Operazione**: EDIT, CREATE
- **Azione**: applicare la tabella "Regola". Il POST oggi non valida nulla: con il nuovo campo riceve un validatore con le stesse regole del PUT (nome, ingredienti, peso cotto), quindi un corpo non valido darà `400`
- **Tool ammessi**: dotnet
- **Verifica passo**: test su SQL Server temporaneo per creazione, ricalcolo dopo modifica di un ingrediente, `recalculate-stale`, PUT con e senza valore, PATCH seguito da ricalcolo; build, test e `dotnet format --verify-no-changes` exit 0
- **Su divergenza**: STOP — nota in plan.md

### Fase 3: Web
- **Stato**: [x] type-check, eslint (file toccati, senza `--fix`) e build exit 0; prova nel browser in Fase 4
- **Dipende da**: —
- **Modello**: sonnet — modifica circoscritta, eseguibile in parallelo alla Fase 2
- **Precondizione**: nome del campo fissato: `cookedWeightGrams: number | null`
- **File**: quelli in `src/Dr.NutrizioNino.WebVue`
- **Operazione**: EDIT
- **Azione**: form con campo facoltativo "Peso cotto (g)", peso crudo mostrato accanto, precompilato in modifica e sempre inviato; avviso se gli ingredienti cambiano e il peso cotto è impostato. Dettaglio: il totale ingredienti mostra la somma dei crudi e, se presente, una riga "Peso cotto"
- **Tool ammessi**: npm
- **Verifica passo**: `npm run type-check`, `npm run lint` e build exit 0
- **Su divergenza**: STOP — nota in plan.md

### Fase 4: Deploy locale e dati delle pizze
- **Stato**: [x] dati: 34 pizze su 34; container healthy; `get_recipe` 34/34 = dataset, anche dopo le prove. Browser: dettaglio (425 g crudi, 362,5 g cotti), form precompilato, avviso sugli ingredienti. Margherita ricalcolata dal form (PUT con valori identici): 362,5 g e 839,32 kcal. Il web non ha un pulsante per `recalculate`: quell'endpoint non è stato chiamato sul container, il suo servizio è coperto dai test su SQL Server temporaneo
- **Dipende da**: 2, 3
- **Modello**: sessione
- **Precondizione**: Fasi 1-3 verificate; nessuna correzione del branch `plan/audit-fix-sync` persa nel container
- **File**: `.ai/plans/2026-12-06-peso-cotto-ricette/backfill-pizze.sql`
- **Operazione**: CREATE
- **Azione**: `docker compose up -d --build`; poi script con id da `import-log.json` e pesi da `nutrizionista.md`: imposta `CookedWeightGrams` e, se una ricetta fosse già stata ricalcolata, ripristina anche `WeightGrams` e aggiorna `UpdatedAt` per il telefono. In transazione: se le righe non sono 34, rollback
- **Tool ammessi**: docker, sqlcmd, MCP nutrizionino
- **Verifica passo**: `get_recipe` sulle 34 pizze = dataset; ricalcolo di "Pizza Margherita" → ancora 362,5 g e circa 839 kcal; form e dettaglio provati nel browser
- **Su divergenza**: STOP — nota in plan.md

### Fase 5: Riallinea il documento al codice
- **Stato**: [x] anticipata rispetto alla Fase 4: non dipende dai dati
- **Dipende da**: 4
- **Modello**: sessione
- **Precondizione**: codice definitivo
- **File**: documenti elencati in Scope
- **Operazione**: EDIT
- **Azione**: nuovo campo, regola, validazione del POST; togliere il limite "il ricalcolo riporta il peso al crudo"; footer secondo `doc-versioning`
- **Tool ammessi**: nessuno
- **Verifica passo**: ogni affermazione sul peso ha riscontro nel codice
- **Su divergenza**: STOP — nota in plan.md

## Criteri di verifica finale
- [x] Build, test e format .NET exit 0; type-check, lint e build web exit 0
- [x] Ricalcolo e clone conservano il peso cotto, coperti da test
- [x] Le 34 pizze hanno `CookedWeightGrams` e gli stessi valori per 100 g di oggi
- [x] Una ricetta senza peso cotto si comporta come prima
- [x] Documentazione allineata; verifica isolata con `dr-verify-plan`

## Rischi
- **Branch:** `plan/audit-fix-sync` è andato avanti in un'altra sessione (`8aa69d2`, app Android). Prima del deploy controllo che non abbia nuove modifiche al server o al web; l'allineamento dei branch si fa solo con il tuo ok.
- **Ritorno indietro:** lo script DOWN elimina la colonna e i pesi cotti; `WeightGrams` conserva il valore effettivo.
- Nel frattempo non ricalcolare le pizze; se succede, la Fase 4 ripristina i pesi.

## Verifica isolata
- ⚠️ Divergenza (corretta): l'avviso del form mancava in creazione e dopo una prima correzione del peso cotto. Ora confronta gli ingredienti con quelli presenti all'ultima modifica del campo.
- ⚠️ Divergenza (corretta): documenti senza decisione D26, senza `CreateRecipeDtoValidator` e con il diagramma "Creazione e clone" errato; corrette anche due affermazioni preesistenti di `architettura.md` (indice `FoodIssues`, controllo kcal).
- Validazione: "> 0" del piano è applicato come minimo 0,01, il valore più piccolo della colonna `numeric(6,2)`.
- Non corretti, preesistenti e fuori scope: `PATCH quantity` senza validatore, clone senza metadata `400`, più record in `RecipeDetailDto.cs`, testo "alimento" nel 409 del POST.
- Secondo giro: nessun difetto bloccante. I due punti non verificabili dal subagente (richiedono il database applicativo) sono stati controllati dalla sessione: 238 test su 238 con la configurazione normale, 34 pizze su 34 rilette via MCP.
