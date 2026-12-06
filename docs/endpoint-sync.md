# Endpoint group: Sync (app Android)

## 1. Introduzione

Gli endpoint `sync/*` fanno parlare l'app Android con il server. Il telefono scarica alimenti, ricette, voci di diario e elenchi di scelta (pull) e invia le voci di diario e le ricette create offline (push). Sono separati dagli endpoint JWT dell'utente: si autenticano con un token per dispositivo, generato dall'utente nella pagina profilo "Dispositivi" (vedi `endpoint-device-tokens.md`).

- **Route base:** `api/v1/sync`
- **Tag Scalar:** `Sync`
- **File di mapping:** `Endpoints/SyncEndpoints.cs`
- **Autenticazione:** header `X-Device-Key`, policy `DeviceOnly` (schema `DeviceKey`)
- **Utente:** sempre quello del token. Nessun endpoint accetta un id utente nel corpo o nella query.

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `SyncEndpoints` | Mapping, validazione di query e corpo, risposte `ValidationProblem` |
| `DeviceKeyAuthenticationHandler` | Autentica `X-Device-Key` confrontando l'hash SHA-256 con `DeviceTokens`; un token revocato o sconosciuto non autentica (`401`) |
| `SyncService` | Pull a pagine, push dei batch, esito per elemento |
| `SyncCursor` | Cursore keyset `<updatedAt UTC>\|<id>` |
| `SyncPullQueryValidator`, `SyncDiaryPushRequestValidator`, `SyncRecipePushRequestValidator` | Validano query e forma dei batch prima di ogni accesso ai dati |
| `SyncDiaryChangeValidator`, `SyncRecipeCreateValidator` | Validano ogni elemento del batch: se non valido diventa `rejected`, il batch prosegue |
| `DiaryService`, `SectionClock` | Deduzione della sezione di una voce senza `sectionId` |
| `RecipeService` | Creazione della ricetta con calcolo dei nutrienti |
| `DrRepository` (`DrRepository.Sync.cs`) | Accesso dati EF Core |

### Autenticazione

Il token in chiaro viaggia solo nell'header `X-Device-Key`. Nel DB c'è solo lo SHA-256. Un header mancante, ripetuto, più lungo di 128 caratteri, sconosciuto o revocato dà `401`. `LastUsedAt` del dispositivo si aggiorna al massimo ogni 5 minuti. Nei documenti e negli esempi usare `<deviceKey>`, mai un valore reale.

## 3. Descrizione endpoint

| Metodo | URL | Descrizione | Parametri | Risposta |
|--------|-----|-------------|-----------|----------|
| GET | `/api/v1/sync/lookups` | Sezioni attive, unità di misura, catalogo nutrienti e marche, sempre complete | — | `200` `SyncLookupsDto` · `401` · `403` |
| GET | `/api/v1/sync/foods` | Alimenti cambiati dopo `since`, cancellati inclusi | query `since`, `cursor`, `page` | `200` `SyncPageDto<SyncFoodDto>` · `400` · `401` · `403` |
| GET | `/api/v1/sync/recipes` | Ricette cambiate dopo `since`, cancellate incluse | query `since`, `cursor`, `page` | `200` `SyncPageDto<SyncRecipeDto>` · `400` · `401` · `403` |
| GET | `/api/v1/sync/diary` | Voci di diario dell'utente del token cambiate dopo `since`, cancellate incluse | query `since`, `cursor`, `page` | `200` `SyncPageDto<SyncDiaryEntryDto>` · `400` · `401` · `403` |
| POST | `/api/v1/sync/diary` | Invia aggiunte, correzioni ed eliminazioni di voci di diario | body `SyncDiaryPushRequest` | `200` `SyncPushResultDto` · `400` · `401` · `403` |
| POST | `/api/v1/sync/recipes` | Invia ricette nuove create sul telefono | body `SyncRecipePushRequest` | `200` `SyncPushResultDto` · `400` · `401` · `403` |

`403` compare solo se l'identità non porta un id utente valido: con un token di dispositivo reale non si verifica.

### Pull incrementale

Vale per `foods`, `recipes` e `diary`.

