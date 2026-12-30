# Endpoint group: Nutrients

## 1. Introduzione

Il gruppo `Nutrients` gestisce l'anagrafica dei nutrienti (proteine, carboidrati, grassi, micronutrienti) e il loro ordinamento di visualizzazione. Include il salvataggio degli alias generati dall'estrazione AI, che permettono di riconoscere in futuro le diciture non standard trovate sulle etichette.

- **Route base:** `api/v1/nutrients`
- **Tag Scalar:** `Nutrients`
- **File di mapping:** `src/Dr.NutrizioNino.Api/Endpoints/NutrientsEndpoints.cs`, `src/Dr.NutrizioNino.Api/Endpoints/NutrientAliasMapping.cs`
- **Versione API:** v1

Il gruppo è mappato da due file sulla stessa route base. `NutrientsEndpoints.cs` espone il CRUD e il riordino; `NutrientAliasMapping.cs` monta un secondo `MapGroup` con `RequireAuthorization()` sull'intero gruppo.

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `NutrientsEndpoints` | Mapping CRUD e riordino; traduce `NutrientCreateResult` e `NutrientOperationResult` in codici HTTP |
| `NutrientAliasMapping` | Mapping del salvataggio alias con controlli inline |
| `NutrientService` | Logica applicativa: unità obbligatoria ed esistente, nome univoco, posizione automatica, uso |
| `DrRepository` (`Infrastructure/DrRepository.Nutrients.cs`, `DrRepository.NutrientAlias.cs`) | Accesso dati EF Core |
| `Nutrient`, `Nutrient.UnitOfMeasure`, `NutrientAlias` | Entità EF Core |
| `NutrientExtensions` | Proiezione entità → DTO |
| `NutrientInfo`, `NutrientDto`, `CreateNutrientDto`, `NutrientReorderItem` | DTO (`NutrientInfo` e `NutrientDto`: `Id`, `Name`, `PositionOrder`, `DefaultUnitOfMeasureId`, `DefaultQuantity`) |

`Nutrients.Name` è `NOT NULL` con lunghezza massima 50.

## 3. Descrizione endpoint

| Metodo | URL | Auth | Body | Risposta |
|--------|-----|------|------|----------|
| GET | `/api/v1/nutrients` | anonimo | — | `200` `IList<NutrientInfo>` (ordinati per `PositionOrder` con 0 in fondo, poi per nome) · `404` se vuoto |
| GET | `/api/v1/nutrients/{id}` | anonimo | — | `200` `NutrientInfo` · `404` |
| POST | `/api/v1/nutrients` | JWT | `CreateNutrientDto { name, defaultUnitOfMeasureId, defaultQuantity }` | `200` `NutrientInfo` · `400` unità mancante o inesistente · `401` · `409` nome già presente |
| PUT | `/api/v1/nutrients/{id}` | JWT | `NutrientDto { id, name, positionOrder, defaultUnitOfMeasureId, defaultQuantity }` | `200` · `400` id di route e body diversi · `401` · `404` · `409` nome già presente |
| PUT | `/api/v1/nutrients/reorder` | JWT, ruolo Admin | `IList<NutrientReorderItem { id, positionOrder }>` | `200` · `400` · `401` · `403` |
| DELETE | `/api/v1/nutrients/{id}` | JWT | — | `200` · `401` · `404` · `409` nutriente in uso |
| POST | `/api/v1/nutrients/aliases` | JWT | `{ aiName, nutrientId }` | `201` `Guid` dell'alias (anche se già esistente) · `400` · `401` · `404` · `429` |

Gli errori degli endpoint CRUD sono `ProblemDetails`; quelli di `aliases` sono oggetti `{ error }`.

### Validazioni e casi d'errore reali

