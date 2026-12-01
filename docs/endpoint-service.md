# Endpoint group: Service (dr-photodrop)

## 1. Introduzione

Gli endpoint `service/*` servono a dr-photodrop: elenchi di scelta per l'app Android e registrazione delle voci di diario fatte dal telefono. Sono separati dagli endpoint JWT.

- **Route base:** `api/v1/service`
- **Tag Scalar:** `Service`
- **File di mapping:** `Endpoints/ServiceEndpoints.cs`
- **Autenticazione:** header `X-Service-Key`, policy `ServiceOnly` (vedi `authentication.md`)
- **Rete:** da container, `http://dr-nutrizionino-api:8080` su `spectre-net`

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `ServiceEndpoints` | Mapping, validazione del corpo, risposte `ProblemDetails` |
| `ServiceApiKeyAuthenticationHandler`, `ServiceOptions` | Schema `ServiceApiKey` e configurazione `Service:*` |
| `DiaryService` | Registrazione idempotente, deduzione della sezione, elenchi |
| `SupermarketService` | Elenco supermercati |
| `ServiceDiaryEntryRequestValidator` | Validatore esplicito del corpo (id obbligatorio) |
| `DrRepository` (`DrRepository.Diary.cs`) | Accesso dati EF Core |

## 3. Descrizione endpoint

| Metodo | URL | Risposta |
|--------|-----|----------|
| GET | `/api/v1/service/lookups/supermarkets` | `200` `[{ id, name }]`, ordinati per nome |
| GET | `/api/v1/service/lookups/foods` | `200` `[{ id, name, detail }]`: solo alimenti (non ricette) con `OwnerId` nullo o uguale a `Service:OwnerId`; `detail` = marca |
| GET | `/api/v1/service/lookups/sections` | `200` `[{ id, name }]`: sezioni attive per `DisplayOrder` |
| POST | `/api/v1/service/diary/entries` | `201` `{ id, created: true }` · `200` `{ id, created: false }` se l'id esiste già · `400` · `409` · `401` |

### POST diary/entries

```json
{ "id": "guid (generato dal telefono, obbligatorio)",
  "eatenAt": "2026-12-01T13:05:00+01:00",
  "foodId": "guid | null",
  "foodName": "string, max 100 | null (obbligatorio se foodId è null)",
  "grams": 80,
  "sectionId": "guid | null" }
```

Regole:

- `grams` maggiore di 0 e al massimo 5000; `eatenAt` non oltre ora + 1 giorno; `foodId` oppure `foodName`.
- Con `foodId` il nome viene dal DB; un `foodId` inesistente (o non visibile all'owner) dà `400`. Senza `foodId` la voce è **provvisoria**: `FoodName` è il testo libero e compare in `GET diary/unresolved`.
- `sectionId` inesistente dà `400`. Se manca, la sezione si deduce dall'ora locale di `eatenAt` cercando per nome fra le sezioni attive: `Colazione` prima delle 11, `Pranzo` 11-15, `Spuntino` 15-18, `Cena` dalle 18. Se il nome non esiste, resta nulla.
- Idempotenza sull'`id`: la stessa richiesta ripetuta non crea duplicati. Se l'id appartiene a un altro utente: `409`.
- `Source = photodrop`, `UserId = Service:OwnerId`.

## 4. Test

`ServiceAndDiaryAuthorizationTest` (401 senza chiave, con chiave errata, con la chiave MCP), `DiaryValidatorsTest`.

---
*Revisione v1.0 — 2026-12-01 — claude-sonnet-5-5*
