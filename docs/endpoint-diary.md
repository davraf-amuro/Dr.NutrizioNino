# Endpoint group: Diary

## 1. Introduzione

Il diario alimentare registra cosa ha mangiato l'utente e quando. Le voci arrivano dal telefono (via `service/diary/entries`, vedi `endpoint-service.md`) o dalla web app. Una voce senza alimento (`FoodId` nullo) è **provvisoria**: porta solo il testo libero e va riconciliata con un alimento del DB.

- **Route base:** `api/v1/diary`
- **Tag Scalar:** `Diary`
- **File di mapping:** `Endpoints/DiaryEndpoints.cs`
- **Autenticazione:** JWT, `RequireAuthorization()`; ogni operazione riguarda solo le voci dell'utente corrente

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `DiaryEndpoints` | Mapping, validazione del corpo, `ProblemDetails` |
| `DiaryService` | Registrazione idempotente, correzioni, riconciliazione, totali |
| `DiaryEntryRequestValidator`, `DiaryEntryUpdateRequestValidator` | Validatori espliciti dei corpi |
| `DrRepository` (`DrRepository.Diary.cs`) | Accesso dati; totali dalla vista `vw_DiaryDailyTotals` |
| `FoodDiaryEntry`, `DiaryDailyTotal` | Entità e vista |

## 3. Descrizione endpoint

| Metodo | URL | Descrizione | Risposta |
|--------|-----|-------------|----------|
| GET | `/api/v1/diary?day=YYYY-MM-DD` | Voci del giorno, ordinate per `eatenAt`. `day` è la data locale di `eatenAt` (con l'offset registrato) | `200` `[{ id, eatenAt, sectionId, sectionName, foodId, foodName, grams, kcal }]`; `kcal` nullo per le voci provvisorie |
| GET | `/api/v1/diary/totals?day=YYYY-MM-DD` | Totali per nutriente e fabbisogno | `200` `{ day, totals: [{ nutrientId, name, unit, total }], target: { kcal, carbs, protein, fat } \| null }` |
| GET | `/api/v1/diary/unresolved` | Voci provvisorie dell'utente, dalla più vecchia | `200` stesso formato della lista |
| POST | `/api/v1/diary/entries` | Come il servizio, ma `id` facoltativo (generato se manca); `Source = web` | `201` `{ id, created }` · `400` · `409` |
| PUT | `/api/v1/diary/entries/{id}` | Corregge `{ foodId?, foodName?, grams?, sectionId?, eatenAt? }`; i campi assenti restano | `200` voce aggiornata · `400` · `404` |
| DELETE | `/api/v1/diary/entries/{id}` | Elimina la voce | `200` · `404` |

Regole:

- `totals` viene da `vw_DiaryDailyTotals`, ordinato per `Nutrients.PositionOrder`, solo `total > 0`, arrotondato a 3 decimali. L'unità è quella di catalogo del nutriente. `target` viene da `NutritionalTargets`.
- `kcal` di una voce = nutriente `Energia` dell'alimento × grammi ÷ quantità di riferimento dell'alimento.
- **Riconciliazione:** `PUT` con `foodId` su una voce provvisoria imposta l'alimento e copia il suo nome in `FoodName`. `foodName` senza `foodId` si accetta solo su una voce ancora provvisoria.
- Un `foodId` inesistente o di un altro utente, o una `sectionId` inesistente, dà `400`.
- Una voce di un altro utente risponde `404` (come se non esistesse).

## 4. Test

`DiaryValidatorsTest`, `ServiceAndDiaryAuthorizationTest`.

---
*Revisione v1.0 — 2026-12-01 — claude-sonnet-5-5*
