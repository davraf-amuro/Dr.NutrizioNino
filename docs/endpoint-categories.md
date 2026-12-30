# Endpoint group: Categories

## 1. Introduzione

Il gruppo `Categories` gestisce le categorie merceologiche associabili agli alimenti tramite una relazione molti-a-molti. Espone il CRUD più la verifica di utilizzo.

- **Route base:** `api/v1/categories`
- **Tag Scalar:** `Categories`
- **File di mapping:** `src/Dr.NutrizioNino.Api/Endpoints/CategoriesEndpoints.cs`
- **Versione API:** v1

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `CategoriesEndpoints` | Mapping, controllo nome duplicato, risposte `ProblemDetails` |
| `CategoryService` | Logica applicativa CRUD e verifica utilizzo |
| `DrRepository` (`Infrastructure/DrRepository.Categories.cs`) | Accesso dati EF Core |
| `Category`, `FoodCategory` | Entità EF Core; la seconda è la tabella di associazione con `Food` |
| `CategoryExtensions` | Proiezione entità → DTO |
| `CategoryDto`, `CreateCategoryDto` | DTO di richiesta e risposta (`{ id, name }` / `{ name }`) |

`Categories.Name` è `NOT NULL` con lunghezza massima 50. Non c'è un proprietario: nessun controllo di ownership.

## 3. Descrizione endpoint

| Metodo | URL | Auth | Body | Risposta |
|--------|-----|------|------|----------|
| GET | `/api/v1/categories` | anonimo | — | `200` `IList<CategoryDto>` · `404` se l'elenco è vuoto |
| GET | `/api/v1/categories/{id}` | anonimo | — | `200` `CategoryDto` · `404` |
| POST | `/api/v1/categories` | JWT | `CreateCategoryDto { name }` | `200` `CategoryDto` · `400` · `401` · `409` nome duplicato |
| PUT | `/api/v1/categories/{id}` | JWT | `CategoryDto { id, name }` | `200` · `400` id di route e body diversi · `401` · `404` · `409` nome duplicato |
| GET | `/api/v1/categories/{id}/is-in-use` | anonimo | — | `200` `bool` |
| DELETE | `/api/v1/categories/{id}` | JWT | — | `200` · `401` · `404` · `409` in uso |

Gli errori sono `ProblemDetails`.

### Validazioni e casi d'errore reali

- **Nome duplicato (`409`)**: confronto con `ToLower` su `POST` e `PUT` (nel `PUT` esclude il record stesso). Messaggio: `Esiste già una categoria con il nome "<nome>".`
- **Id di route e body (`400`)**: filtro sul `PUT`, come per marche e supermercati ("Category id in route and body must match.").
- **Eliminazione (`409`)**: la categoria collegata ad almeno un alimento (`FoodCategory`) non si elimina ("La categoria è in uso e non può essere eliminata.").
- **Nome vuoto o oltre 50 caratteri**: nessun controllo esplicito nell'handler; esito **Da verificare**.
- **Body mancante o non deserializzabile (`400`)**: binding delle Minimal API.

## 4. Accesso di servizio e MCP

- **Scritture da utente:** `POST`, `PUT`, `DELETE` richiedono un JWT valido. Senza token la risposta è `401`, prima di raggiungere l'handler.
- **`X-Service-Key` (app dr-photodrop):** vale solo sugli endpoint `service/*`, non su questo gruppo. Vedi `endpoint-service.md`.
- **MCP `nutrizionino`:** per le categorie non esiste un `quick_add`; `get_catalogs` le restituisce in sola lettura. Vedi `endpoint-mcp.md`.

## 5. Flusso endpoint

```mermaid
flowchart LR
    A[POST /categories<br/>PUT /categories/id] --> J{JWT valido}
    J -- no --> K[401]
    J -- sì --> B{Nome già presente<br/>senza distinzione maiuscole}
    B -- sì --> C[409 ProblemDetails]
    B -- no --> D[CategoryService]
    D --> E[DrRepository]
    E --> F[(DrNutrizioNinoContext)]
    F --> G[CategoryExtensions → CategoryDto]
    G --> H[200 OK]
```

```mermaid
flowchart LR
    A[DELETE /categories/id] --> C{Collegata ad alimenti<br/>via FoodCategory}
    C -- sì --> D[409 ProblemDetails]
    C -- no --> E[CategoryService → DrRepository]
    E --> F[(DrNutrizioNinoContext)]
    F --> G[200 OK / 404]
```

## 6. Test ed esempi

- Test: `CatalogWriteAuthorizationTest` copre `401` anonimo sulle scritture e la lettura anonima. Nessun test dedicato a `409` e `404`.
- Nessun file `.http` dedicato a questo gruppo.

---
*Revisione v1.2 — 2026-12-30 16:56 — claude-opus-5-6 — `PUT`: il corpo è un DTO, stessi campi*
