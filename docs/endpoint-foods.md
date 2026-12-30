# Endpoint group: Foods

## 1. Introduzione

Il gruppo `Foods` gestisce gli alimenti, l'unità base del diario alimentare. Copre lettura di dettaglio e dashboard, ricerca di nomi simili per evitare duplicati, creazione, aggiornamento, eliminazione, clonazione ed estrazione dei nutrienti da una foto di etichetta tramite provider LLM.

- **Route base:** `api/v1/foods`
- **Tag Scalar:** `Foods`
- **File di mapping:** `Endpoints/FoodEndpoints.cs`, `Endpoints/FoodVisionMapping.cs`
- **Versione API:** v1

Il gruppo è mappato da due file distinti sulla stessa route base. `FoodEndpoints.cs` espone il CRUD: le letture sono anonime, le scritture richiedono un token JWT. `FoodVisionMapping.cs` monta un secondo `MapGroup` con `RequireAuthorization()` sull'intero gruppo.

Gli alimenti si creano anche dal server MCP (vedi `endpoint-mcp.md`) e dalla pagina Problemi del backoffice si vedono i dubbi sui loro nutrienti (vedi `endpoint-food-issues.md`). I due percorsi usano gli stessi servizi (`FoodService`) di questi endpoint.

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `FoodEndpoints` | Mapping CRUD, controlli di ownership e di nome duplicato, risposte `ProblemDetails` |
| `FoodVisionMapping` | Mapping dell'estrazione nutrienti da immagine |
| `FoodDashboardFilterValidator`, `DashboardPageValidator` | Validatori espliciti dei filtri e della paginazione della dashboard |
| `ExtractNutrientsRequestValidator` | Validatore esplicito del body di `extract-nutrients` |
| `FoodService` | Logica applicativa: dashboard, dettaglio completo, nomi simili, insert/update/delete |
| `VisionExtractionService` | Orchestrazione dell'estrazione: cache, scelta provider, normalizzazione risultato |
| `VisionProviderFactory` | Seleziona l'implementazione `IVisionProvider` in base a `ProviderKey` |
| `DrRepository` (`DrRepository.Food.cs`) | Accesso dati EF Core |
| `DrNutrizioNinoContext` | `DbContext`, registrato via `AddDbContextFactory` |
| `FoodInfo`, `FoodDashboardInfo`, `FoodSuggestionDto`, `ExtractionResultDto` | Modelli di risposta |
| `FoodDashboardFilter`, `DashboardPage`, `PagedResult` | Modelli dei filtri, della pagina richiesta e della risposta paginata |
| `ClaimsPrincipalExtensions.GetUserId()` | Estrae l'id utente dal token per i controlli di ownership |

Gli alimenti hanno un proprietario opzionale (`OwnerId`). Modifica ed eliminazione restituiscono `403 Forbidden` se l'alimento ha un proprietario diverso dal chiamante. Un alimento senza proprietario è modificabile ed eliminabile da qualunque utente autenticato.

## 3. Descrizione endpoint

