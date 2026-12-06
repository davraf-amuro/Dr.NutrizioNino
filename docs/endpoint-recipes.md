# Endpoint group: Recipes

## 1. Introduzione

Il gruppo `Recipes` gestisce le ricette, cioè alimenti composti da più ingredienti. Espone elenco e dettaglio, creazione, **modifica** (nome e ingredienti), eliminazione, **clonazione**, confronto fra ricette, ricalcolo dei valori nutrizionali e riscalamento del peso complessivo.

- **Route base:** `api/v1/recipes`
- **Tag Scalar:** `Recipes`
- **File di mapping:** `Endpoints/RecipeEndpoints.cs`
- **Versione API:** v1

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `RecipeEndpoints` | Mapping, controlli di ownership e di nome, risposte `ProblemDetails` |
| `UpdateRecipeRequestValidator` | Validatore esplicito del body di `PUT {id}` |
| `CompareRecipesRequestValidator` | Validatore esplicito del body di `POST compare` |
| `RecipeService` | Logica applicativa: dashboard, dettaglio, creazione, modifica, clonazione, confronto, ricalcolo, riscalamento |
| `DrRepository` (`DrRepository.Recipe.cs`) | Accesso dati EF Core; modifica e creazione in transazione |
| `Recipe`, `RecipeIngredient`, `RecipeNutrient`, `RecipeDashboardInfo` | Entità e proiezioni EF Core |
| `RecipeDetailDto`, `UpdateRecipeRequest`, `CreateRecipeDto`, `RescaleRecipeRequest`, `CompareRecipesRequest` | DTO di richiesta e risposta |

