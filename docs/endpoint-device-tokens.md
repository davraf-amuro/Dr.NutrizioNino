# Endpoint group: DeviceTokens (dispositivi dell'utente)

## 1. Introduzione

Gli endpoint `device-tokens` gestiscono i dispositivi (app Android) dell'utente autenticato: creano un token, elencano i dispositivi e li revocano. Il token generato serve poi nell'header `X-Device-Key` degli endpoint di sincronizzazione (vedi `endpoint-sync.md`). L'interfaccia è la pagina profilo "Dispositivi" del frontend web.

- **Route base:** `api/v1/device-tokens`
- **Tag Scalar:** `DeviceTokens`
- **File di mapping:** `Endpoints/DeviceTokenEndpoints.cs`
- **Autenticazione:** JWT Bearer dell'utente (`RequireAuthorization()`)

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `DeviceTokenEndpoints` | Mapping, validazione del corpo, tetto ai dispositivi, risposte `ProblemDetails` |
| `CreateDeviceTokenRequestValidator` | Validatore esplicito del nome |
| `DeviceTokenHasher` | Genera il token (32 byte casuali, Base64Url, 43 caratteri) e ne calcola lo SHA-256 |
| `DrRepository` | Conteggio, inserimento, elenco e revoca dei token (EF Core) |

### Sicurezza del token

- Il token in chiaro compare **solo** nella risposta di `POST` e non è più recuperabile.
- Nel DB resta solo lo SHA-256 (`TokenHash`).
- La revoca imposta `RevokedAt`: dalla richiesta successiva il telefono riceve `401`.
- Nei documenti e negli esempi usare `<deviceKey>`, mai un valore reale.

## 3. Descrizione endpoint

| Metodo | URL | Descrizione | Parametri | Risposta |
|--------|-----|-------------|-----------|----------|
| POST | `/api/v1/device-tokens` | Genera un token per un dispositivo | body `{ "name": "..." }` | `201` `{ id, name, token, createdAt }` · `400` · `401` · `403` · `409` |
| GET | `/api/v1/device-tokens` | Dispositivi dell'utente, dal più recente, revocati inclusi; non restituisce mai il token | — | `200` `[{ id, name, createdAt, lastUsedAt, revokedAt }]` · `401` · `403` |
| DELETE | `/api/v1/device-tokens/{id}` | Revoca un dispositivo dell'utente | `id` (guid) | `204` · `401` · `403` · `404` |

`403` compare solo se l'identità non porta un id utente valido.

### POST

Validazione (`CreateDeviceTokenRequestValidator`, prima di ogni accesso ai dati; errore → `400` `ValidationProblem`):

| Campo | Regola |
|-------|--------|
| `name` | obbligatorio; dopo il trim al massimo 50 caratteri |

Regole:

- Al massimo **10** dispositivi attivi per utente. Oltre, `409` `Troppi dispositivi`: va revocato un dispositivo prima di aggiungerne un altro.
- Il nome viene salvato dopo il trim.

### DELETE

Solo i propri dispositivi: l'id di un altro utente è indistinguibile da un id inesistente (`404` `Data Not Found`). Il record resta nell'elenco con `revokedAt` valorizzato.

## 4. Flusso endpoint

```mermaid
flowchart LR
    A[POST device-tokens] --> V{Validator name}
    V -- non valido --> E400[400 ValidationProblem]
    V -- ok --> C{Meno di 10 dispositivi attivi?}
    C -- no --> E409[409 Troppi dispositivi]
    C -- si --> H[DeviceTokenHasher: token e SHA-256]
    H --> R[DrRepository: salva l'hash]
    R --> D[DeviceTokenCreatedDto con token in chiaro]
    D --> OK[201]
```

```mermaid
flowchart LR
    A[DELETE device-tokens/id] --> R[DrRepository: revoca se del chiamante]
    R -- non trovato --> E404[404]
    R -- revocato --> OK[204]
```

## 5. Esempi

Per i casi d'uso fare riferimento a `src/Dr.NutrizioNino.Api/Sync.http`.

---
*Revisione v1.0 — 2026-12-05 19:40 — claude-sonnet-5-5*
