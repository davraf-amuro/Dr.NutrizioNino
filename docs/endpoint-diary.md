# Endpoint group: Diary

## 1. Introduzione

Il diario alimentare registra cosa ha mangiato l'utente e quando. Le voci arrivano dal telefono (app dr-photodrop, via `service/diary/entries`, vedi `endpoint-service.md`) o dalla web app. Una voce senza alimento (`foodId` nullo) è **provvisoria**: porta solo il testo libero e va riconciliata con un alimento del DB.

- **Route base:** `api/v1/diary`
- **Tag Scalar:** `Diary`
- **File di mapping:** `Endpoints/DiaryEndpoints.cs`
- **Autenticazione:** JWT, `RequireAuthorization()` sul gruppo; ogni operazione riguarda solo le voci dell'utente del token. Senza token `401`; con un token senza id utente `403`.

I dati stanno nella tabella `FoodDiaryEntries`; i totali giornalieri vengono dalla vista `vw_DiaryDailyTotals`.

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `DiaryEndpoints` | Mapping, validazione del corpo, `ProblemDetails` |
| `DiaryService` | Registrazione idempotente, correzioni, riconciliazione, totali |
| `DiaryEntryRequestValidator`, `DiaryEntryUpdateRequestValidator` | Validatori espliciti dei corpi di `POST` e `PUT` |
| `DrRepository` (`DrRepository.Diary.cs`) | Accesso dati; totali dalla vista `vw_DiaryDailyTotals` |
| `NutritionalTargetService` | Fabbisogno dell'utente restituito con i totali |
| `FoodDiaryEntry`, `DiaryDailyTotal` | Entità e vista |

## 3. Descrizione endpoint

| Metodo | URL | Descrizione | Parametri | Risposta |
|--------|-----|-------------|-----------|----------|
| GET | `/api/v1/diary` | Voci del giorno, ordinate per `eatenAt` | `day` (query, `YYYY-MM-DD`) | `200` `[{ id, eatenAt, sectionId, sectionName, foodId, foodName, grams, kcal }]` · `403` |
| GET | `/api/v1/diary/totals` | Totali per nutriente e fabbisogno | `day` (query, `YYYY-MM-DD`) | `200` `{ day, totals: [{ nutrientId, name, unit, total }], target: { kcal, carbs, protein, fat } \| null }` · `403` |
| GET | `/api/v1/diary/unresolved` | Voci provvisorie dell'utente, dalla più vecchia | — | `200` stesso formato della lista · `403` |
| POST | `/api/v1/diary/entries` | Registra una voce. Come l'endpoint di servizio, ma `id` facoltativo (generato se manca); origine `web` | body `DiaryEntryRequest` | `201` `{ id, created }` · `400` · `403` · `409` |
| PUT | `/api/v1/diary/entries/{id}` | Corregge o riconcilia una voce; i campi assenti restano invariati | `id` (route, Guid), body `DiaryEntryUpdateRequest` | `200` voce aggiornata · `400` · `403` · `404` |
| DELETE | `/api/v1/diary/entries/{id}` | Elimina la voce (cancellazione logica) | `id` (route, Guid) | `200` · `403` · `404` |

Tutte le rotte rispondono anche `401` senza token. Con un `day` mancante o non valido il binding della query dà `400` (Da verificare il corpo della risposta).

### Corpi

`POST` (`DiaryEntryRequest`):

```json
{ "id": "guid | omesso",
  "eatenAt": "2026-12-01T13:05:00+01:00",
  "foodId": "guid | null",
  "foodName": "string | null",
  "grams": 80,
  "sectionId": "guid | null" }
```

`PUT` (`DiaryEntryUpdateRequest`): `{ foodId?, foodName?, grams?, sectionId?, eatenAt? }`.

### Validazioni

Eseguite per prime, prima di leggere i dati; errore → `400` `ValidationProblem` con gli errori per campo (`id`, `eatenAt`, `grams`, `foodId`, `foodName`, `sectionId`).