| Parametro | Regola |
|-----------|--------|
| `since` | Istante ISO 8601 in UTC, ad esempio `2026-12-04T10:00:00Z`. Assente: restituisce tutto. Non valido: `400` |
| `cursor` | Il `nextCursor` della pagina precedente. Formato `yyyy-MM-ddTHH:mm:ss.fffffffZ\|<guid>` (UTC, 7 decimali, guid minuscolo). Non valido: `400` |
| `page` | Tra 0 e 100000. Resta per compatibilità e viene **ignorato** se c'è `cursor` |

Come funziona:

1. Il telefono chiede la prima pagina con `since` (il `serverTime` del pull precedente).
2. Il server restituisce al massimo **500** righe, ordinate per `(updatedAt, id)`, e `hasMore`.
3. Se `hasMore` è vero, il telefono ripete la richiesta con `cursor` uguale a `nextCursor`.
4. Il `serverTime` della **prima** pagina è il `since` del prossimo pull.
5. `serverTime` è l'ora UTC meno **5 secondi** (`SyncLimits.ServerTimeMarginSeconds`): una scrittura iniziata poco prima può fare commit dopo e sfuggire al pull successivo. La sovrapposizione è innocua perché sul telefono l'applicazione è un upsert idempotente.
6. Le righe cancellate arrivano come tombstone con `isDeleted = true`.

Contenuto dei pull:

| Pull | Cosa restituisce |
|------|------------------|
| `foods` | Tutti gli alimenti, anche privati di altri utenti (sola lettura sul telefono), con nutrienti |
| `recipes` | Tutte le ricette di qualsiasi proprietario, con ingredienti e nutrienti calcolati dal server sul peso della ricetta |
| `diary` | Solo il diario dell'utente del token |

Risposta di una pagina:

```json
{ "items": [ ... ], "page": 0, "hasMore": true,
  "serverTime": "2026-12-05T10:00:00Z",
  "nextCursor": "2026-12-04T09:15:00.0000000Z|3f2b8c1e-0000-0000-0000-000000000001" }
```

`nextCursor` è `null` quando `hasMore` è falso.

### GET lookups

Elenchi piccoli e sempre completi, più `serverTime`.

| Campo | Contenuto |
|-------|-----------|
| `sections` | Sezioni attive per ordine di visualizzazione: `id`, `name`, `displayOrder`, `startTime` (`HH:mm:ss`, `null` = mai dedotta) |
| `units` | `id`, `name`, `abbreviation` |
| `nutrients` | Catalogo nell'ordine della scheda: `id`, `name`, `defaultUnitOfMeasureId`, `positionOrder` |
| `brands` | `id`, nome |

`startTime` serve al telefono per proporre la sezione con la stessa regola del server (vedi sotto).

### POST diary

Corpo:

```json
{ "changes": [
  { "id": "guid generato dal telefono",
    "eatenAt": "2026-12-04T13:00:00+01:00",
    "sectionId": "guid | null",
    "foodId": "guid | null",
    "foodName": "string, max 100 | null (obbligatorio se foodId è null)",
    "grams": 80,
    "isDeleted": false,
    "modifiedAt": "2026-12-04T12:00:00Z" } ] }
```

Forma del batch (`SyncDiaryPushRequestValidator`): da 1 a **200** voci, nessuna `null`; altrimenti `400`.

Validazione di ogni voce (`SyncDiaryChangeValidator`). Una voce non valida diventa `rejected` con il motivo, le altre proseguono.

| Campo | Regola |
|-------|--------|
| `id` | obbligatorio e non vuoto |
| `eatenAt` | obbligatorio, con offset, non oltre ora + 1 giorno |
| `modifiedAt` | obbligatorio (UTC, orologio del telefono) |
| `grams` | maggiore di 0 anche dopo l'arrotondamento a 1 decimale, al massimo 5000. Vale anche per le eliminazioni |
| `foodId` | se presente, non vuoto |
| `foodName` | obbligatorio se manca `foodId`; dopo il trim al massimo 100 caratteri |
| `sectionId` | se presente, non vuoto |

Regole di applicazione:

