# Contratto condiviso: NutrizioNino ↔ photodrop ↔ SPA ↔ skill
Piano: `plan.md` (stessa cartella). Data: 2026-12-01. Fonte unica per i sub-agenti delle Fasi 2-7.

## 1. Autenticazione di servizio (NutrizioNino)
- Nuovo schema `ServiceApiKey`: header `X-Service-Key`, confronto a tempo costante (stesso schema di `Mcp/McpApiKeyAuthenticationHandler.cs`).
- Configurazione:
  - `Service:ApiKey`: in `.env` come `Service__ApiKey`; se manca, gli endpoint di servizio rispondono 401;
  - `Service:OwnerId`: in `.env` come `Service__OwnerId`, l'utente a cui vanno le voci del diario.
- Policy `ServiceOnly`. Il claim NameIdentifier vale `Service:OwnerId`.
- Gli endpoint di servizio stanno sotto `api/v1/service/...`, separati da quelli JWT.

## 2. Endpoint di servizio (usati da photodrop)
Base interna da container: `http://dr-nutrizionino-api:8080` (rete docker `spectre-net`).

| Metodo | Rotta | Risposta |
|---|---|---|
| GET | `api/v1/service/lookups/supermarkets` | 200 `[{ "id": guid, "name": string }]`, ordinati per nome |
| GET | `api/v1/service/lookups/foods` | 200 `[{ "id": guid, "name": string, "detail": string? }]`, `detail` = marca. Solo alimenti, non ricette. Visibili all'owner: OwnerId nullo oppure owner. Ordinati per nome |
| GET | `api/v1/service/lookups/sections` | 200 `[{ "id": guid, "name": string }]`: sezioni attive ordinate per DisplayOrder |
| POST | `api/v1/service/diary/entries` | vedi sotto |

`POST api/v1/service/diary/entries`, corpo JSON:
```json
{ "id": "guid (generato dal telefono, obbligatorio)",
  "eatenAt": "2026-12-01T13:05:00+01:00 (ISO 8601 con offset, obbligatorio)",
  "foodId": "guid | null",
  "foodName": "string ≤100 | null (obbligatorio se foodId è null)",
  "grams": 80,
  "sectionId": "guid | null" }
```
- Validatore FluentValidation (stile `Validators/FoodDraftValidator.cs`):
  - `id` non vuoto;
  - `grams` > 0 e ≤ 5000;
  - `foodId` oppure `foodName` presente;
  - `foodName` ≤ 100;
  - `eatenAt` non oltre ora + 1 giorno.
- `foodId` valorizzato → il nome si prende dal DB; un `foodId` inesistente → 400.
- `sectionId` inesistente → 400.
- `sectionId` nullo → sezione dedotta dall'ora locale di `eatenAt`, se si trova per nome fra le sezioni attive (Colazione < 11:00, Pranzo 11-15, Spuntino 15-18, Cena ≥ 18); altrimenti resta nulla.
- Idempotenza: se l'`id` esiste già → 200 `{ "id", "created": false }`; altrimenti 201 `{ "id", "created": true }`.
- Source = `photodrop`, UserId = `Service:OwnerId`.

## 3. Endpoint JWT (usati dalla SPA)
Problemi (policy `AdminOnly`):
- `GET api/v1/food-issues?status=open|resolved|all&batchId=guid&foodId=guid`. Default `status=open`. Ordine: CreatedAt decrescente. Risposta 200:
  `[{ id, foodId, foodName, code, nutrientId, nutrientName, message, severity, source, batchId, createdAt, resolvedAt, resolvedBy }]`
- `GET api/v1/food-issues/open-counts` → 200 `[{ foodId, openCount }]`, per il badge nella lista alimenti.
- `POST api/v1/food-issues/{id}/resolve` → 200. `ResolvedBy` = nome dell'utente, `ResolvedAt` = ora UTC. 404 se non esiste, 409 se è già risolto.

