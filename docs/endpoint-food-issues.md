# Endpoint group: FoodIssues

## 1. Introduzione

Un *problema* (`FoodIssue`) segnala un dato dubbio su un alimento: un avviso di coerenza della preview MCP (energia che non torna, sale e sodio incoerenti...) oppure qualcosa che si vede solo sulla foto (valore illeggibile, negozio mancante). Non blocca nulla ed è visibile solo nel backoffice, pagina Problemi.

- **Route base:** `api/v1/food-issues`
- **Tag Scalar:** `FoodIssues`
- **File di mapping:** `Endpoints/FoodIssuesEndpoints.cs`
- **Autenticazione:** JWT, policy `AdminOnly`

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `FoodIssuesEndpoints` | Mapping e risposte `ProblemDetails` |
| `FoodIssueService` | Salvataggio dei warning, chiusura automatica, segnalazioni, elenco |
| `DrRepository` (`DrRepository.FoodIssue.cs`) | Accesso dati EF Core |
| `FoodIssue`, `FoodIssueCodes`, `FoodIssueDto` | Entità, codici stabili, DTO |

## 3. Descrizione endpoint

| Metodo | URL | Descrizione | Risposta |
|--------|-----|-------------|----------|
| GET | `/api/v1/food-issues?status=open\|resolved\|all&batchId=guid&foodId=guid` | Elenco dal più recente; `status` vale `open` se omesso | `200` `[{ id, foodId, foodName, code, nutrientId, nutrientName, message, severity, source, batchId, createdAt, resolvedAt, resolvedBy }]` · `400` status non valido |
| GET | `/api/v1/food-issues/open-counts` | Problemi aperti per alimento (solo chi ne ha) | `200` `[{ foodId, openCount }]` |
| POST | `/api/v1/food-issues/{id}/resolve` | Chiude il problema; `ResolvedBy` = nome utente, `ResolvedAt` = ora UTC | `200` · `404` · `409` già risolto |

Le date sono restituite con offset (UTC). L'elenco è limitato a 1000 righe.

## 4. Codici stabili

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
| `UNREADABLE_VALUE`, `PHOTO_AMBIGUOUS`, `STORE_MISSING` | segnalati dalla skill con `report_food_issue` | a scelta |

## 5. Regole di salvataggio

- `create_food` / `update_food` salvano i warning della preview con `Source = mcp` e il `batchId` dato.
- Un problema aperto è unico per (alimento, codice, nutriente): salvare di nuovo lo stesso warning non lo duplica.
- `update_food` chiude (`ResolvedBy = system`) i problemi `mcp` che non compaiono più fra i warning. Quelli `skill` e `manual` si chiudono solo dalla pagina Problemi.
- Se il salvataggio dell'alimento riesce ma quello dei problemi fallisce, la risposta lo dice: l'alimento resta salvato.

## 6. Test

`FoodDraftCalculatorTest` (codici dei warning), `ReportFoodIssueValidatorTest`, `ServiceAndDiaryAuthorizationTest` (401 senza token).

---
*Revisione v1.0 — 2026-12-01 — claude-sonnet-5-5*
