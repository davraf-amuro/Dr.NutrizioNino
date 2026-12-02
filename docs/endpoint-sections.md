# Endpoint group: Sections

## 1. Introduzione

Il gruppo `Sections` gestisce le sezioni in cui si articola una giornata alimentare (colazione, spuntino, pranzo, cena e simili). Le sezioni sono un'anagrafica condivisa: la lettura è aperta a tutti gli utenti autenticati, la modifica è riservata agli amministratori. Le usano sia le simulazioni di giornata sia il diario alimentare (che deduce la sezione dall'ora del pasto, vedi `endpoint-diary.md`).

- **Route base:** `api/v1/sections`
- **Tag Scalar:** `Sections`
- **File di mapping:** `Endpoints/DailySimulationSectionEndpoints.cs`
- **Versione API:** v1

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `DailySimulationSectionEndpoints` | Mapping e risposte `ProblemDetails` |
| `DailySimulationSectionService` | Logica applicativa: elenco, creazione, riordino, rinomina, soft-delete |
| `DrRepository` (`DrRepository.DailySimulation.cs`) | Accesso dati EF Core |
| `DailySimulationSection` | Entità EF Core |
| `SimulationSectionDto`, `CreateSimulationSectionDto`, `UpdateSimulationSectionDto`, `SimulationSectionReorderItem` | DTO di richiesta e risposta |

L'eliminazione è logica (soft-delete): `IsActive` passa a `false`, la sezione esce da `GET active` ma resta nell'elenco completo e referenziabile dalle voci già create.

## 3. Descrizione endpoint

| Metodo | URL | Auth | Descrizione | Parametri | Risposta |
|--------|-----|------|-------------|-----------|----------|
| GET | `/api/v1/sections` | JWT | Elenco di tutte le sezioni (attive e non), ordinate per `displayOrder` | — | `200` `IList<SimulationSectionDto>` (`id`, `name`, `displayOrder`, `isActive`) |
| GET | `/api/v1/sections/active` | JWT | Elenco delle sole sezioni attive | — | `200` `IList<SimulationSectionDto>` |
| POST | `/api/v1/sections` | Admin | Crea una sezione, attiva, in coda all'ordine | body `{ name }` | `201` `{ id }` · `400` · `401` · `403` |
| PUT | `/api/v1/sections/reorder` | Admin | Riordina le sezioni | body `[{ id, displayOrder }]` | `200` · `401` · `403` |
| PUT | `/api/v1/sections/{id}` | Admin | Rinomina una sezione | `id` (route, Guid), body `{ name }` | `200` · `400` · `401` · `403` · `404` |
| DELETE | `/api/v1/sections/{id}` | Admin | Soft-delete di una sezione | `id` (route, Guid) | `200` · `401` · `403` · `404` |

**Autenticazione:** l'intero gruppo richiede un token valido (`RequireAuthorization()` sul `MapGroup`: senza token `401`). `POST`, `PUT /reorder`, `PUT {id}` e `DELETE {id}` richiedono in più la policy `AdminOnly` (ruolo `Admin`): un utente autenticato senza il ruolo riceve `403`.

### Regole

- **Nome.** In creazione e rinomina un nome vuoto o fatto di soli spazi dà `400` (`Nome non valido`, `Il nome è obbligatorio.`); il nome viene troncato dagli spazi ai bordi. Non c'è un controllo di lunghezza né di unicità nel codice: Da verificare i limiti del database.
- **Ordine.** La nuova sezione prende `displayOrder` = massimo esistente + 1 (1 se non ce ne sono).
- **Riordino.** Per ogni elemento del body si aggiorna `displayOrder` della sezione con quell'id; gli id inesistenti sono ignorati in silenzio e non si verifica la coerenza della numerazione. Risponde sempre `200`.
- **Rotte con `{id:guid}`.** Un id che non è un Guid non corrisponde alla rotta (risposta `404` del routing, non del codice applicativo).
- **Rinomina e delete.** Sezione inesistente → `404` `Sezione non trovata.` Il soft-delete di una sezione già disattivata risponde `200`.

## 4. Flusso endpoint

```mermaid
flowchart LR
    A[GET /sections<br/>GET /sections/active] --> B{Token valido}
    B -- no --> C[401]
    B -- sì --> D[DailySimulationSectionService]
    D --> E[(DrNutrizioNinoContext)]
    E --> F[SimulationSectionDto]
    F --> G[200 OK]
```

```mermaid
flowchart LR
    A[POST / PUT / DELETE su /sections] --> B{Ruolo Admin}
    B -- no token --> C[401]
    B -- no ruolo --> I[403 Forbidden]
    B -- sì --> D{Nome non vuoto<br/>POST e PUT id}
    D -- no --> E[400 ProblemDetails]
    D -- sì --> F[DailySimulationSectionService]
    F --> G[(DrNutrizioNinoContext)]
    G --> H[200 / 201]
    F -.PUT/DELETE: sezione assente.-> J[404]
```

> Il gruppo non usa `IValidator<T>`: i controlli sull'input sono inline nell'handler.

## 5. Esempi

Nessun file `.http` dedicato a questo gruppo.

---
*Revisione v1.1 — 2026-12-02 03:43 — claude-sonnet-5-5 — allineamento al codice: auth per rotta, 401/403/404, regole di nome, ordine e riordino*