| Metodo | URL | Auth | Descrizione | Parametri | Risposta |
|--------|-----|------|-------------|-----------|----------|
| GET | `/api/v1/foods/{id}` | anonima | Dettaglio completo (nutrienti, supermercati, categorie) | `id` (route, Guid) | `200` `FoodInfo` · `404` |
| GET | `/api/v1/foods/dashboard` | anonima | Elenco dashboard; con token valorizza `isOwner` | Query, tutti opzionali: `name` (match parziale senza distinzione di maiuscole), `brandIds`, `categoryIds`, `supermarketIds` (Guid ripetibili: `brandIds=a&brandIds=b`). Valori della stessa lista in OR, filtri diversi in AND; senza filtri restituisce tutti gli alimenti. Massimo 50 caratteri per il nome e 50 id per lista | `200` lista dashboard (anche vuota) · `400` filtri non validi |
| GET | `/api/v1/foods/dashboard/page` | anonima | Una pagina della dashboard (griglia della pagina Alimenti), ordinata per nome e poi per id | Query: `page` (da 1 a 1000000, default 1), `pageSize` (1–100, default 15) e gli stessi filtri opzionali di `dashboard` | `200` `{ items, totalCount, page, pageSize }`, dove `totalCount` conta tutti gli alimenti filtrati · `400` pagina o filtri non validi |
| GET | `/api/v1/foods/dashboard/{id}` | anonima | Singola riga dashboard | `id` (route, Guid) | `200` riga dashboard · `404` |
| GET | `/api/v1/foods/similar` | anonima | Fino a 8 alimenti con nome simile. Con meno di 2 caratteri (dopo il trim) o query vuota restituisce lista vuota | `query` (query, opzionale) | `200` `IList<FoodSuggestionDto>` · `429` |
| GET | `/api/v1/foods/newgui` | anonima | Genera un nuovo Guid come stringa per la GUI | — | `200` `string` |
| GET | `/api/v1/foods/getnewfood` | anonima | Template di alimento vuoto, con l'elenco dei nutrienti | — | `200` `FoodInfo` |
| POST | `/api/v1/foods/Create` | JWT | Crea un alimento con i nutrienti collegati; il proprietario è il chiamante | body `FoodInfo` | `200` `Guid` · `401` · `409` nome duplicato |
| PUT | `/api/v1/foods/{id}` | JWT | Aggiorna alimento e nutrienti | `id` (route, Guid), body `FoodInfo` | `200` · `400` id di route diverso da quello del body · `401` · `403` · `404` · `409` |
| DELETE | `/api/v1/foods/{id}` | JWT | Cancellazione logica dell'alimento (`IsDeleted`) | `id` (route, Guid) | `200` · `401` · `403` · `409` alimento ingrediente di una ricetta |
| POST | `/api/v1/foods/{id}/clone` | JWT | Copia l'alimento assegnandolo al chiamante, con suffisso " (copia)" | `id` (route, Guid) | `201` `FoodInfo` (con l'id della copia) · `401` · `404` |
| POST | `/api/v1/foods/extract-nutrients` | JWT | Estrae i nutrienti da un'immagine di etichetta | body `{ base64Image, providerKey, mediaType }` | `200` `ExtractionResultDto` · `400` · `401` · `422` · `429` |

### Regole e codici di errore

- **Nome duplicato (`409`).** Creazione e aggiornamento confrontano il nome senza distinguere le maiuscole; in aggiornamento l'alimento stesso è escluso dal confronto (`excludeId` = id del body). Titolo `Nome duplicato`.
- **Ownership (`403`).** `PUT` e `DELETE` leggono il proprietario dell'alimento: se esiste ed è diverso dal chiamante la risposta è `403` con corpo `ProblemDetails` (dedotto dal codice, non provato). Per un id inesistente (o già cancellato) il proprietario risulta nullo: `DELETE` risponde comunque `200`, `PUT` prosegue e restituisce `404`.
- **Cancellazione logica.** `DELETE` non toglie la riga: imposta `IsDeleted = true` e `UpdatedAt` si aggiorna, così l'app Android riceve l'alimento come tombstone nel pull `sync/foods`. Un filtro globale del `DbContext` nasconde gli alimenti cancellati a tutte le letture. Le voci di diario (di qualunque utente) che puntano all'alimento perdono il `FoodId` (diventano voci senza sorgente) e anche il loro `UpdatedAt` si aggiorna; conservano però nome, grammi e lo snapshot dei nutrienti, quindi i totali dei giorni già registrati non cambiano (vedi `endpoint-diary.md`).
- **Misure casalinghe.** Ogni alimento può avere misure proprie ("cucchiaio = 20 g") che il diario usa per registrare in misura. Si leggono e si scrivono con `GET/POST foods/{id}/measures` e `PUT/DELETE measures/{id}`, con la stessa regola di proprietà di `PUT {id}` (vedi `endpoint-measures.md`). `FoodInfo` non le contiene. Cancellare l'alimento non tocca le misure, le voci di diario già registrate tengono grammi e snapshot dei nutrienti.
- **Alimento in uso (`409`).** Se l'alimento è ingrediente di una ricetta la cancellazione è rifiutata con titolo `Alimento in uso`: va tolto prima dalle ricette.
- **Coerenza degli id (`400`).** Un filtro sull'endpoint `PUT {id}` confronta l'id di route con `foodInfo.id` e risponde `400` (titolo `Invalid Request`) se differiscono. Il filtro scatta prima di ownership e controllo del nome.
- **Clone.** Il nome della copia è `"<nome originale> (copia)"`. Non c'è un controllo di unicità né di lunghezza sul nome della copia: Da verificare cosa accade se il nome supera il limite della colonna o se esiste già una copia con lo stesso nome.
- **Creazione.** Non c'è un validatore esplicito sul body di `POST Create`: oltre al nome duplicato il codice non controlla lunghezze o valori (Da verificare i limiti applicati dal database).
- **Ricette obsolete.** Se `PUT {id}` cambia i nutrienti dell'alimento (numero, tipo o quantità), le ricette che lo usano sono marcate obsolete (vedi `endpoint-recipes.md`).
- **Rate limiting.** `GET similar` usa la policy `food-search` (30 richieste al minuto, finestra scorrevole); `POST extract-nutrients` usa la policy `vision` (3 richieste al minuto). I contatori sono **globali, condivisi da tutti gli utenti**, non per utente. Superato il limite: `429`.
- **Errori del database (`503`).** Il `DatabaseExceptionHandler` traduce in `503` con titolo `Base Dati non pronta` ogni errore SQL Server, anche incapsulato in un'altra eccezione, e le `InvalidOperationException` il cui messaggio cita `sql`, `connection` o `database`. Quindi anche un errore sui dati (vincolo violato, testo troppo lungo) risulta `503` (dedotto dal codice, non provato).

