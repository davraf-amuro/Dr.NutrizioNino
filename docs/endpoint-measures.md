# Endpoint group: Measures

## 1. Introduzione

Una **misura** è una quantità casalinga con il suo peso: "1 cucchiaio di ovomaltina proteica = 20 g", "1 fetta di torta = 120 g". Ogni alimento e ogni ricetta ha le proprie misure; il diario le usa per registrare "2 cucchiai" invece di "40 g" (vedi `endpoint-diary.md`).

Il nome in interfaccia è **misura**, non "porzione" né "unità": le unità di misura (grammi, millilitri) restano un catalogo globale a parte (`endpoint-units-of-measures.md`).

Regole di dominio:

- Le misure sono **per alimento o per ricetta**, mai conversioni globali. "Cucchiaio" dell'ovomaltina e "cucchiaio" dell'olio sono due misure diverse con pesi diversi.
- Raso e colmo sono misure distinte ("cucchiaio raso", "cucchiaio colmo").
- Nessuna densità millilitri/grammi: i grammi (o i millilitri, per un alimento in ml) di **una** misura li sceglie l'utente.
- La porzione stampata sull'etichetta diventa una misura dell'alimento ("porzione (etichetta)") quando l'alimento si carica con MCP (vedi `endpoint-mcp.md`).

- **Route base:** `api/v1` (le rotte sono sotto `foods/{id}`, `recipes/{id}` e `measures/{id}`)
- **Tag Scalar:** `Measures`
- **File di mapping:** `Endpoints/PortionMeasureEndpoints.cs`
- **Autenticazione:** JWT, `RequireAuthorization()` sul gruppo: anche le letture richiedono un token (senza token `401`). Con un token senza id utente le scritture rispondono `403`.

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `PortionMeasureEndpoints` | Mapping, validazione del corpo, traduzione dell'esito in `ProblemDetails` |
| `PortionMeasureService` | Lettura, creazione, modifica, cancellazione; controllo del proprietario e del nome duplicato |
| `PortionMeasureRequestValidator` | Validatore esplicito del corpo di `POST` e `PUT` (`IValidator<PortionMeasureRequest>`) |
| `DrRepository` (`DrRepository.Measures.cs`) | Accesso dati; cancellazione che scollega le voci del diario |
| `PortionMeasure` | Entità, tabella `PortionMeasures` |
| `PortionMeasureDto`, `PortionMeasureRequest`, `PortionMeasureResult` | DTO di risposta e richiesta, esito del servizio |

Tabella `PortionMeasures`: `Id`, `FoodId` oppure `RecipeId` (uno solo dei due: CHECK), `Name` (max 50), `Grams` `decimal(7,2)` maggiore di 0, `DisplayOrder`, `UpdatedAt`. Il nome è unico per alimento e per ricetta (indici univoci filtrati). Cancellando l'alimento o la ricetta in modo fisico le misure seguono a cascata.

## 3. Descrizione endpoint

| Metodo | URL | Descrizione | Parametri | Risposta |
|--------|-----|-------------|-----------|----------|
| GET | `/api/v1/foods/{foodId}/measures` | Misure dell'alimento, per `displayOrder` poi nome | `foodId` (route, Guid) | `200` `[{ id, name, grams, displayOrder }]` · `401` · `404` alimento inesistente |
| GET | `/api/v1/recipes/{recipeId}/measures` | Misure della ricetta | `recipeId` (route, Guid) | `200` stesso formato · `401` · `404` ricetta inesistente |
| POST | `/api/v1/foods/{foodId}/measures` | Aggiunge una misura a un alimento | `foodId` (route), body `PortionMeasureRequest` | `201` `PortionMeasureDto` (header `Location` sulla collezione) · `400` · `401` · `403` · `404` · `409` |
| POST | `/api/v1/recipes/{recipeId}/measures` | Aggiunge una misura a una ricetta | `recipeId` (route), body `PortionMeasureRequest` | `201` `PortionMeasureDto` · `400` · `401` · `403` · `404` · `409` |
| PUT | `/api/v1/measures/{id}` | Sostituisce nome, grammi e ordine | `id` (route), body `PortionMeasureRequest` | `200` `PortionMeasureDto` · `400` · `401` · `403` · `404` · `409` |
| DELETE | `/api/v1/measures/{id}` | Cancella la misura | `id` (route) | `204` · `401` · `403` · `404` |

Le misure di alimenti e ricette si leggono con questi endpoint dedicati: `FoodInfo` e `RecipeDetailDto` non le contengono. Il selettore del diario le riceve già raggruppate da `GET /api/v1/diary/items` (vedi `endpoint-diary.md`); i tool MCP `get_food`, `get_recipe` e `create_recipe` le riportano nel risultato.

### Corpo

