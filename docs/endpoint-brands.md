# Endpoint group: Brands

## 1. Introduzione

Il gruppo `Brands` gestisce le marche associabili agli alimenti. Espone il CRUD, la verifica di utilizzo (usata dalla UI per disabilitare l'eliminazione di marche già referenziate) e la clonazione.

- **Route base:** `api/v1/brands`
- **Tag Scalar:** `Brands`
- **File di mapping:** `src/Dr.NutrizioNino.Api/Endpoints/BrandsEndpoints.cs`
- **Versione API:** v1

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `BrandsEndpoints` | Mapping, controllo di proprietà (`OwnerId`), controllo nome duplicato, risposte `ProblemDetails` |
| `BrandService` | Logica applicativa: elenco, dettaglio, creazione, aggiornamento, eliminazione, uso, nome già preso |
| `DrRepository` (`Infrastructure/DrRepository.Brands.cs`) | Accesso dati EF Core |
| `Brand`, `Brand.Ownership` | Entità EF Core con proprietario opzionale (`OwnerId`) |
| `BrandExtensions` | Proiezione entità → DTO |
| `BrandDto`, `CreateBrandDto`, `BrandListItem` | DTO di richiesta e risposta (`BrandListItem` è privato all'endpoint: `Id`, `Name`, `IsOwner`) |

Le marche hanno un `OwnerId` opzionale. Se è valorizzato e diverso dal chiamante, `PUT` e `DELETE` rispondono `403`. Se è nullo, qualsiasi utente autenticato può modificare o eliminare la marca. Le marche create dal server MCP (`quick_add_brand`) hanno come proprietario l'utente configurato per l'MCP (`Mcp:OwnerId`).

## 3. Descrizione endpoint

| Metodo | URL | Auth | Body | Risposta |
|--------|-----|------|------|----------|
| GET | `/api/v1/brands` | anonimo | — | `200` `IList<BrandListItem>` (`IsOwner` vero solo se il chiamante è autenticato e proprietario) · `404` se l'elenco è vuoto |
| GET | `/api/v1/brands/{id}` | anonimo | — | `200` `BrandDto` · `404` |
| POST | `/api/v1/brands` | JWT | `CreateBrandDto { name }` | `200` `BrandListItem` (con `IsOwner = true`) · `400` · `401` · `409` nome duplicato |
| PUT | `/api/v1/brands/{id}` | JWT | `Brand { id, name, ... }` | `200` · `400` id di route e body diversi · `401` · `403` · `404` · `409` nome duplicato |
| GET | `/api/v1/brands/{id}/is-in-use` | anonimo | — | `200` `bool` |
| DELETE | `/api/v1/brands/{id}` | JWT | — | `200` · `401` · `403` · `404` · `409` marca in uso |
| POST | `/api/v1/brands/{id}/clone` | JWT | — | `201` `BrandDto` (nome `<originale> (copia)`, proprietario = chiamante) · `401` · `404` |

Gli errori sono `ProblemDetails` (`application/problem+json`).

### Validazioni e casi d'errore reali

- **Nome duplicato (`409`)**: confronto senza distinzione di maiuscole (`ToLower`) su `POST` e `PUT`; nel `PUT` la marca stessa è esclusa dal confronto.
- **Id di route e body (`400`)**: un filtro sul `PUT` imposta l'`id` del body con quello di route se il body ha `Guid.Empty`; se sono diversi risponde `400` "Brand id in route and body must match.".
- **Ordine dei controlli nel `PUT`**: prima la proprietà (`403`), poi il nome duplicato (`409`), poi l'esistenza (`404`). Per un id inesistente il proprietario risulta nullo, quindi si arriva al `404`.
- **Eliminazione (`409`)**: la marca referenziata da almeno un alimento non si elimina ("La marca è in uso e non può essere eliminata.").
- **Body mancante o non deserializzabile (`400`)**: lo gestisce il binding delle Minimal API.
- **Lunghezza del nome**: la colonna `Brands.Name` è `NOT NULL` con lunghezza massima 50. L'handler REST non fa un controllo esplicito di nome vuoto o troppo lungo: l'esito con un nome vuoto o oltre 50 caratteri è **Da verificare**. Il controllo esplicito 1-50 caratteri esiste solo nel percorso MCP `quick_add_brand`.
- **Clonazione**: non controlla il nome duplicato; ogni clone produce `<nome> (copia)`, quindi un secondo clone della stessa marca crea un duplicato. Esito con nome originale vicino a 50 caratteri: **Da verificare**.
- Il progetto usa `IValidator<T>` per altri gruppi (profilo, diario, ricette, segnalazioni), ma non per le marche: qui i controlli sono inline.

## 4. Accesso di servizio e MCP

- **Scritture da utente:** `POST`, `PUT`, `DELETE` e `clone` richiedono un JWT valido (`RequireAuthorization()` con schema predefinito JWT Bearer). Senza token la risposta è `401`, prima di raggiungere l'handler.
- **`X-Service-Key` (app dr-photodrop):** la chiave di servizio vale **solo** sugli endpoint `service/*` (policy `ServiceOnly`), non su questo gruppo: una chiamata a `/api/v1/brands` con la sola `X-Service-Key` non è autenticata. Vedi `endpoint-service.md`.
- **MCP `nutrizionino`:** il server MCP (`/mcp`, header `X-Api-Key`, raggiungibile da questo PC sulla porta 5070 e dalla rete di casa sulla 5076) non passa da queste route e scrive tramite i servizi applicativi. `quick_add_brand` restituisce la marca con quel nome (confronto senza maiuscole, dopo `Trim`) oppure la crea, con risultato `{ id, name, created }`; nome 1-50 caratteri. Vedi `endpoint-mcp.md`.

## 5. Flusso endpoint

Creazione e aggiornamento:

```mermaid
flowchart LR
    A[POST /brands<br/>PUT /brands/id] --> J{JWT valido}
    J -- no --> K[401]
    J -- sì --> D{PUT: chiamante = OwnerId<br/>o marca senza proprietario}
    D -- no --> E[403 Forbidden]
    D -- sì --> B{Nome già presente<br/>senza distinzione maiuscole}
    B -- sì --> C[409 ProblemDetails]
    B -- no --> F[BrandService]
    F --> G[DrRepository]
    G --> H[(DrNutrizioNinoContext)]
    H --> I[200 OK]
```

Eliminazione:

```mermaid
flowchart LR
    A[DELETE /brands/id] --> P{Proprietà}
    P -- non proprietario --> X[403]
    P -- ok --> C{Marca in uso}
    C -- sì --> D[409 ProblemDetails]
    C -- no --> E[BrandService → DrRepository]
    E --> F[(DrNutrizioNinoContext)]
    F --> G[200 OK / 404]
```

## 6. Test ed esempi

- Test: `test/Dr.NutrizioNino.Api.IntegrationTest/BrandsTest.cs` copre solo la lettura dell'elenco (`GET /api/v1/brands`). Il `401` anonimo sulle scritture delle marche **non** è coperto da `CatalogWriteAuthorizationTest` (che include supermercati, categorie, nutrienti, unità di misura e ricette): copertura mancante.
- Esempi di chiamata: `src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.http`.

---
*Revisione v1.2 — 2026-12-30 15:43 — claude-sonnet-5-6 — `/mcp` raggiungibile anche dalla rete di casa*