### POST extract-nutrients

Body:

```json
{ "base64Image": "<immagine in base64>", "providerKey": "ollama", "mediaType": "image/jpeg" }
```

- `base64Image` e `providerKey` sono obbligatori (`ExtractNutrientsRequestValidator`): se vuoti o solo spazi, o se `base64Image` supera 14.000.000 caratteri (circa 10 MB di immagine), la risposta è `400` `ValidationProblem` con gli errori per campo (`base64Image`, `providerKey`). `mediaType` vale `image/jpeg` se omesso e non ha regole.
- `providerKey` è una delle chiavi di `GET /api/v1/vision/providers` (vedi `endpoint-vision.md`). Una chiave sconosciuta ricade su `ollama`.
- Se l'estrazione non produce nutrienti (immagine non riconosciuta, risposta vuota o errore del provider) la risposta è `422`: `Etichetta non riconosciuta. Verifica che l'immagine sia una tabella nutrizionale.` Le estrazioni senza nutrienti non entrano in cache.
- `ExtractionResultDto`: `nutrients` (`name`, `value`, `unit`, `convertedValue`, `canonicalUnit`, `matchedNutrientId`, `confidenceScore`, `status`) e `rawJson`. `status` vale `Matched`, `IncompleteMatch` o `Unrecognized`.

## 4. Flusso endpoint

Lettura dashboard:

```mermaid
flowchart LR
    A[GET /foods/dashboard] --> B[FoodService]
    B --> C[DrRepository]
    C --> D[(DrNutrizioNinoContext)]
    D --> E[FoodDashboardInfo]
    E --> F[FoodDashboardResponse + IsOwner]
    F --> G[200 OK]
```

Creazione e aggiornamento:

```mermaid
flowchart LR
    A[POST /foods/Create<br/>PUT /foods/id] --> T{Token valido}
    T -- no --> U[401]
    T -- sì --> B{PUT: id route = id body}
    B -- no --> C[400 ProblemDetails]
    B -- sì --> D{PUT: chiamante = OwnerId}
    D -- no --> E[403 Forbidden]
    D -- sì --> F{Nome già usato}
    F -- sì --> G[409 ProblemDetails]
    F -- no --> H[FoodService]
    H --> I[DrRepository]
    I --> J[(DrNutrizioNinoContext)]
    J --> K[200 / Guid creato]
    I -.PUT: alimento assente.-> L[404]
```

> `dashboard`, `dashboard/page` ed `extract-nutrients` usano validatori espliciti (`IValidator<T>`). `POST Create` e `PUT {id}` no: i controlli sono inline nell'handler e, per `PUT {id}`, in un `AddEndpointFilter`.

Estrazione nutrienti da immagine:

```mermaid
flowchart LR
    A[POST /foods/extract-nutrients] --> B{Base64Image e<br/>ProviderKey valorizzati}
    B -- no --> C[400 BadRequest]
    B -- sì --> D[VisionExtractionService]
    D --> E{Cache hit<br/>hash + provider}
    E -- sì --> F[ExtractionResultDto da cache]
    E -- no --> G[VisionProviderFactory]
    G --> H[IVisionProvider:<br/>Ollama / Claude / Azure]
    H --> I[ExtractionResultDto]
    I --> J{Nutrienti trovati}
    J -- no --> K[422 Unprocessable Entity]
    J -- sì --> L[200 OK]
```

## 5. Esempi

Per i casi d'uso fare riferimento a `src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.http` e `src/Dr.NutrizioNino.Api/FoodVision.http`.

---
*Revisione v1.8 — 2026-12-30 15:43 — claude-sonnet-5-6 — validatori del gruppo, `403` con `ProblemDetails`, `503` sugli errori SQL, limite di `page`, ricette obsolete; tolto il `404` della dashboard*