`PortionMeasureRequest` (stesso formato per `POST` e `PUT`):

```json
{ "name": "cucchiaio",
  "grams": 20,
  "displayOrder": 0 }
```

`displayOrder` è facoltativo (assente = 0).

### Validazioni

Eseguite per prime, prima di leggere i dati; errore → `400` `ValidationProblem` con gli errori per campo (`name`, `grams`, `displayOrder`).

| Campo | Regola |
|-------|--------|
| `name` | obbligatorio, da 1 a 50 caratteri dopo il trim |
| `grams` | maggiore di 0 anche dopo l'arrotondamento a 2 decimali, al massimo 5000 |
| `displayOrder` | 0 o maggiore |

### Regole e codici di errore

- **Autorizzazione.** È la regola di modifica della sorgente (come `PUT /foods/{id}`): se l'alimento o la ricetta ha un proprietario, solo il proprietario scrive le misure; se non ne ha (catalogo) basta un utente autenticato. Proprietario diverso → `403` (titolo `Forbidden`, "Solo il proprietario può modificare le misure."). La lettura è aperta a ogni utente autenticato.
- **Sorgente o misura inesistente (`404`).** Titolo `Data Not Found`. Per `PUT` e `DELETE` il `404` vale anche se la misura non esiste.
- **Nome duplicato (`409`).** Titolo `Nome duplicato`, "Esiste già una misura con questo nome.". Il nome è unico per alimento o ricetta; il confronto avviene sul nome dopo il trim. In `PUT` la misura stessa è esclusa dal confronto.
- **Modificare i grammi non riscrive il passato.** Le voci del diario già registrate con quella misura tengono i grammi, l'etichetta e lo snapshot dei nutrienti di allora.
- **Cancellare una misura.** Le voci del diario che la usavano restano con grammi, `measureLabel` e `measureQuantity`; si azzera solo il collegamento (`measureId` diventa `null`) e il loro `UpdatedAt` si aggiorna, così il telefono le riallinea. Lo fa il repository prima di cancellare, perché SQL Server non ammette `ON DELETE SET NULL` su quel percorso a cascata.
- **Sincronizzazione.** Le misure **non** sono sincronizzate con l'app Android (fase 2 del progetto). La creazione e la modifica di una misura aggiornano `UpdatedAt` di alimento o ricetta (`SyncTimestampInterceptor`), quindi la sorgente rientra nel pull; la cancellazione no (`ExecuteDelete` non passa dall'interceptor) e aggiorna solo le voci di diario collegate.

## 4. Flusso endpoint

```mermaid
flowchart LR
    A[POST foods/id/measures<br/>POST recipes/id/measures<br/>PUT measures/id] --> T{Token valido}
    T -- no --> U[401]
    T -- sì --> V{Validator}
    V -- no --> B[400 ValidationProblem]
    V -- sì --> S[PortionMeasureService]
    S --> E{Sorgente esiste}
    E -- no --> N[404]
    E -- sì --> O{Proprietario}
    O -- altro utente --> F[403]
    O -- ok --> D{Nome già usato}
    D -- sì --> C[409]
    D -- no --> R[DrRepository]
    R --> G[(DrNutrizioNinoContext)]
    G --> H[201 / 200]
```

Cancellazione:

```mermaid
flowchart LR
    A[DELETE measures/id] --> S[PortionMeasureService]
    S --> E{Misura e proprietario}
    E -- assente --> N[404]
    E -- altro utente --> F[403]
    E -- ok --> R[DrRepository]
    R --> U[Azzera MeasureId delle voci<br/>e ne aggiorna UpdatedAt]
    U --> X[Cancella la misura]
    X --> H[204]
```

## 5. Esempi

Aggiungere "cucchiaio = 20 g" a un alimento:

```http
POST /api/v1/foods/{foodId}/measures
Authorization: Bearer <token>
Content-Type: application/json

{ "name": "cucchiaio", "grams": 20 }
```

Risposta `201`:

```json
{ "id": "3f2b8c1e-0000-0000-0000-000000000001", "name": "cucchiaio", "grams": 20, "displayOrder": 0 }
```

Nome già presente sullo stesso alimento → `409` con titolo `Nome duplicato`. Grammi `0` o `6000` → `400` con `errors.grams`.

## 6. Test

`PortionMeasureValidatorTest` (validatore, test unitario). Con database, in `DiarySnapshotDatabaseTest`: `Measures_Authorization_DuplicatesAndDeleteAsync` (proprietario, nome duplicato, cancellazione) e `DeleteMeasure_KeepsDiaryEntryWithLabelAndQuantityAsync` (la voce resta con etichetta e quantità).

---
*Revisione v1.2 — 2026-12-30 15:42 — claude-sonnet-5-6 — la cancellazione non rimanda la sorgente nel pull*