Diario (`RequireAuthorization`, dati dell'utente corrente):
- `GET api/v1/diary?day=YYYY-MM-DD` → 200 `[{ id, eatenAt, sectionId, sectionName, foodId, foodName, grams, kcal }]`, ordinate per `eatenAt`. `kcal` è nullo per le voci provvisorie. `day` è confrontato con la data locale di `eatenAt`.
- `GET api/v1/diary/totals?day=YYYY-MM-DD` → 200:
  `{ day, totals: [{ nutrientId, name, unit, total }], target: { kcal, carbs, protein, fat } | null }`
  - `totals` viene da `vw_DiaryDailyTotals`, ordinato per `Nutrients.PositionOrder`, solo `total > 0`;
  - `target` viene da `NutritionalTargets`.
- `GET api/v1/diary/unresolved` → voci provvisorie (`FoodId` nullo) dell'utente, stesso formato della lista.
- `POST api/v1/diary/entries` → stesso corpo del servizio, ma `id` facoltativo (generato se manca), Source `web`, UserId = utente corrente. Risposta 201.
- `PUT api/v1/diary/entries/{id}` con corpo `{ foodId?, foodName?, grams?, sectionId?, eatenAt? }` → 200. Impostare `foodId` su una voce provvisoria = riconciliazione: `FoodName` prende il nome dell'alimento. 404 se la voce non è dell'utente.
- `DELETE api/v1/diary/entries/{id}` → 200, 404 se non è dell'utente.

## 4. MCP (tool nuovi o modificati)
- `quick_add_supermarket(name)`: trova senza distinzione di maiuscole e accenti (collation DB CI_AI) oppure crea. Risposta `{ id, name, created }`.
- `report_food_issue(foodId, code, message, severity = "warning", nutrient?, batchId?)`: crea un problema con source `skill`. Idempotente: se c'è già un problema aperto con lo stesso (foodId, code, nutrientId), restituisce quello. Risposta `{ id, created }`.
- `list_food_issues(foodId?, batchId?, status = "open")`.
- `create_food` / `update_food`: nuovo parametro facoltativo `batchId` (guid). Dopo il salvataggio i warning della preview vengono salvati come FoodIssue con source `mcp` e quel `batchId`. Su `update_food`, i problemi aperti con source `mcp` che non compaiono più fra i warning si chiudono (`ResolvedBy = "system"`). La risposta include `issues: [{ code, message }]`.
- `preview_food`: i warning diventano `[{ code, nutrient?, message }]`. Resta `warnings` come lista di stringhe, per compatibilità.
- `get_food`: mostra sempre, anche se valgono 0, i 7 nutrienti obbligatori UE (Energia, Grassi, Grassi Saturi, Carboidrati, Zuccheri, Proteine, Sale). Aggiunge `openIssues: [{ code, message }]`.
- Codici stabili: `SAT_GT_FAT`, `SUGAR_GT_CARB`, `MACRO_GT_100`, `KCAL_MISMATCH`, `SALT_SODIUM_MISMATCH`, `UNCERTAIN_VALUE` (con nutrient), `DUPLICATE_NAME`, `SERVING_CONVERTED`. La skill usa anche `UNREADABLE_VALUE`, `PHOTO_AMBIGUOUS`, `STORE_MISSING`, `READBACK_MISMATCH`.

## 5. photodrop
- Nuovo tipo di campo `lookup` negli ambiti, con proprietà `source` (`supermarkets` | `foods` | `sections`) e `allowCreate` (bool).
- **Valore nei `fields` del JSON in inbox / del messaggio**: stringa JSON di un oggetto `{"id":"<guid>|null","text":"<nome>"}`. Esempio in `inbox/alimenti/<photoId>.json`: `"fields": { "store": "{\"id\":\"9d3b...\",\"text\":\"Eurospin\"}" }`. Se il formato reale dei `fields` permette valori oggetto, è ammesso anche l'oggetto: va detto nel report.
- Proxy `GET api/v1/lookups/{source}` (auth X-Api-Key del telefono) → 200 `[{ id, name, detail? }]`. Chiama NutrizioNino con `X-Service-Key` (config `NutrizioNino__BaseUrl`, `NutrizioNino__ServiceKey` in `.env`). Cache in memoria di 60 s. NutrizioNino non raggiungibile → 503.
- Ambito `alimenti`: campo `store` (lookup supermarkets, allowCreate, **obbligatorio**). Il campo `date` resta facoltativo e deprecato per una versione, così le voci vecchie in coda non vengono rifiutate. Il campo `portion` si toglie: le voci vecchie in coda che lo contengono vanno comunque accettate, ignorando le chiavi deprecate note.
- Ambito `diario`: `kind: note`, `forward: "nutrizionino-diary"`. Campi: `food` (lookup foods, allowCreate, obbligatorio), `grams` (number, obbligatorio, min 1), `section` (lookup sections, facoltativo).
  - Alla ricezione l'API inoltra a `POST api/v1/service/diary/entries` con `id` = messageId e `eatenAt` = capturedAt (con offset); `food.id` → foodId, altrimenti `food.text` → foodName.
  - Risposta 2xx → 200 al telefono. Risposta 4xx → 400 con il dettaglio. NutrizioNino irraggiungibile o 5xx → 503 (il telefono riprova). Per il diario non si scrive nessun file nell'inbox.
