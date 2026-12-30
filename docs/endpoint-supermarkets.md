# Endpoint group: Supermarkets

## 1. Introduzione

Il gruppo `Supermarkets` gestisce l'anagrafica dei supermercati (negozi), collegati agli alimenti da una relazione molti-a-molti. Serve a sapere dove è reperibile un prodotto.

- **Route base:** `api/v1/supermarkets`
- **Tag Scalar:** `Supermarkets`
- **File di mapping:** `src/Dr.NutrizioNino.Api/Endpoints/SupermarketsEndpoints.cs`
- **Versione API:** v1

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `SupermarketsEndpoints` | Mapping, controllo nome duplicato, risposte `ProblemDetails` |
| `SupermarketService` | Logica applicativa CRUD, verifica utilizzo, ricerca per nome |
| `DrRepository` (`Infrastructure/DrRepository.Supermarkets.cs`) | Accesso dati EF Core |
| `Supermarket`, `FoodSupermarket` | Entità EF Core; la seconda è la tabella di associazione con `Food` |
| `SupermarketExtensions` | Proiezione entità → DTO |
| `SupermarketDto`, `CreateSupermarketDto` | DTO di richiesta e risposta (`{ id, name }` / `{ name }`) |

La colonna `Supermarkets.Name` è `NVARCHAR(50)` con collation `Latin1_General_CI_AI` e vincolo `UNIQUE` (`UQ_Supermarkets_Name`): per il database "Pam", "PAM" e "pàm" sono lo stesso negozio (migration `schema-migrations/2026-12-01_food-issues-and-diary.sql`). Non c'è un proprietario: le scritture non fanno controlli di ownership.

## 3. Descrizione endpoint

| Metodo | URL | Auth | Body | Risposta |
|--------|-----|------|------|----------|
| GET | `/api/v1/supermarkets` | anonimo | — | `200` `IList<SupermarketDto>` (anche elenco vuoto: nessun `404`) |
| GET | `/api/v1/supermarkets/{id}` | anonimo | — | `200` `SupermarketDto` · `404` |
| POST | `/api/v1/supermarkets` | JWT | `CreateSupermarketDto { name }` | `200` `SupermarketDto` · `400` · `401` · `409` nome duplicato |
| PUT | `/api/v1/supermarkets/{id}` | JWT | `SupermarketDto { id, name }` | `200` · `400` id di route e body diversi · `401` · `404` · `409` nome duplicato |
| GET | `/api/v1/supermarkets/{id}/is-in-use` | anonimo | — | `200` `bool` |
| DELETE | `/api/v1/supermarkets/{id}` | JWT | — | `200` · `401` · `404` · `409` in uso |

Gli errori sono `ProblemDetails`.

### Validazioni e casi d'errore reali

- **Nome duplicato (`409`)**: controllo applicativo con `ToLower` su `POST` e `PUT` (nel `PUT` esclude il record stesso). Il vincolo `UNIQUE` con collation `CI_AI` copre anche le differenze di accento.
- **Id di route e body (`400`)**: filtro sul `PUT` come per le marche: `Guid.Empty` nel body viene sostituito con l'id di route, valori diversi danno `400` "Supermarket id in route and body must match.".
- **Eliminazione (`409`)**: il supermercato collegato ad almeno un alimento (`FoodSupermarket`) non si elimina. Il controllo d'uso viene prima di quello d'esistenza: un id inesistente risulta "non in uso" e arriva al `404`.
- **Nome vuoto o oltre 50 caratteri sul REST**: nessun controllo esplicito nell'handler; esito **Da verificare** (la colonna è `NOT NULL`, max 50). Il controllo 1-50 caratteri esiste nel percorso MCP.
- **Body mancante o non deserializzabile (`400`)**: binding delle Minimal API.

## 4. Accesso di servizio e MCP

- **Scritture da utente:** `POST`, `PUT`, `DELETE` richiedono un JWT valido. Senza token la risposta è `401`, prima di raggiungere l'handler.
- **`X-Service-Key` (app dr-photodrop):** vale solo sugli endpoint `service/*`, non su questo gruppo. Per l'app Android l'elenco dei negozi è `GET /api/v1/service/lookups/supermarkets` (`[{ id, name }]` ordinati per nome). Vedi `endpoint-service.md`.
- **MCP `nutrizionino`:** `quick_add_supermarket` restituisce il negozio con quel nome (maiuscole e accenti ignorati, confronto fatto dal database) oppure lo crea; risultato `{ id, name, created }`; nome 1-50 caratteri, altrimenti errore di input; è idempotente. L'id va poi passato in `supermarketIds` della bozza alimento. Il server MCP scrive tramite i servizi applicativi e non passa da queste route. Vedi `endpoint-mcp.md`.

## 5. Flusso endpoint

```mermaid
flowchart LR
    A[POST /supermarkets<br/>PUT /supermarkets/id] --> J{JWT valido}
    J -- no --> K[401]
    J -- sì --> B{Nome già presente<br/>senza distinzione maiuscole}
    B -- sì --> C[409 ProblemDetails]
    B -- no --> D[SupermarketService]
    D --> E[DrRepository]
    E --> F[(DrNutrizioNinoContext)]
    F --> G[SupermarketExtensions → SupermarketDto]
    G --> H[200 OK]
```

```mermaid
flowchart LR
    A[DELETE /supermarkets/id] --> C{Collegato ad alimenti<br/>via FoodSupermarket}
    C -- sì --> D[409 ProblemDetails]
    C -- no --> E[SupermarketService → DrRepository]
    E --> F[(DrNutrizioNinoContext)]
    F --> G[200 OK / 404]
```

## 6. Test ed esempi

- Test: `CatalogWriteAuthorizationTest` verifica `401` anonimo su `POST`, `PUT`, `DELETE` e che la lettura anonima non sia respinta. I casi `409` e `404` non hanno test dedicati.
- Nessun file `.http` dedicato a questo gruppo.

---
*Revisione v1.2 — 2026-12-30 16:56 — claude-opus-5-6 — `PUT`: il corpo è un DTO, stessi campi*