I valori nutrizionali di una ricetta sono calcolati dagli ingredienti (quantità × nutrienti dell'alimento ÷ 100) e memorizzati, arrotondati a 2 decimali. Quando un ingrediente cambia, la ricetta diventa *stale*: `recalculate-stale` ricalcola in blocco tutte le ricette in questo stato.

**Ricette e simulazioni.** Le simulazioni di giornata (`daily-simulations`) hanno una copia propria di nome e nutrienti della ricetta (`SourceName` e `DailySimulationEntryNutrient`): modificare una ricetta con `PUT {id}` **non cambia** le simulazioni già create. Il dettaglio riporta `usageCount`, il numero di simulazioni distinte che contengono la ricetta, usato dalla UI per avvisare prima della modifica. Attenzione: cambiare la quantità di una voce di simulazione (`PUT daily-simulations/{id}/entries/{entryId}`) ricalcola i nutrienti dalla ricetta *attuale* (vedi `endpoint-daily-simulations.md`).

## 3. Descrizione endpoint

| Metodo | URL | Auth | Descrizione | Parametri | Risposta |
|--------|-----|------|-------------|-----------|----------|
| GET | `/api/v1/recipes/dashboard` | anonima | Elenco dashboard; con token valorizza `isOwner` | — | `200` lista dashboard (anche vuota) |
| GET | `/api/v1/recipes/{id}` | anonima | Dettaglio con ingredienti, nutrienti e `usageCount` | `id` (route, Guid) | `200` `RecipeDetailDto` · `404` |
| POST | `/api/v1/recipes/compare` | JWT | Confronta da 2 a 3 ricette riportando i nutrienti alla quantità indicata (sola lettura) | body `{ items: [{ recipeId, quantityGrams }] }` | `200` `RecipeComparisonDto` · `400` · `401` · `404` |
| POST | `/api/v1/recipes` | JWT | Crea una ricetta; il proprietario è il chiamante | body `CreateRecipeDto` | `200` `RecipeDetailDto` · `400` · `401` · `409` |
| PUT | `/api/v1/recipes/{id}` | JWT | Sostituisce nome e ingredienti e ricalcola i nutrienti nella stessa transazione | `id` (route, Guid), body `UpdateRecipeRequest` | `200` `RecipeDetailDto` · `400` · `401` · `403` · `404` · `409` · `422` |
| DELETE | `/api/v1/recipes/{id}` | JWT | Cancellazione logica della ricetta (`IsDeleted`); ingredienti e nutrienti restano nel DB | `id` (route, Guid) | `200` · `401` · `403` |
| POST | `/api/v1/recipes/{id}/clone` | JWT | Copia la ricetta assegnandola al chiamante | `id` (route, Guid) | `201` `RecipeDetailDto` · `401` · `404` · `400` |
| POST | `/api/v1/recipes/{id}/recalculate` | JWT | Ricalcola i nutrienti dagli ingredienti correnti | `id` (route, Guid) | `200` · `401` · `404` · `422` |
| POST | `/api/v1/recipes/recalculate-stale` | JWT | Ricalcola tutte le ricette con nutrienti obsoleti | — | `200` `{ "recalculated": n }` · `401` |
| PATCH | `/api/v1/recipes/{id}/quantity` | JWT | Riscala il peso della ricetta e i valori derivati | `id` (route, Guid), body `{ weightGrams, recalculate }` | `200` · `400` · `401` · `404` · `422` |

### PUT /recipes/{id}

Body (`UpdateRecipeRequest`): `{ "name": "...", "ingredients": [{ "foodId": "<guid>", "quantityGrams": 120 }] }`. La lista sostituisce per intero quella attuale.

Validazioni (`UpdateRecipeRequestValidator`, eseguite per prime, prima di leggere i dati; errore → `400` `ValidationProblem` con gli errori per campo):

| Campo | Regola |
|-------|--------|
| `name` | obbligatorio, dopo il trim al massimo 50 caratteri |
| `ingredients` | da 1 a 100 elementi |
| `ingredients[].foodId` | non vuoto (`Guid.Empty` rifiutato) |
| `ingredients` | nessun alimento ripetuto |
| `ingredients[].quantityGrams` | maggiore di 0 e al massimo 9999,99 |
| `ingredients` | peso totale al massimo 9999,99 g |

Ordine dei controlli e risposte:

| Ordine | Condizione | Risposta |
|:---:|-----------|----------|
| 1 | body non valido | `400` ValidationProblem |
| 2 | ricetta inesistente | `404` `Data Not Found` |
| 3 | la ricetta ha un proprietario diverso dal chiamante | `403` senza corpo (ricette senza proprietario: modificabili da chiunque sia autenticato) |
| 4 | un'altra ricetta ha già lo stesso nome (senza distinguere le maiuscole, dopo il trim) | `409` `Nome duplicato` |
| 5 | almeno un `foodId` non esiste | `422` `Modifica non eseguita`, dettaglio `N alimento/i non trovato/i.` |
| 6 | ok | `200` `RecipeDetailDto` aggiornato |

In caso di successo, in un'unica transazione: sostituzione di ingredienti e nutrienti, peso = somma delle quantità, `IsNutritionStale = false`, `NutrientsCalculatedAt` = ora UTC. Un errore a metà lascia la ricetta com'era.

### RecipeDetailDto

`{ id, name, weightGrams, ingredients: [{ foodId, foodName, quantityGrams }], nutrients: [{ nutrientId, name, positionOrder, unitOfMeasureId, quantity }], usageCount }`. `usageCount` conta le simulazioni giornaliere *distinte* che contengono la ricetta (voci con sorgente di tipo ricetta e `SourceId` uguale all'id); è 0 se nessuna. Non conta le copie in cui la ricetta è stata eliminata.

### DELETE /recipes/{id}

La ricetta non viene tolta dal DB: `IsDeleted` diventa `true` e `UpdatedAt` si aggiorna, così l'app Android la riceve come tombstone nel pull `sync/recipes`. Un filtro globale del `DbContext` la nasconde a tutte le letture (elenco, dettaglio, confronto, controllo del nome, ingredienti e nutrienti collegati), quindi il suo nome torna disponibile. Se il proprietario è un altro utente: `403`. Per un id inesistente o già cancellato la risposta è comunque `200`.

### POST /recipes/{id}/clone

Il nome della copia è `"<nome> (copia)"`; se è già usato (confronto senza distinzione di maiuscole) si prova `"<nome> (copia 2)"`, `"(copia 3)"` e così via fino a 100 tentativi, poi si usa un suffisso casuale di 6 caratteri esadecimali tra parentesi. Il nome di partenza viene troncato per restare nei 50 caratteri della colonna. Ingredienti e quantità sono quelli dell'originale; i nutrienti sono ricalcolati come in creazione. Risposta `201` con `Location` `api/v1/recipes/{nuovo id}`. `400` (`Errore clone`) solo se la creazione fallisce, per esempio se un ingrediente non esiste più.

### POST /recipes (creazione)

Body `CreateRecipeDto`: `{ name, ingredients: [{ foodId, quantityGrams }] }`. Non c'è un validatore esplicito: i controlli sono inline.

- Nome già usato da un'altra ricetta (senza distinguere le maiuscole): `409` `Nome duplicato`. Il testo del dettaglio dice "alimento" ma il controllo riguarda le ricette.
- Nessun ingrediente: `400` `Errore creazione ricetta`, `La ricetta deve avere almeno un ingrediente.`
- Ingrediente con alimento inesistente: `400` `Errore creazione ricetta`, `N alimento/i non trovato/i.` (a differenza di `PUT`, che risponde `422`).
- Lunghezza del nome, numero di ingredienti, quantità e peso totale non sono controllati dal codice in creazione: Da verificare cosa accade oltre i limiti delle colonne (nome 50 caratteri, quantità `numeric(6,2)`). Il `PUT` li controlla con il validatore sopra.

### POST /recipes/compare

Il validatore (`CompareRecipesRequestValidator`) risponde `400` `ValidationProblem` se: gli elementi non sono da 2 a 3, un `recipeId` è vuoto, le ricette non sono tutte diverse, una `quantityGrams` non è maggiore di 0 o supera 10000. Se anche una sola ricetta non esiste: `404` `Una o più ricette da confrontare non esistono.` I nutrienti sono riportati alla quantità richiesta (`quantità × nutriente ÷ peso base`, arrotondato a 2 decimali); se il peso base è 0 l'elenco dei nutrienti è vuoto. Nessuna modifica ai dati salvati.

### Ricalcolo e riscalamento

- `POST {id}/recalculate`: `404` se la ricetta non esiste; `422` `Ricalcolo non eseguito` se non ha ingredienti. Azzera `IsNutritionStale`.
- `PATCH {id}/quantity`: `weightGrams` deve essere maggiore di 0 (`400` `Peso non valido`). Con `recalculate = false` (default) applica un riscalamento proporzionale senza leggere gli alimenti; con `true` fa il ricalcolo completo (stessi errori di `recalculate`: `422` senza ingredienti). `404` se la ricetta non esiste.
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

Creazione e clone:

```mermaid
flowchart LR
    A[POST /recipes<br/>POST /recipes/id/clone] --> B{Nome, ingredienti}
    B -- non validi --> C[400 / 409 ProblemDetails]
    B -- validi --> D[RecipeService]
    D --> F[DrRepository]
    F --> G[(DrNutrizioNinoContext)]
    G --> H[RecipeDetailDto]
    H --> I[200 / 201]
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
*Revisione v1.3 — 2026-12-05 19:24 — claude-sonnet-5-5 — DELETE come cancellazione logica (tombstone per il sync)*
