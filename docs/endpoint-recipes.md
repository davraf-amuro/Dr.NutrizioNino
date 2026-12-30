# Endpoint group: Recipes

## 1. Introduzione

Il gruppo `Recipes` gestisce le ricette, cioè alimenti composti da più ingredienti. Espone elenco e dettaglio, creazione, **modifica** (nome, ingredienti e peso cotto), eliminazione, **clonazione**, confronto fra ricette, ricalcolo dei valori nutrizionali e riscalamento del peso complessivo.

- **Route base:** `api/v1/recipes`
- **Tag Scalar:** `Recipes`
- **File di mapping:** `Endpoints/RecipeEndpoints.cs`
- **Versione API:** v1

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `RecipeEndpoints` | Mapping, controlli di ownership e di nome, risposte `ProblemDetails` |
| `UpdateRecipeRequestValidator` | Validatore esplicito del body di `PUT {id}`; contiene le regole comuni a creazione e modifica |
| `CreateRecipeDtoValidator` | Validatore esplicito del body di `POST`, con le stesse regole |
| `CompareRecipesRequestValidator` | Validatore esplicito del body di `POST compare` |
| `RecipeDashboardFilterValidator`, `DashboardPageValidator` | Validatori espliciti del filtro per nome e della paginazione della dashboard |
| `RecipeService` | Logica applicativa: dashboard, dettaglio, creazione, modifica, clonazione, confronto, ricalcolo, riscalamento |
| `DrRepository` (`DrRepository.Recipe.cs`) | Accesso dati EF Core; modifica e creazione in transazione |
| `Recipe`, `RecipeIngredient`, `RecipeNutrient`, `RecipeDashboardInfo` | Entità e proiezioni EF Core |
| `RecipeDetailDto`, `UpdateRecipeRequest`, `CreateRecipeDto`, `RescaleRecipeRequest`, `CompareRecipesRequest` | DTO di richiesta e risposta |
| `RecipeDashboardFilter`, `DashboardPage`, `PagedResult` | Modelli del filtro, della pagina richiesta e della risposta paginata |