- **Creazione**: l'unità di misura è obbligatoria e deve esistere, altrimenti `400` "L'unità di misura è obbligatoria e deve esistere."; il nome deve essere univoco (confronto per uguaglianza di stringa nel database, maiuscole: **Da verificare**), altrimenti `409` "Esiste già un nutriente con questo nome.". Il `PositionOrder` passato dal client è ignorato: il servizio assegna `MAX(PositionOrder) + 1` (nuovo nutriente in ultima posizione).
- **Aggiornamento**: filtro sull'id (`400` se route e body differiscono; `Guid.Empty` nel body diventa l'id di route); `409` per nome duplicato (il record stesso è escluso); `404` se non esiste. A differenza della creazione, l'aggiornamento non verifica che l'unità di misura esista: un id di unità inesistente produce un errore di vincolo, esito **Da verificare**.
- **Riordino**: aggiorna `PositionOrder` solo per gli id trovati; id sconosciuti sono ignorati. Un `403` arriva a un utente autenticato non Admin. Non c'è un controllo esplicito di body vuoto o di valori duplicati.
- **Eliminazione (`409`)**: il nutriente presente in almeno un alimento (`FoodsNutrients`) non si elimina ("Il nutriente è in uso e non può essere eliminato.").
- **Alias**: `aiName` obbligatorio e al massimo 200 caratteri (`400` "AiName obbligatorio, max 200 caratteri."), `nutrientId` diverso da `Guid.Empty` (`400`), nutriente esistente (`404` "Nutriente non trovato."). Il nome viene normalizzato con `Trim`. È idempotente: se l'alias esiste già (indice `UNIQUE` su `AiName`) restituisce `201` con l'id esistente; in caso di richieste concorrenti recupera quello vincente.
- **Rate limiting**: `POST /aliases` usa la policy `aliases` (10 richieste al minuto, finestra scorrevole **condivisa da tutti gli utenti**, non per utente), poi `429`.

## 4. Accesso di servizio e MCP

- **Scritture da utente:** `POST`, `PUT`, `DELETE` e `aliases` richiedono un JWT valido (`401` senza token, prima dell'handler); `reorder` richiede la policy `AdminOnly`.
- **`X-Service-Key` (app dr-photodrop):** vale solo sugli endpoint `service/*`, non su questo gruppo. Vedi `endpoint-service.md`.
- **MCP `nutrizionino`:** i nutrienti sono in sola lettura (`get_catalogs`, con nome, unità di conservazione e alias di etichetta, nell'ordine della scheda alimento). Gli alias dell'estrazione AI vengono usati anche per risolvere i nomi nelle bozze (`preview_food`). Vedi `endpoint-mcp.md`.

## 5. Flusso endpoint

CRUD:

```mermaid
flowchart LR
    A[POST /nutrients<br/>PUT /nutrients/id] --> J{JWT valido}
    J -- no --> K[401]
    J -- sì --> B{POST: unità di misura<br/>presente ed esistente}
    B -- no --> C[400 ProblemDetails]
    B -- sì --> L{Nome già presente}
    L -- sì --> M[409 ProblemDetails]
    L -- no --> D[NutrientService]
    D --> E[DrRepository]
    E --> F[(DrNutrizioNinoContext)]
    F --> G[NutrientExtensions → NutrientInfo]
    G --> H[200 OK]
```

Salvataggio alias:

```mermaid
flowchart LR
    A[POST /nutrients/aliases] --> J{JWT valido}
    J -- no --> K[401]
    J -- sì --> B{Rate limit<br/>policy aliases}
    B -- superato --> C[429 Too Many Requests]
    B -- ok --> D{Controlli inline<br/>aiName e nutrientId}
    D -- non validi --> E[400 / 404]
    D -- validi --> F{Alias già esistente}
    F -- sì --> I[201 con id esistente]
    F -- no --> G[DrRepository.NutrientAlias]
    G --> H[(DrNutrizioNinoContext)]
    H --> L[201 Created + Guid]
```

## 6. Test ed esempi

- Test: `CatalogWriteAuthorizationTest` copre `401` anonimo su `POST`, `PUT`, `DELETE`. Non risultano test per `reorder` (`403`), alias, `409` e `400`.
- Nessun file `.http` dedicato a questo gruppo.

---
*Revisione v1.3 — 2026-12-30 16:56 — claude-opus-5-6 — `PUT`: il corpo è un DTO, stessi campi*