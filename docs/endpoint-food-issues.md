# Endpoint group: FoodIssues

## 1. Introduzione

Un *problema* (`FoodIssue`, tabella `FoodIssues`) segnala un dato dubbio su un alimento: un avviso di coerenza della preview MCP (energia che non torna, sale e sodio incoerenti...) oppure qualcosa che si vede solo sulla foto (valore illeggibile, negozio mancante). Non blocca nulla ed è visibile **solo nel backoffice**, pagina Problemi: mai sul telefono e mai verso l'app dr-photodrop. Gli endpoint REST di questo gruppo servono solo la pagina Problemi; i problemi si creano dal server MCP (`create_food`, `update_food`, `report_food_issue`) e si leggono anche da lì (`list_food_issues`, `get_food`), vedi `endpoint-mcp.md`.

- **Route base:** `api/v1/food-issues`
- **Tag Scalar:** `FoodIssues`
- **File di mapping:** `Endpoints/FoodIssuesEndpoints.cs`
- **Autenticazione:** JWT, policy `AdminOnly` sull'intero gruppo: senza token `401`, senza ruolo `Admin` `403`

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `FoodIssuesEndpoints` | Mapping e risposte `ProblemDetails` |
| `FoodIssueService` | Salvataggio dei warning, chiusura automatica, segnalazioni, elenco |
| `ReportFoodIssueRequestValidator` | Validatore esplicito del tool MCP `report_food_issue` |
| `DrRepository` (`DrRepository.FoodIssue.cs`) | Accesso dati EF Core |
| `FoodIssue`, `FoodIssueCodes`, `FoodIssueDto` | Entità, codici stabili, DTO |

## 3. Descrizione endpoint

| Metodo | URL | Descrizione | Parametri | Risposta |
|--------|-----|-------------|-----------|----------|
| GET | `/api/v1/food-issues` | Elenco dal più recente | `status` (`open` se omesso, `resolved`, `all`), `batchId` (Guid, opzionale), `foodId` (Guid, opzionale) | `200` `[{ id, foodId, foodName, code, nutrientId, nutrientName, message, severity, source, batchId, createdAt, resolvedAt, resolvedBy }]` · `400` · `401` · `403` |
| GET | `/api/v1/food-issues/open-counts` | Problemi aperti per alimento (solo per chi ne ha) | — | `200` `[{ foodId, openCount }]` · `401` · `403` |
| POST | `/api/v1/food-issues/{id}/resolve` | Chiude il problema; `resolvedBy` = nome dell'utente del token, `resolvedAt` = ora UTC | `id` (route, Guid) | `200` · `401` · `403` · `404` · `409` |

### Regole e codici di errore

- **`status` non valido** (diverso da `open`, `resolved`, `all`): `400` `ValidationProblem` con `status must be 'open', 'resolved' or 'all'.`
- **`resolve`:** problema inesistente → `404` `Data Not Found` (`Problema non trovato.`); già risolto → `409` `Già risolto` (`Il problema è già stato risolto.`). `resolvedBy` è il nome utente del token (altrimenti l'identificatore, altrimenti `unknown`), troncato a 100 caratteri.
- L'elenco è limitato a 1000 righe; le date sono restituite con offset (UTC). Il tool MCP `list_food_issues` ne restituisce al massimo 200.
- `severity` vale `info`, `warning` o `error`; `source` indica l'origine (`mcp`, `skill`, `manual`).
- Non esiste una rotta REST per creare un problema: nascono solo dal server MCP.

## 4. Codici stabili

I codici sono il contratto con la skill e con la pagina Problemi.

| Codice | Origine | Gravità |
|---|---|---|
| `SAT_GT_FAT` | saturi maggiori dei grassi | warning |
| `SUGAR_GT_CARB` | zuccheri maggiori dei carboidrati | warning |
| `MACRO_GT_100` | somma dei macro oltre 100 g su 100 g | warning |
| `KCAL_MISMATCH` | energia lontana da quella calcolata | warning |
| `SALT_SODIUM_MISMATCH` | sale diverso da sodio × 2,5 | warning |
| `UNCERTAIN_VALUE` | valore marcato `uncertain` (con nutriente) | warning |
| `SERVING_CONVERTED` | valori convertiti dalla porzione | info |
| `DUPLICATE_NAME` | nome già presente (solo preview, non si salva) | non salvato |
| `UNREADABLE_VALUE`, `PHOTO_AMBIGUOUS`, `STORE_MISSING` | segnalati dalla skill con `report_food_issue` | a scelta (`info`, `warning`, `error`) |

## 5. Regole di salvataggio

- `create_food` / `update_food` salvano i warning della preview con `source = mcp` e il `batchId` dato. Il messaggio è troncato a 400 caratteri.
- Un problema aperto è unico per (alimento, codice, nutriente): salvare di nuovo lo stesso warning non lo duplica (si aggiorna solo il testo).
- `update_food` chiude (`resolvedBy = system`) i problemi `mcp` che non compaiono più fra i warning. Quelli `skill` e `manual` si chiudono solo dalla pagina Problemi.
- `report_food_issue` è idempotente: con lo stesso (alimento, codice, nutriente) già aperto restituisce quello esistente con `created: false`. Validazione: `foodId` non vuoto; `code` in maiuscolo con underscore (`A-Z`, `0-9`, `_`), 2-40 caratteri; `message` 1-400 caratteri; `severity` `info`/`warning`/`error`; `nutrient` al massimo 100 caratteri; `batchId` non vuoto se presente. Alimento inesistente → errore del tool (`Food <id> not found.`); nutriente non risolto da nome, alias o id → errore del tool (`Unknown nutrient '<testo>'. Check names with get_catalogs.`).
- Se il salvataggio dell'alimento riesce ma quello dei problemi fallisce, la risposta lo dice: l'alimento resta salvato.

```mermaid
flowchart LR
    A[GET /food-issues] --> B{Token Admin}
    B -- no --> C[401 / 403]
    B -- sì --> D{status valido}
    D -- no --> E[400 ValidationProblem]
    D -- sì --> F[FoodIssueService]
    F --> G[DrRepository]
    G --> H[(DrNutrizioNinoContext)]
    H --> I[200 OK]
```

## 6. Test

`FoodDraftCalculatorTest` (codici dei warning), `ReportFoodIssueValidatorTest`, `ServiceAndDiaryAuthorizationTest` (`401` senza token).

---
*Revisione v1.1 — 2026-12-02 03:43 — claude-sonnet-5-5 — allineamento al codice: 401/403 AdminOnly, validazioni di report_food_issue, limiti dell'elenco, regole di chiusura*
