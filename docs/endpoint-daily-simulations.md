# Endpoint group: DailySimulations

## 1. Introduzione

Il gruppo `DailySimulations` gestisce le simulazioni di giornata alimentare: insiemi di alimenti e ricette distribuiti nelle sezioni del giorno (colazione, pranzo, cena e così via) di cui si vedono i nutrienti voce per voce. Oltre al CRUD, espone la gestione delle singole voci, la clonazione e il confronto dei nutrienti tra due simulazioni.

- **Route base:** `api/v1/daily-simulations`
- **Tag Scalar:** `DailySimulations`
- **File di mapping:** `Endpoints/DailySimulationEndpoints.cs`
- **Versione API:** v1
- **Autenticazione:** JWT su tutto il gruppo (`RequireAuthorization()` sul `MapGroup`)

Le simulazioni sono **separate dal diario alimentare** (`endpoint-diary.md`): il diario registra ciò che l'utente ha mangiato, le simulazioni sono prove di giornata.

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `DailySimulationEndpoints` | Mapping, controlli di ownership e di quantità, risposte `ProblemDetails` |
| `DailySimulationService` | Logica applicativa: CRUD, voci, creazione della copia dei nutrienti, confronto |
| `DrRepository` (`DrRepository.DailySimulation.cs`) | Accesso dati EF Core |
| `DailySimulation`, `DailySimulationEntry`, `DailySimulationEntryNutrient` | Entità EF Core |
| `DailySimulationListItemDto`, `DailySimulationDetailDto`, `DailySimulationCompareDto` | DTO di risposta |
| `CreateDailySimulationDto`, `RenameDailySimulationDto`, `AddSimulationEntryDto`, `UpdateEntryQuantityDto` | DTO di richiesta |

**Copia propria dei nutrienti.** Ogni voce salva `SourceType` (0 = alimento, 1 = ricetta), `SourceId`, `SourceName` e le righe `DailySimulationEntryNutrient` calcolate al momento dell'inserimento (quantità × nutriente ÷ quantità di riferimento, arrotondata a 4 decimali). Se l'alimento o la ricetta cambiano dopo, le voci già inserite **non cambiano**: nome e nutrienti restano quelli della copia. Quando si cambia la quantità della voce (`PUT .../entries/{entryId}`) la copia viene scalata in proporzione (`valore × nuoviGrammi ÷ vecchiGrammi`, 4 decimali) senza rileggere la sorgente: una modifica successiva dell'alimento o della ricetta non entra nella simulazione, che funziona anche se la sorgente è stata eliminata.

Le sezioni sono gestite dal gruppo `Sections` (`endpoint-sections.md`); le soglie dei grafici dal gruppo `NutritionalTarget`.

## 3. Descrizione endpoint

| Metodo | URL | Descrizione | Parametri | Risposta |
|--------|-----|-------------|-----------|----------|
| GET | `/api/v1/daily-simulations` | Elenco delle simulazioni dell'utente | — | `200` `IList<DailySimulationListItemDto>` (`id`, `name`, `createdAt`, `entryCount`) · `403` se il token non ha un id utente |
| POST | `/api/v1/daily-simulations` | Crea una simulazione vuota | body `{ name }` | `201` `{ id }` · `403` |
| GET | `/api/v1/daily-simulations/{id}` | Dettaglio con sezioni, voci e nutrienti di ogni voce | `id` (route, Guid) | `200` `DailySimulationDetailDto` · `403` · `404` |
| PUT | `/api/v1/daily-simulations/{id}` | Rinomina una simulazione | `id`, body `{ name }` | `200` · `403` · `404` |
| DELETE | `/api/v1/daily-simulations/{id}` | Elimina una simulazione | `id` | `200` · `403` · `404` |
| POST | `/api/v1/daily-simulations/{id}/clone` | Copia la simulazione (voci e nutrienti) con nome `"<nome> (copia)"` | `id` | `201` `{ id }` · `403` · `404` |
| POST | `/api/v1/daily-simulations/{id}/entries` | Aggiunge una voce a una sezione | `id`, body `{ sectionId, sourceType, sourceId, quantityGrams }` | `201` `{ id }` · `400` · `403` · `404` |
| PUT | `/api/v1/daily-simulations/{id}/entries/{entryId}` | Cambia la quantità di una voce e scala i nutrienti della copia | `id`, `entryId`, body `{ quantityGrams }` | `200` · `400` · `403` · `404` · `422` |
| DELETE | `/api/v1/daily-simulations/{id}/entries/{entryId}` | Rimuove una voce | `id`, `entryId` | `200` · `403` · `404` |
| GET | `/api/v1/daily-simulations/compare` | Confronta i nutrienti di due simulazioni | `id1`, `id2` (query, Guid) | `200` `DailySimulationCompareDto` · `403` · `404` |

