# Endpoint group: Diary

## 1. Introduzione

Il diario alimentare registra cosa ha mangiato l'utente e quando. Le voci arrivano dal telefono (app dr-photodrop, via `service/diary/entries`, vedi `endpoint-service.md`) o dalla web app.

Una voce ha una **sorgente**: un alimento (`foodId`) oppure una **ricetta** (`recipeId`), mai entrambi. Senza sorgente la voce è **provvisoria**: porta solo il testo libero e va riconciliata con un alimento o una ricetta del DB.

La quantità si esprime in **grammi** o in **misura** ("2 × cucchiaio (40 g)", vedi `endpoint-measures.md`). Con la misura i grammi li calcola il server; la voce conserva misura, quantità ed etichetta accanto ai grammi risolti.

Il diario è uno **storico stabile**: alla registrazione i nutrienti della voce sono fotografati (snapshot) e da quel momento non cambiano più, anche se l'alimento o la ricetta vengono modificati dopo.

- **Route base:** `api/v1/diary`
- **Tag Scalar:** `Diary`
- **File di mapping:** `Endpoints/DiaryEndpoints.cs`
- **Autenticazione:** JWT, `RequireAuthorization()` sul gruppo; ogni operazione riguarda solo le voci dell'utente del token. Senza token `401`; con un token senza id utente `403`.

I dati stanno nella tabella `FoodDiaryEntries`; i nutrienti fotografati in `DiaryEntryNutrients` (una riga per voce e nutriente); i totali giornalieri vengono dalla vista `vw_DiaryDailyTotals`, che **somma gli snapshot** delle voci non cancellate.

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `DiaryEndpoints` | Mapping, validazione del corpo, `ProblemDetails` |
| `DiaryService` | Registrazione idempotente, risoluzione di sorgente e quantità, snapshot, correzioni, riconciliazione, totali, selettore |
| `ItemNutrientCalculator` | Calcolo puro, senza accesso ai dati: nutrienti per i grammi mangiati e grammi di una misura. È l'unico punto con la formula |
| `DiaryEntryRequestValidator`, `DiaryEntryUpdateRequestValidator` | Validatori espliciti dei corpi di `POST` e `PUT` |
| `DrRepository` (`DrRepository.Diary.cs`) | Accesso dati; sorgenti dei nutrienti, scrittura dello snapshot, selettore, totali dalla vista `vw_DiaryDailyTotals` |
| `RecipeService` | Ricalcolo di una ricetta con nutrienti obsoleti prima di fotografarla |
| `NutritionalTargetService` | Fabbisogno dell'utente restituito con i totali |
| `FoodDiaryEntry`, `DiaryEntryNutrient`, `DiaryDailyTotal` | Entità (voce e riga di snapshot) e vista |

## 3. Descrizione endpoint

| Metodo | URL | Descrizione | Parametri | Risposta |
|--------|-----|-------------|-----------|----------|
| GET | `/api/v1/diary` | Voci del giorno, ordinate per `eatenAt` | `day` (query, `YYYY-MM-DD`) | `200` `[DiaryEntryDto]` (campi sotto) · `403` |
| GET | `/api/v1/diary/day` | Dettaglio del giorno per la pagina Diario: voci, nutrienti degli snapshot per voce e fabbisogno | `day` (query, `YYYY-MM-DD`) | `200` `{ day, entries: [DiaryEntryDto], nutrients: [{ nutrientId, name, unit, order }], values: [{ entryId, nutrientId, quantity }], target \| null }` · `403` |
| GET | `/api/v1/diary/totals` | Totali per nutriente e fabbisogno | `day` (query, `YYYY-MM-DD`) | `200` `{ day, totals: [{ nutrientId, name, unit, total }], target: { kcal, carbs, protein, fiber, fat, ranges } \| null }` · `403` |
| GET | `/api/v1/diary/items` | Selettore unificato: alimenti e ricette visibili all'utente con le loro misure | — | `200` `[DiaryItemDto]` (campi sotto) · `403` |
| GET | `/api/v1/diary/unresolved` | Voci provvisorie dell'utente (né alimento né ricetta), dalla più vecchia | — | `200` stesso formato della lista · `403` |
| POST | `/api/v1/diary/entries` | Registra una voce. Come l'endpoint di servizio, ma `id` facoltativo (generato se manca); origine `web` | body `DiaryEntryRequest` | `201` `{ id, created: true }` (voce creata) · `200` `{ id, created: false }` (id già presente) · `400` · `403` · `409` |
| PUT | `/api/v1/diary/entries/{id}` | Corregge o riconcilia una voce; i campi assenti restano invariati | `id` (route, Guid), body `DiaryEntryUpdateRequest` | `200` voce aggiornata · `400` · `403` · `404` |
| DELETE | `/api/v1/diary/entries/{id}` | Elimina la voce (cancellazione logica) | `id` (route, Guid) | `200` · `403` · `404` |
| GET | `/api/v1/diary/days` | Dashboard: riepilogo dei giorni con voci nell'intervallo, dal più recente | `from`, `to` (query, `YYYY-MM-DD`, estremi inclusi) | `200` `DiaryDaysDto` (campi sotto) · `400` · `403` |
| GET | `/api/v1/diary/analysis` | Analisi per pasto e per giorno di 1–8 giorni, per il confronto | `days` (query ripetuta: `days=2026-12-14&days=2026-12-15`) | `200` `DiaryAnalysisDto` (campi sotto) · `400` · `403` |