| Campo | Regola in creazione (`POST`) | Regola in correzione (`PUT`, solo se presente) |
|-------|------------------------------|-----------------------------------------------|
| `id` | se presente, non vuoto (`Guid.Empty` rifiutato) | — (è nella route) |
| `eatenAt` | obbligatorio, con offset; non oltre ora + 1 giorno | valido e non oltre ora + 1 giorno |
| `grams` | maggiore di 0 anche dopo l'arrotondamento a 1 decimale, al massimo 5000 | stessa regola |
| `foodId` | se presente, non vuoto | se presente, non vuoto |
| `foodName` | obbligatorio se manca `foodId`; dopo il trim al massimo 100 caratteri | da 1 a 100 caratteri dopo il trim |
| `sectionId` | se presente, non vuoto | se presente, non vuoto |

### Regole e codici di errore

- **Errori di dominio (`400` `Voce di diario non valida`).** `foodId` inesistente o non visibile all'utente (alimenti senza proprietario o suoi), `sectionId` inesistente, `foodName` su una voce già riconciliata (per cambiare alimento si passa `foodId`).
- **Idempotenza (`POST`).** Se l'`id` esiste già per lo stesso utente non si scrive nulla e la risposta riporta `created: false`; se appartiene a un altro utente → `409`. Nota: sul web la risposta di una voce già esistente ha comunque status `201` (il codice serializza sempre `201`); è l'endpoint di servizio a distinguere `201`/`200`.
- **Voce di un altro utente.** `PUT` e `DELETE` rispondono `404`, come se non esistesse.
- **Sezione.** Se `sectionId` manca la sezione si deduce con `Services/SectionClock.cs` dall'ora locale di `eatenAt` (con il suo offset): vince la sezione attiva con l'orario di inizio (`StartTime`) più alto non oltre l'ora del pasto. Se l'ora precede la prima sezione vale l'ultima (giro di mezzanotte). Senza sezioni attive con orario non si deduce nulla e la voce resta senza sezione. Esempio con gli orari attuali (solo indicativi): Colazione 05:00, Spuntino 10:00, Pranzo 12:00, Merenda 16:00, Cena 19:00, Pasto notturno 22:30; un pasto alle 13:05 va in Pranzo, uno alle 03:00 in Pasto notturno. In `PUT`, una `sectionId` data deve esistere.
- **Cancellazione logica.** `DELETE` non rimuove la riga: imposta `IsDeleted` e un interceptor aggiorna `UpdatedAt`. La voce sparisce da tutte le letture (filtro globale) e il telefono la riceve come tombstone (`isDeleted`) nel pull del diario. L'`id` resta occupato: un `POST` con lo stesso `id` dello stesso utente risponde `created: false`.
- **Riconciliazione.** `PUT` con `foodId` imposta l'alimento e copia il suo nome in `foodName`. `kcal` diventa valorizzato.
- **`totals`.** Dalla vista `vw_DiaryDailyTotals`, ordinato per posizione del nutriente nella scheda alimento, solo valori maggiori di 0, arrotondati a 3 decimali; l'unità è quella di catalogo del nutriente. `target` viene dal fabbisogno dell'utente (`NutritionalTargets`) ed è `null` se non impostato.
- **`kcal` di una voce.** Nutriente `Energia` dell'alimento × grammi ÷ quantità di riferimento dell'alimento; nullo per le voci provvisorie.
- **`day`.** È la data locale di `eatenAt` (con l'offset registrato).
- **Grammi.** Arrotondati a 1 decimale al salvataggio.

## 4. Flusso endpoint

```mermaid
flowchart LR
    A[POST /diary/entries<br/>PUT /diary/entries/id] --> T{Token valido}
    T -- no --> U[401]
    T -- sì --> V{Validator}
    V -- no --> B[400 ValidationProblem]
    V -- sì --> C[DiaryService]
    C --> D{Alimento e sezione<br/>esistono}
    D -- no --> E[400 ProblemDetails]
    D -- sì --> F[DrRepository]
    F --> G[(DrNutrizioNinoContext)]
    G --> H[201 / 200]
    F -.PUT/DELETE: voce di altri o assente.-> I[404]
    F -.POST: id di un altro utente.-> J[409]
```

## 5. Test

`DiaryValidatorsTest` (validatori), `ServiceAndDiaryAuthorizationTest` (`401` senza token e con la chiave di servizio).

---
*Revisione v1.2 — 2026-12-05 19:30 — claude-sonnet-5-5 — regola di deduzione sezione con StartTime (SectionClock), cancellazione logica*