Tutte le rotte rispondono anche `401` senza token valido.

### Regole e codici di errore

- **Ownership.** Ogni rotta con `{id}` legge il proprietario: simulazione inesistente → `404` (`Simulazione non trovata.`), di un altro utente → `403` con corpo `ProblemDetails` (dedotto dal codice, non provato). `GET` elenco, `POST` e `compare` usano l'id utente del token e rispondono `403` se manca.
- **`sourceType`:** `0` = alimento, `1` = ricetta. Nel dettaglio e nell'elenco delle voci il campo è restituito come numero.
- **Aggiunta voce.** `quantityGrams` deve essere maggiore di 0 (`400` `Quantità non valida`). Alimento o ricetta inesistente → `404` `Sorgente non trovata` (`Alimento non trovato.` / `Ricetta non trovata.`). Il codice non verifica che `sectionId` esista né che `sourceType` sia 0 o 1: un valore di `sourceType` diverso da 0 è trattato come ricetta; una sezione inesistente viola la chiave esterna e la risposta è `503` `Base Dati non pronta` (dedotto dal codice, non provato).
- **Modifica quantità.** `quantityGrams` maggiore di 0 (`400`). Voce non trovata (o di un'altra simulazione) → `404` `Voce non trovata.`. I nutrienti della copia sono scalati in proporzione alla quantità precedente, senza consultare la sorgente (nessun errore se è stata eliminata). Se la quantità precedente della voce è ≤ 0 → `422` `Ricalcolo non eseguito`, `Quantità attuale della voce non valida: impossibile ricalcolare.` La voce resta com'era.
- **Rinomina e creazione.** Il nome viene troncato dagli spazi ai bordi; non c'è un controllo esplicito di lunghezza o di nome vuoto nel codice. La colonna accetta al massimo 100 caratteri: oltre, la risposta è `503` `Base Dati non pronta` (dedotto dal codice, non provato).
- **Clone.** Copia voci e nutrienti così come sono (nessun ricalcolo dalle sorgenti) in una transazione; la copia appartiene al chiamante.
- **Confronto.** Considera solo le simulazioni dell'utente: se una delle due non esiste o non è sua la risposta è `404` (`Una o entrambe le simulazioni non trovate.`), non `403`. I due id devono essere diversi: con `id1` uguale a `id2` la risposta è lo stesso `404`. Per ogni nutriente restituisce `sim1Quantity` e `sim2Quantity` (nulli se assenti in quella simulazione) e l'unità.
- **Dettaglio.** Le voci sono raggruppate per sezione (ordine di `DisplayOrder`), e una sezione disattivata (soft-delete) continua a comparire con il suo nome. Non include totali aggregati: il dettaglio riporta i nutrienti per voce.

## 4. Flusso endpoint

Aggiunta di una voce:

```mermaid
flowchart LR
    A[POST /daily-simulations/id/entries] --> B{Token valido}
    B -- no --> C[401]
    B -- sì --> D{Proprietario}
    D -- assente --> E[404]
    D -- altro utente --> F[403]
    D -- ok --> G{quantityGrams > 0}
    G -- no --> H[400 ProblemDetails]
    G -- sì --> I[DailySimulationService]
    I --> J[DrRepository]
    J --> K[(DrNutrizioNinoContext)]
    K --> L[Copia nutrienti della sorgente]
    L --> M[201 Created]
    I -.sorgente assente.-> N[404]
```

Confronto tra due simulazioni:

```mermaid
flowchart LR
    A[GET /daily-simulations/compare<br/>id1, id2] --> B[DailySimulationService]
    B --> C[Carica i nutrienti<br/>delle due simulazioni dell'utente]
    C --> D[DailySimulationCompareDto]
    D --> E[200 OK]
    C -.una delle due assente o non sua.-> F[404 ProblemDetails]
```

> Il gruppo non usa `IValidator<T>`: i controlli sull'input sono inline nell'handler.

## 5. Esempi

Nessun file `.http` dedicato a questo gruppo.

---
*Revisione v1.4 — 2026-12-30 15:42 — claude-sonnet-5-6 — sezione disattivata, confronto, sezione inesistente e lunghezza del nome*