Tutte le rotte rispondono anche `401` senza token. Con un `day` mancante o non valido il binding della query dà `400` (Da verificare il corpo della risposta).

### Analisi del diario (`days`, `analysis`)

I due endpoint servono la pagina web **Analisi diario** (`/diary/analysis`). Non scrivono nulla: sommano gli **snapshot** delle voci non cancellate dell'utente, con la stessa regola del giorno della vista `vw_DiaryDailyTotals` (`CAST(EatenAt AS DATE)`), quindi i totali coincidono con `GET diary/totals`. I valori sono arrotondati come in `diary/totals`.

`DiaryDaysDto`: `{ days: [DiaryDaySummaryDto], target: { kcal, carbs, protein, fiber, fat, ranges } | null }` (`target` è l'obiettivo valido **oggi**; `ranges` è descritto in `endpoint-nutritional-target.md`), con:

| Campo | Significato |
|-------|-------------|
| `day` | Giorno (`YYYY-MM-DD`); compaiono solo i giorni con almeno una voce |
| `entryCount` | Voci del giorno, provvisorie comprese |
| `mealCount` | Pasti: sezioni distinte con voci (le voci senza sezione contano come un pasto) |
| `unresolvedCount` | Voci provvisorie: non hanno snapshot, quindi i totali del giorno sono sottostimati |
| `kcal`, `protein`, `carbs`, `fat`, `fiber`, `sugars`, `salt` | Somme dei nutrienti Energia, Proteine, Carboidrati, Grassi, Fibre, Zuccheri, Sale (0 se assenti) |
| `target` | Obiettivo valido in quel giorno, `null` se non c'era |

`DiaryAnalysisDto`: `{ nutrients, target, days }`.

- `nutrients`: `[{ nutrientId, name, unit, order }]`, i nutrienti presenti negli snapshot dei giorni richiesti, ordinati per `order` (= `PositionOrder` dell'anagrafica).
- `days`: tutti i giorni richiesti in ordine cronologico, `{ day, entryCount, unresolvedCount, sections, totals, target }`, con l'obiettivo valido in quel giorno. Un giorno senza voci ha `entryCount: 0` e `sections`/`totals` vuoti.
- `sections`: `[{ sectionId, sectionName, order, values: [{ nutrientId, total }] }]`, ordinate per `DisplayOrder` della sezione; le voci senza sezione sono in "Senza sezione", in fondo.
- `values` e `totals` sono **densi**: contengono tutti i nutrienti di `nutrients` (0 se assente). La somma dei `values` delle sezioni è uguale a `totals` a meno dell'arrotondamento: gli snapshot hanno 4 decimali e ogni valore (sezione e totale) è arrotondato a 3 decimali per conto suo, quindi lo scarto è al massimo 0,0005 per ogni valore arrotondato. `totals` è arrotondato come in `diary/totals` e coincide con esso.

Validazioni (`Validators/DiaryAnalysisQueryValidators.cs`): in `days`, `from` e `to` obbligatori, `from ≤ to`, intervallo di al massimo 366 giorni; in `analysis`, da 1 a 8 date, tutte diverse. Altrimenti `400` `ValidationProblem`.

Le elaborazioni di presentazione (percentuali dei macro sulle kcal calcolate dai macro con 4/4/9 kcal/g, posizione rispetto al range dell'obiettivo del giorno (`target.ranges`), media/min/max, giorni probabilmente incompleti) le calcola il frontend in `modules/diary/diaryAnalysis.ts`, non l'API.

### Risposte

`DiaryEntryDto` (lista del giorno, voci provvisorie, risposta di `PUT`):

```json
{ "id": "guid",
  "eatenAt": "2026-12-01T13:05:00+01:00",
  "sectionId": "guid | null", "sectionName": "Pranzo | null",
  "foodId": "guid | null",
  "foodName": "Ovomaltina proteica",
  "grams": 40,
  "kcal": 148.2,
  "recipeId": "guid | null",
  "measureId": "guid | null",
  "measureLabel": "cucchiaio | null",
  "measureQuantity": 2 }
```

- `foodName` è il nome mostrato (alimento o ricetta) com'era alla registrazione.
- `kcal` viene dallo **snapshot** (nutriente `Energia`), già riferito ai grammi mangiati; `null` per le voci provvisorie.
- `recipeId`, `measureId`, `measureLabel`, `measureQuantity` sono `null` quando non applicabili. `measureLabel` e `measureQuantity` restano anche se la misura viene poi cancellata (`measureId` torna `null`): la riga del diario si legge ancora "2 × cucchiaio (40 g)".

`DiaryItemDto` (`GET diary/items`):

```json
{ "type": "food | recipe",
  "id": "guid",
  "name": "Ovomaltina proteica",
  "detail": "marca | null",
  "measures": [ { "id": "guid", "name": "cucchiaio", "grams": 20, "displayOrder": 0 } ],
  "lastMeasureId": "guid | null" }
```

`detail` è la marca per gli alimenti, `null` per le ricette. `lastMeasureId` è la misura che l'utente ha usato per ultima per quella sorgente (voce più recente per `eatenAt`), `null` se non ne ha mai usate: serve a preimpostare il selettore. L'elenco comprende gli alimenti e le ricette senza proprietario o dell'utente: prima gli alimenti poi le ricette, ciascun gruppo per nome.

### Corpi

`POST` (`DiaryEntryRequest`):

```json
{ "id": "guid | omesso",
  "eatenAt": "2026-12-01T13:05:00+01:00",
  "foodId": "guid | null",
  "recipeId": "guid | null",
  "foodName": "string | null",
  "grams": 80,
  "measureId": "guid | null",
  "measureQuantity": 2,
  "sectionId": "guid | null" }
```

`PUT` (`DiaryEntryUpdateRequest`): `{ foodId?, recipeId?, foodName?, grams?, measureId?, measureQuantity?, sectionId?, eatenAt? }`.

Sorgente e quantità:

- **Sorgente:** `foodId` oppure `recipeId`, mai entrambi. Nessuno dei due = voce provvisoria con `foodName`.
- **Quantità in misura:** `measureId` + `measureQuantity`. Il server calcola `grams = measureQuantity × grammi della misura` (arrotondato a 1 decimale); i `grams` eventualmente inviati sono **ignorati**. La misura deve appartenere all'alimento o alla ricetta della voce.
- **Quantità in grammi:** `grams`, senza misura.

### Validazioni

Eseguite per prime, prima di leggere i dati; errore → `400` `ValidationProblem` con gli errori per campo (`id`, `eatenAt`, `grams`, `foodId`, `recipeId`, `foodName`, `measureId`, `measureQuantity`, `sectionId`).

| Campo | Regola in creazione (`POST`) | Regola in correzione (`PUT`, solo se presente) |
|-------|------------------------------|-----------------------------------------------|
| `id` | se presente, non vuoto (`Guid.Empty` rifiutato) | — (è nella route) |
| `eatenAt` | obbligatorio, con offset; non oltre ora + 1 giorno | valido e non oltre ora + 1 giorno |
| `grams` | obbligatorio **solo senza `measureId`**; maggiore di 0 anche dopo l'arrotondamento a 1 decimale, al massimo 5000 | stessa regola, se presente |
| `foodId` | se presente, non vuoto | se presente, non vuoto |
| `recipeId` | se presente, non vuoto; mai insieme a `foodId` | stessa regola |
| `foodName` | obbligatorio se mancano sia `foodId` sia `recipeId`; dopo il trim al massimo 100 caratteri | da 1 a 100 caratteri dopo il trim |
| `measureId` | se presente, non vuoto, con `measureQuantity` e con una sorgente (`foodId` o `recipeId`) | se presente, non vuoto, con una quantità (nel corpo o già sulla voce) |
| `measureQuantity` | maggiore di 0 anche dopo l'arrotondamento a 2 decimali, al massimo 100; richiede `measureId` | stessa regola; da sola cambia la quantità della misura già sulla voce |
| `sectionId` | se presente, non vuoto | se presente, non vuoto |

### Regole e codici di errore

- **Errori di dominio (`400` `Voce di diario non valida`).** `foodId` o `recipeId` inesistente o non visibile all'utente (alimenti e ricette senza proprietario o suoi), `sectionId` inesistente, `foodName` su una voce già riconciliata (per cambiare sorgente si passa `foodId` o `recipeId`), misura inesistente o **non appartenente** all'alimento o alla ricetta della voce, misura che risolve a più di 5000 g o a 0 g dopo l'arrotondamento, ricetta o alimento della voce non più esistenti quando serve ricalcolare lo snapshot dalla sorgente e la voce non ne ha uno da scalare.
- **Idempotenza (`POST`).** Se l'`id` esiste già per lo stesso utente non si scrive nulla e la risposta riporta `created: false`; se appartiene a un altro utente → `409`. Come l'endpoint di servizio, il web risponde `201` se la voce è stata creata e `200` se l'`id` esisteva già.
- **Voce di un altro utente.** `PUT` e `DELETE` rispondono `404`, come se non esistesse.
- **Sezione.** Se `sectionId` manca la sezione si deduce con `Services/SectionClock.cs` dall'ora locale di `eatenAt` (con il suo offset): vince la sezione attiva con l'orario di inizio (`StartTime`) più alto non oltre l'ora del pasto. Se l'ora precede la prima sezione vale l'ultima (giro di mezzanotte). Senza sezioni attive con orario non si deduce nulla e la voce resta senza sezione. Esempio con gli orari attuali (solo indicativi): Colazione 05:00, Spuntino 10:00, Pranzo 12:00, Merenda 16:00, Cena 19:00, Pasto notturno 22:30; un pasto alle 13:05 va in Pranzo, uno alle 03:00 in Pasto notturno. In `PUT`, una `sectionId` data deve esistere.
- **Cancellazione logica.** `DELETE` non rimuove la riga: imposta `IsDeleted` e un interceptor aggiorna `UpdatedAt`. La voce sparisce da tutte le letture (filtro globale) e il telefono la riceve come tombstone (`isDeleted`) nel pull del diario. L'`id` resta occupato: un `POST` con lo stesso `id` dello stesso utente risponde `created: false`.
- **Riconciliazione.** `PUT` con `foodId` o `recipeId` su una voce provvisoria imposta la sorgente e copia il suo nome in `foodName`; lo snapshot viene creato in quel momento e `kcal` diventa valorizzato.
- **Snapshot dei nutrienti.** Alla registrazione di una voce con sorgente il server calcola i nutrienti con `ItemNutrientCalculator` e li salva in `DiaryEntryNutrients` (`NutrientsSnapshotAt` registra quando):
  - alimento: `valore del nutriente × grammi ÷ quantità di riferimento dell'alimento` (di norma 100);
  - ricetta: `valore del nutriente della ricetta × grammi ÷ peso effettivo della ricetta`, dove il peso effettivo è il **peso cotto** se presente (i grammi sono "come mangiati"). Se i nutrienti della ricetta sono obsoleti (`IsNutritionStale`) la ricetta viene ricalcolata prima;
  - riferimento non positivo: nessun valore, nessuno snapshot.
- **Quando lo snapshot si ricalcola.** Cambiando sorgente, grammi o misura con `PUT` la modifica è trattata come una **nuova registrazione**: lo snapshot è ricalcolato dalla sorgente *attuale*. Cambiando solo `eatenAt` o `sectionId` lo snapshot resta com'è. Grammi senza misura azzerano la misura; cambiando sorgente la misura precedente viene tolta (apparteneva all'altra sorgente). Il ricalcolo esplicito "dalla sorgente" per le voci non toccate non esiste ancora (fase 2).
- **Storico stabile.** Modificare un alimento o una ricetta, o cambiare i grammi di una misura, **non cambia** i totali dei giorni già registrati: `totals` e `kcal` leggono solo gli snapshot.
- **Voci provvisorie.** Senza sorgente la voce non ha snapshot: non entra nei totali e `kcal` è `null`, finché non viene riconciliata.
- **Sorgente cancellata.** La voce conserva nome, grammi, misura e snapshot, quindi i totali non cambiano. Cancellando un alimento le sue voci perdono il `foodId` (diventano di fatto provvisorie ma tengono lo snapshot); una ricetta si cancella in modo logico e le voci conservano il `recipeId`. Se si cambiano i grammi di una voce la cui sorgente non esiste più (dal web o dal sync), lo snapshot dei nutrienti viene **scalato in proporzione** (nuovo = vecchio × nuovi grammi / vecchi grammi), come nelle simulazioni: non c'è più `400`. Dal sync con un nome la voce diventa provvisoria e tiene lo snapshot, scalato se i grammi cambiano.
- **`totals`.** Dalla vista `vw_DiaryDailyTotals` (somma di `DiaryEntryNutrients` per giorno e nutriente, voci non cancellate), ordinato per posizione del nutriente nella scheda alimento, solo valori maggiori di 0, arrotondati a 3 decimali; l'unità è quella di catalogo del nutriente. `target` è l'obiettivo dell'utente **valido nel giorno richiesto** (`NutritionalTargets.ValidFrom`), anche in `diary/day`, ed è `null` se non impostato.
- **`kcal` di una voce.** Riga `Energia` dello snapshot della voce, già riferita ai grammi mangiati; nullo per le voci provvisorie.
- **`day`.** È la data locale di `eatenAt` (con l'offset registrato).
- **Grammi.** Arrotondati a 1 decimale al salvataggio; con una misura sono `quantità × grammi della misura`, arrotondati a 1 decimale.

## 4. Flusso endpoint

```mermaid
flowchart LR
    A[POST /diary/entries<br/>PUT /diary/entries/id] --> T{Token valido}
    T -- no --> U[401]
    T -- sì --> V{Validator}
    V -- no --> B[400 ValidationProblem]
    V -- sì --> C[DiaryService]
    C --> D{Alimento o ricetta,<br/>misura e sezione esistono}
    D -- no --> E[400 ProblemDetails]
    D -- sì --> M[Grammi da misura<br/>+ snapshot nutrienti]
    M --> F[DrRepository]
    F --> G[(DrNutrizioNinoContext)]
    G --> H[201 / 200]
    F -.PUT/DELETE: voce di altri o assente.-> I[404]
    F -.POST: id di un altro utente.-> J[409]
```

## 5. Test

`DiaryValidatorsTest` (validatori), `ServiceAndDiaryAuthorizationTest` (`401` senza token e con la chiave di servizio), `ItemNutrientCalculatorTest` (formula, unitario). Con database, `DiarySnapshotDatabaseTest`: snapshot da alimento e da ricetta con peso cotto, misura con grammi calcolati dal server, misura di un'altra sorgente rifiutata, storico stabile dopo la modifica dell'alimento, voce provvisoria senza snapshot fino alla riconciliazione, app vecchia su una voce di ricetta, selettore `diary/items`. Analisi: `DiaryAnalysisValidatorsTest` (limiti di intervallo e numero di date) e, con database, `DiaryAnalysisDatabaseTest` (somme e ordine dei giorni, coerenza con `diary/totals`, voci di altri utenti e cancellate escluse, somma dei pasti = totale del giorno, giorni vuoti e con sole voci provvisorie). Dettaglio del giorno: `DiaryDayDetailDatabaseTest` (valori per voce uguali agli snapshot e nutrienti in ordine di scheda, voce provvisoria senza valori, voci di altri utenti, cancellate e di altri giorni escluse, giorno vuoto).

---
*Revisione v1.9 — 2026-12-30 11:54 — claude-opus-5-6 — obiettivo per giorno, fibre e range nelle risposte*