I valori nutrizionali di una ricetta sono calcolati dagli ingredienti (quantità × nutrienti dell'alimento ÷ 100) e memorizzati, arrotondati a 2 decimali. Quando un ingrediente cambia, la ricetta diventa *stale*: `recalculate-stale` ricalcola in blocco tutte le ricette in questo stato. Una ricetta obsoleta viene ricalcolata anche quando è registrata o corretta nel diario, compreso il push della sincronizzazione.

**Peso effettivo e peso cotto.** `cookedWeightGrams` è il peso finale dopo la cottura, facoltativo (colonna `Recipes.CookedWeightGrams`, `NULL` = non indicato). `weightGrams` è il peso effettivo: il peso cotto se presente, altrimenti la somma degli ingredienti (unica eccezione: dopo `PATCH {id}/quantity` è il peso della porzione, fino al ricalcolo). Il peso cotto non cambia i nutrienti totali, solo i valori per 100 g; può superare il crudo (pasta e riso assorbono acqua).

| Operazione | Effetto sul peso cotto |
|---|---|
| `POST`, tool MCP `create_recipe` | salvato se presente |
| `PUT {id}` | sostituito dal valore inviato; assente o `null` = rimosso |
| `recalculate`, `recalculate-stale` | conservato |
| `clone` | copiato |
| `PATCH {id}/quantity` con `recalculate = false` | non toccato: cambiano `weightGrams` e nutrienti; un ricalcolo successivo torna alla ricetta intera |
| ricetta creata dal telefono (sync) | `null` |

**Misure casalinghe e diario.** Una ricetta può avere misure proprie ("fetta = 120 g"), gestite con `GET/POST recipes/{id}/measures` e `PUT/DELETE measures/{id}` (vedi `endpoint-measures.md`); `RecipeDetailDto` non le contiene. Una ricetta si registra nel diario in grammi o in misura (vedi `endpoint-diary.md`): i grammi sono "come mangiati" e i nutrienti della voce sono calcolati sul peso effettivo, cioè sul peso cotto se presente. Il diario fotografa i nutrienti alla registrazione, quindi modificare la ricetta **non cambia** i giorni già registrati. Le misure hanno grammi fissi, scelti dall'utente: se il peso finale della ricetta cambia molto, vanno riviste a mano (un avviso automatico è previsto nella fase 2).

**Ricette e simulazioni.** Le simulazioni di giornata (`daily-simulations`) hanno una copia propria di nome e nutrienti della ricetta (`SourceName` e `DailySimulationEntryNutrient`): modificare una ricetta con `PUT {id}` **non cambia** le simulazioni già create. Il dettaglio riporta `usageCount`, il numero di simulazioni distinte che contengono la ricetta, usato dalla UI per avvisare prima della modifica. Anche cambiare la quantità di una voce di simulazione (`PUT daily-simulations/{id}/entries/{entryId}`) scala la copia in proporzione, senza rileggere la ricetta (vedi `endpoint-daily-simulations.md`).

## 3. Descrizione endpoint

| Metodo | URL | Auth | Descrizione | Parametri | Risposta |
|--------|-----|------|-------------|-----------|----------|
| GET | `/api/v1/recipes/dashboard` | anonima | Elenco dashboard ordinato per nome; con token valorizza `isOwner` | `name` (query, opzionale, match parziale senza distinzione di maiuscole, massimo 50 caratteri); senza nome restituisce tutte le ricette | `200` lista dashboard (anche vuota) · `400` nome troppo lungo |
| GET | `/api/v1/recipes/dashboard/page` | anonima | Una pagina della dashboard (griglia della pagina Ricette), ordinata per nome e poi per id | Query: `page` (da 1 a 1000000, default 1), `pageSize` (1–100, default 15), `name` opzionale | `200` `{ items, totalCount, page, pageSize }` · `400` pagina o nome non validi |
| GET | `/api/v1/recipes/{id}` | anonima | Dettaglio con ingredienti, nutrienti e `usageCount` | `id` (route, Guid) | `200` `RecipeDetailDto` · `404` |
| POST | `/api/v1/recipes/compare` | JWT | Confronta da 2 a 3 ricette riportando i nutrienti alla quantità indicata (sola lettura) | body `{ items: [{ recipeId, quantityGrams }] }` | `200` `RecipeComparisonDto` · `400` · `401` · `404` |
| POST | `/api/v1/recipes` | JWT | Crea una ricetta; il proprietario è il chiamante | body `CreateRecipeDto` | `200` `RecipeDetailDto` · `400` · `401` · `409` |
| PUT | `/api/v1/recipes/{id}` | JWT | Sostituisce nome, ingredienti e peso cotto e ricalcola i nutrienti nella stessa transazione | `id` (route, Guid), body `UpdateRecipeRequest` | `200` `RecipeDetailDto` · `400` · `401` · `403` · `404` · `409` · `422` |
| DELETE | `/api/v1/recipes/{id}` | JWT | Cancellazione logica della ricetta (`IsDeleted`); ingredienti e nutrienti restano nel DB | `id` (route, Guid) | `200` · `401` · `403` |
| POST | `/api/v1/recipes/{id}/clone` | JWT | Copia la ricetta assegnandola al chiamante | `id` (route, Guid) | `201` `RecipeDetailDto` · `401` · `404` · `400` |
| POST | `/api/v1/recipes/{id}/recalculate` | JWT | Ricalcola i nutrienti dagli ingredienti correnti | `id` (route, Guid) | `200` · `401` · `404` · `422` |
| POST | `/api/v1/recipes/recalculate-stale` | JWT | Ricalcola tutte le ricette con nutrienti obsoleti | — | `200` `{ "recalculated": n }` · `401` |
| PATCH | `/api/v1/recipes/{id}/quantity` | JWT | Riscala il peso della ricetta e i valori derivati | `id` (route, Guid), body `{ weightGrams, recalculate }` | `200` · `400` · `401` · `404` · `422` |

### PUT /recipes/{id}

Body (`UpdateRecipeRequest`): `{ "name": "...", "ingredients": [{ "foodId": "<guid>", "quantityGrams": 120 }], "cookedWeightGrams": 300 }`. La lista sostituisce per intero quella attuale; `cookedWeightGrams` è facoltativo e, se manca, il peso cotto salvato viene rimosso.

Validazioni (`UpdateRecipeRequestValidator`, eseguite per prime, prima di leggere i dati; errore → `400` `ValidationProblem` con gli errori per campo):

| Campo | Regola |
|-------|--------|
| `name` | obbligatorio, dopo il trim al massimo 50 caratteri |
| `ingredients` | da 1 a 100 elementi |
| `ingredients[].foodId` | non vuoto (`Guid.Empty` rifiutato) |
| `ingredients` | nessun alimento ripetuto |
| `ingredients[].quantityGrams` | maggiore di 0 e al massimo 9999,99 |
| `ingredients` | peso totale al massimo 9999,99 g |
| `cookedWeightGrams` | se presente, da 0,01 a 9999,99 |

Ordine dei controlli e risposte:

| Ordine | Condizione | Risposta |
|:---:|-----------|----------|
| 1 | body non valido | `400` ValidationProblem |
| 2 | ricetta inesistente | `404` `Data Not Found` |
| 3 | la ricetta ha un proprietario diverso dal chiamante | `403` con `ProblemDetails`, dedotto dal codice, non provato (ricette senza proprietario: modificabili da chiunque sia autenticato) |
| 4 | un'altra ricetta ha già lo stesso nome (senza distinguere le maiuscole, dopo il trim) | `409` `Nome duplicato` |
| 5 | almeno un `foodId` non esiste | `422` `Modifica non eseguita`, dettaglio `N alimento/i non trovato/i.` |
| 6 | ok | `200` `RecipeDetailDto` aggiornato |

In caso di successo, in un'unica transazione: sostituzione di ingredienti e nutrienti, peso = peso cotto o, se assente, somma delle quantità, `IsNutritionStale = false`, `NutrientsCalculatedAt` = ora UTC. Un errore a metà lascia la ricetta com'era.

### RecipeDetailDto

`{ id, name, weightGrams, ingredients: [{ foodId, foodName, quantityGrams }], nutrients: [{ nutrientId, name, positionOrder, unitOfMeasureId, quantity }], usageCount, cookedWeightGrams }`. `usageCount` conta le simulazioni giornaliere *distinte* che contengono la ricetta (voci con sorgente di tipo ricetta e `SourceId` uguale all'id); è 0 se nessuna. Non conta le copie in cui la ricetta è stata eliminata.

### DELETE /recipes/{id}

La ricetta non viene tolta dal DB: `IsDeleted` diventa `true` e `UpdatedAt` si aggiorna, così l'app Android la riceve come tombstone nel pull `sync/recipes`. Un filtro globale del `DbContext` la nasconde a tutte le letture (elenco, dettaglio, confronto, controllo del nome, ingredienti e nutrienti collegati), quindi il suo nome torna disponibile. Se il proprietario è un altro utente: `403`. Per un id inesistente o già cancellato la risposta è comunque `200`.

### POST /recipes/{id}/clone

Il nome della copia è `"<nome> (copia)"`; se è già usato (confronto senza distinzione di maiuscole) si prova `"<nome> (copia 2)"`, `"(copia 3)"` e così via fino a 100 tentativi, poi si usa un suffisso casuale di 6 caratteri esadecimali tra parentesi. Il nome di partenza viene troncato per restare nei 50 caratteri della colonna. Ingredienti, quantità e peso cotto sono quelli dell'originale; i nutrienti sono ricalcolati come in creazione. Risposta `201` con `Location` `api/v1/recipes/{nuovo id}`. `400` (`Errore clone`) solo se la creazione fallisce, per esempio se un ingrediente non esiste più.

### POST /recipes (creazione)

Body `CreateRecipeDto`: `{ name, ingredients: [{ foodId, quantityGrams }], cookedWeightGrams? }`.

- `CreateRecipeDtoValidator` applica per primo le stesse regole del `PUT` (tabella sopra): errore → `400` `ValidationProblem` con gli errori per campo. Il nome si salva senza spazi iniziali e finali.

- Nome già usato da un'altra ricetta (senza distinguere le maiuscole): `409` `Nome duplicato`. Il testo del dettaglio dice "alimento" ma il controllo riguarda le ricette.
- Ingrediente con alimento inesistente: `400` `Errore creazione ricetta`, `N alimento/i non trovato/i.` (a differenza di `PUT`, che risponde `422`).

### POST /recipes/compare

Il validatore (`CompareRecipesRequestValidator`) risponde `400` `ValidationProblem` se: gli elementi non sono da 2 a 3, un `recipeId` è vuoto, le ricette non sono tutte diverse, una `quantityGrams` non è maggiore di 0 o supera 10000. Se anche una sola ricetta non esiste: `404` `Una o più ricette da confrontare non esistono.` I nutrienti sono riportati alla quantità richiesta (`quantità × nutriente ÷ peso base`, arrotondato a 2 decimali); se il peso base è 0 l'elenco dei nutrienti è vuoto. Nessuna modifica ai dati salvati.

Risposta (`RecipeComparisonDto`): `{ items: [{ recipeId, name, baseWeightGrams, quantityGrams, isNutritionStale, nutrients: [{ nutrientId, name, positionOrder, unitOfMeasureId, quantity }] }] }`.

### Ricalcolo e riscalamento

- `POST {id}/recalculate`: `404` se la ricetta non esiste; `422` `Ricalcolo non eseguito` se non ha ingredienti. Azzera `IsNutritionStale`.
- `PATCH {id}/quantity`: `weightGrams` deve essere maggiore di 0 (`400` `Peso non valido`). Con `recalculate = false` (default) applica un riscalamento proporzionale senza leggere gli alimenti; con `true` fa il ricalcolo completo: `weightGrams` deve comunque essere maggiore di 0 ma viene ignorato (il peso è quello cotto o, se assente, la somma degli ingredienti) e senza ingredienti la risposta è `422` `Aggiornamento peso non eseguito`. `404` se la ricetta non esiste o, senza ricalcolo, se il suo peso attuale è 0.
- `recalculate`, `recalculate-stale` e `PATCH quantity` richiedono il token ma **non** controllano il proprietario.

## 4. Flusso endpoint

Modifica:

```mermaid
flowchart LR
    A[PUT /recipes/id] --> T{Token valido}
    T -- no --> U[401]
    T -- sì --> V{Validator}
    V -- no --> B[400 ValidationProblem]
    V -- sì --> C{Ricetta esiste}
    C -- no --> D[404]
    C -- sì --> E{Proprietario}
    E -- altro utente --> F[403]
    E -- ok --> G{Nome già usato}
    G -- sì --> H[409]
    G -- no --> I[RecipeService]
    I --> J{Alimenti esistenti}
    J -- no --> K[422]
    J -- sì --> L[DrRepository<br/>transazione]
    L --> M[(DrNutrizioNinoContext)]
    M --> N[RecipeDetailDto]
    N --> O[200 OK]
```

Creazione:

```mermaid
flowchart LR
    A[POST /recipes] --> B{Validator}
    B -- no --> C[400 ValidationProblem]
    B -- sì --> D{Nome già usato}
    D -- sì --> E[409]
    D -- no --> F[RecipeService]
    F --> G{Alimenti esistenti}
    G -- no --> H[400]
    G -- sì --> I[DrRepository]
    I --> J[(DrNutrizioNinoContext)]
    J --> K[200 RecipeDetailDto]
```

Clone:

```mermaid
flowchart LR
    A[POST /recipes/id/clone] --> B[RecipeService]
    B --> C{Ricetta esiste}
    C -- no --> D[404]
    C -- sì --> E[Nome libero per la copia]
    E --> F{Alimenti esistenti}
    F -- no --> G[400]
    F -- sì --> H[DrRepository]
    H --> I[(DrNutrizioNinoContext)]
    I --> J[201 RecipeDetailDto]
```

Ricalcolo nutrienti:

```mermaid
flowchart LR
    A[POST /recipes/id/recalculate] --> B[RecipeService]
    B --> C[Legge ingredienti<br/>e nutrienti collegati]
    C --> E[Aggiorna RecipeNutrient<br/>e NutrientsCalculatedAt]
    E --> F[200 OK]
    C -.ricetta assente.-> G[404]
    C -.nessun ingrediente.-> H[422]
```

## 5. Esempi

Per i casi d'uso del confronto fare riferimento a `src/Dr.NutrizioNino.Api/Recipes.http`. Il validatore della modifica è coperto da `UpdateRecipeValidatorTest`; i `401` di `recalculate`, `recalculate-stale` e `PATCH quantity` da `CatalogWriteAuthorizationTest`.

---
*Revisione v1.8 — 2026-12-30 15:43 — claude-sonnet-5-6 — quantità di una voce di simulazione scalata sulla copia, `403` con `ProblemDetails`, ricalcolo del peso, risposta di `compare`, ricalcolo dal diario, limite di `page`, componenti*
