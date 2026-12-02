# Endpoint group: Service (dr-photodrop)

## 1. Introduzione

Gli endpoint `service/*` servono a dr-photodrop, l'app Android che invia foto e voci di diario: elenchi di scelta per il telefono e registrazione delle voci di diario fatte dal telefono. Sono separati dagli endpoint JWT degli utenti. Il flusso delle foto degli alimenti non passa da qui: l'app deposita le foto, la skill `dr-inbox-alimenti` le legge e scrive gli alimenti tramite il server MCP `nutrizionino` (vedi `endpoint-mcp.md`), che a sua volta chiama l'API. I problemi sui nutrienti degli alimenti non compaiono mai su questi endpoint né sul telefono: sono visibili solo nel backoffice (vedi `endpoint-food-issues.md`).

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

### Autenticazione

La chiave si confronta a tempo costante; l'identità risultante ha come utente `Service:OwnerId`. Il servizio è disattivato (ogni richiesta `401`) se mancano `Service:ApiKey` o `Service:OwnerId`; la chiave deve avere almeno 32 caratteri, altrimenti l'avvio dell'API fallisce. La chiave del server MCP (`X-Api-Key`) e il token JWT degli utenti **non** sono accettati qui, e la chiave di servizio non vale sugli endpoint JWT. I valori reali stanno nel `.env`, mai nel repository: nei documenti e negli esempi usare `<Service__ApiKey>`.

## 3. Descrizione endpoint

| Metodo | URL | Descrizione | Risposta |
|--------|-----|-------------|----------|
| GET | `/api/v1/service/lookups/supermarkets` | Supermercati ordinati per nome | `200` `[{ id, name }]` · `401` |
| GET | `/api/v1/service/lookups/foods` | Solo alimenti (non ricette) con `OwnerId` nullo o uguale a `Service:OwnerId`, ordinati per nome; `detail` = marca | `200` `[{ id, name, detail }]` · `401` |
| GET | `/api/v1/service/lookups/sections` | Sezioni attive per `DisplayOrder` | `200` `[{ id, name }]` · `401` |
| POST | `/api/v1/service/diary/entries` | Registra una voce di diario | `201` `{ id, created: true }` · `200` `{ id, created: false }` se l'id esiste già · `400` · `401` · `409` |

Tutte le rotte rispondono `401` con chiave mancante, errata o servizio non configurato. `403` compare solo se l'identità non porta un id utente valido, caso che con la configurazione corretta non si verifica.

### POST diary/entries

```json
{ "id": "guid (generato dal telefono, obbligatorio)",
  "eatenAt": "2026-12-01T13:05:00+01:00",
  "foodId": "guid | null",
  "foodName": "string, max 100 | null (obbligatorio se foodId è null)",
  "grams": 80,
  "sectionId": "guid | null" }
```

Validazione (`ServiceDiaryEntryRequestValidator`, prima di ogni accesso ai dati; errore → `400` `ValidationProblem` con errori per campo):

| Campo | Regola |
|-------|--------|
| `id` | obbligatorio e non vuoto (`id is required.`) |
| `eatenAt` | obbligatorio, con offset, non oltre ora + 1 giorno |
| `grams` | maggiore di 0 anche dopo l'arrotondamento a 1 decimale, al massimo 5000 |
| `foodId` | se presente, non vuoto |
| `foodName` | obbligatorio se manca `foodId`; dopo il trim al massimo 100 caratteri |
| `sectionId` | se presente, non vuoto |

Regole:

- Con `foodId` il nome viene dal DB; un `foodId` inesistente (o non visibile all'owner) dà `400` `Voce di diario non valida`. Senza `foodId` la voce è **provvisoria**: `foodName` è il testo libero e compare in `GET diary/unresolved`.
- `sectionId` inesistente dà `400`. Se manca, la sezione si deduce dall'ora locale di `eatenAt` cercando per nome fra le sezioni attive: `Colazione` prima delle 11, `Pranzo` 11-15, `Spuntino` 15-18, `Cena` dalle 18. Se il nome non esiste, resta nulla.
- Idempotenza sull'`id`: la stessa richiesta ripetuta non crea duplicati (`200`, `created: false`). Se l'id appartiene a un altro utente: `409` `Voce di diario non valida`, `Entry id already in use.`
- I grammi si salvano arrotondati a 1 decimale. `Source = photodrop`, `UserId = Service:OwnerId`.

## 4. Flusso endpoint

```mermaid
flowchart LR
    A[POST /service/diary/entries] --> B{X-Service-Key valida}
    B -- no --> C[401]
    B -- sì --> V{Validator}
    V -- no --> D[400 ValidationProblem]
    V -- sì --> E[DiaryService]
    E --> F{Alimento e sezione<br/>esistono}
    F -- no --> G[400 ProblemDetails]
    F -- sì --> H{id già presente}
    H -- altro utente --> I[409]
    H -- stesso utente --> J[200 created=false]
    H -- nuovo --> K[(DrNutrizioNinoContext)]
    K --> L[201 created=true]
```

## 5. Test

`ServiceAndDiaryAuthorizationTest` (`401` senza chiave, con chiave errata, con la chiave MCP o un header `Authorization`), `DiaryValidatorsTest`.

---
*Revisione v1.1 — 2026-12-02 03:43 — claude-sonnet-5-5 — allineamento al codice: autenticazione, tabella di validazione, 200/201/400/401/409*