- **Idempotenza** sull'`id` generato dal telefono: rimandare lo stesso batch non crea duplicati.
- **Last-write-wins** su `modifiedAt`: se è più vecchio dell'`updatedAt` della voce sul server, l'esito è `unchanged` e il pull successivo riallinea il telefono.
- **Proprietario:** sempre l'utente del token. `Source = android`. Un `id` già usato da un altro utente dà `rejected` (`Entry id already in use.`) senza rivelare nulla.
- **Aggiunta** (id nuovo): `created`. Eliminare un id che il server non ha mai visto: `unchanged`.
- **Correzione** (id esistente e `modifiedAt` non più vecchio): `updated`. Una voce cancellata e rimandata più recente viene riesumata.
- **Eliminazione** (`isDeleted = true`): cancellazione logica, esito `deleted`; se era già cancellata, `unchanged`.
- **Alimento:** con `foodId` esistente il nome è quello dell'alimento. Se l'alimento non esiste più e c'è `foodName`, la voce diventa provvisoria con quel nome; senza nome è `rejected` (`Food <id> not found.`). Senza `foodId` la voce è provvisoria.
- **Sezione:** un `sectionId` inesistente dà `rejected` (`Section <id> not found.`). Se manca, si deduce con `SectionClock`: si prende l'ora locale di `eatenAt` (con il suo offset) e vince la sezione attiva con lo `StartTime` più alto non oltre quell'ora. Prima della prima sezione vale l'ultima (giro di mezzanotte). Senza sezioni attive con orario resta senza sezione.
- I grammi si salvano arrotondati a 1 decimale.

### POST recipes

Corpo:

```json
{ "recipes": [
  { "id": "guid generato dal telefono",
    "name": "string, max 50",
    "ingredients": [ { "foodId": "guid", "quantityGrams": 120 } ] } ] }
```

Forma del batch: da 1 a **200** ricette, nessuna `null`; altrimenti `400`.

Validazione di ogni ricetta (`SyncRecipeCreateValidator`, stessi limiti di `PUT recipes/{id}`):

| Campo | Regola |
|-------|--------|
| `id` | obbligatorio e non vuoto |
| `name` | obbligatorio, dopo il trim al massimo 50 caratteri |
| `ingredients` | da 1 a 100, ciascuno con `foodId` valido, nessun alimento ripetuto |
| `quantityGrams` | maggiore di 0 e al massimo 9999.99; peso totale al massimo 9999.99 g |

Regole di applicazione:

- Le ricette dal telefono sono **sempre nuove**: un `id` già presente dà `unchanged` e la ricetta del server non viene mai sovrascritta. Per modificare una ricetta il telefono ne crea una copia con un nuovo id.
- Proprietario: l'utente del token. Peso e nutrienti sono **ricalcolati dal server** (PC): il telefono non li invia.
- `rejected` se i dati non sono validi, se un alimento ingrediente non esiste o se il nome è già usato (`A recipe named "<nome>" already exists.`).

### Esiti per elemento

La risposta `SyncPushResultDto` contiene `results` nello stesso ordine della richiesta e `serverTime`.

| `status` | Significato |
|----------|-------------|
| `created` | Elemento nuovo registrato |
| `updated` | Voce di diario corretta o riesumata |
| `deleted` | Voce di diario cancellata |
| `unchanged` | Già applicato, oppure la versione del server è più recente di `modifiedAt` |
| `rejected` | Dati non validi o non ammessi: il motivo è nel campo `error` |

## 4. Flusso endpoint

### Pull

```mermaid
flowchart LR
    A[GET sync/foods, recipes, diary] --> V{Validator since, cursor, page}
    V -- non valido --> E400[400 ValidationProblem]
    V -- ok --> S[SyncService]
    S --> R[DrRepository: keyset updatedAt, id]
    R --> D[SyncPageDto con serverTime e nextCursor]
    D --> OK[200]
```

### Push

```mermaid
flowchart LR
    A[POST sync/diary, recipes] --> V{Validator forma del batch}
    V -- non valido --> E400[400 ValidationProblem]
    V -- ok --> S[SyncService: un elemento alla volta]
    S --> I{Validator dell'elemento}
    I -- non valido --> RJ[rejected]
    I -- ok --> R[DrRepository / RecipeService]
    R --> X[created, updated, deleted, unchanged]
    X --> D[SyncPushResultDto]
    RJ --> D
    D --> OK[200]
```

Gli elementi si applicano in serie, nell'ordine ricevuto: l'esito di ciascuno dipende dallo stato lasciato dal precedente.

## 5. Esempi

Per i casi d'uso fare riferimento a `src/Dr.NutrizioNino.Api/Sync.http`. I test automatici sono in `test/` (cerca `Sync`).

---
*Revisione v1.0 — 2026-12-05 19:40 — claude-sonnet-5-5*
