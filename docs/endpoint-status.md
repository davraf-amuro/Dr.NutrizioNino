# Endpoint group: Status

## 1. Introduzione

Il gruppo `Status` espone lo stato di raggiungibilità del database e permette di ritentare la connessione senza riavviare il processo. Serve la strategia di avvio resiliente: se il database non risponde all'avvio, l'API parte comunque in stato degradato invece di terminare.

- **Route base:** `api/v1/status`
- **Tag Scalar:** `Status`
- **File di mapping:** `src/Dr.NutrizioNino.Api/Endpoints/HealthMapping.cs`
- **Versione API:** v1

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `HealthMapping` | Mapping degli endpoint di stato |
| `DatabaseStartupService` | Singleton: verifica connessione, seed dei ruoli, memorizza ultimo errore e istante del controllo |
| `DatabaseStatusResponse` | DTO di risposta: `DatabaseReady`, `LastError`, `LastCheckedUtc` (definito in `HealthMapping.cs`) |
| `DatabaseExceptionHandler` | Traduce in `503 ProblemDetails` "Base Dati non pronta" gli errori SQL Server sugli altri endpoint: non solo quelli di connessione, anche ogni `SqlException` annidata (per esempio la violazione di un vincolo) |

Entrambi gli endpoint sono dichiarati `AllowAnonymous()`: l'autenticazione dipende dal database, quindi devono restare raggiungibili proprio quando il database è giù.

## 3. Descrizione endpoint

| Metodo | URL | Auth | Risposta |
|--------|-----|------|----------|
| GET | `/api/v1/status` | anonimo | `200` `DatabaseStatusResponse { databaseReady, lastError, lastCheckedUtc }`, sempre `200` anche a database non raggiungibile |
| POST | `/api/v1/status/retry-database` | anonimo | `200` `DatabaseStatusResponse` (con `lastError` nullo) · `503` `ProblemDetails` "Base Dati non pronta" se ancora non raggiungibile |

### Comportamento reale

- `GET` esegue un controllo **live** (`CheckConnectionAsync`): oltre a `CanConnect` fa una lettura reale su una tabella, quindi un database che accetta connessioni ma ha dati illeggibili risulta non pronto. Non esegue il seed dei ruoli.
- `POST retry-database` esegue `TryInitializeAsync`: connessione più seed dei ruoli `User` e `Admin`. In caso di fallimento il `detail` del `503` contiene il messaggio generico `Il database non è raggiungibile.`.
- **Esposizione dell'errore**: `lastError` e il `detail` del `503` riportano sempre il messaggio generico `Il database non è raggiungibile.`, mai il testo dell'eccezione (che può contenere nomi di server o database). L'eccezione completa è solo nel log strutturato (`ExceptionType`, stack trace).
- **Nessun limite di frequenza** sull'endpoint di retry: il rate limiter definisce solo le policy `vision`, `aliases`, `food-search`, `mcp`.
- Non esiste un endpoint `/health` dedicato: l'`healthcheck` del container in `docker-compose.yml` interroga `GET /api/v1/status` con il solo `bash` (l'immagine non ha `curl` né `wget`). Lo script controlla solo il codice HTTP `200`, non `databaseReady`. In pratica il controllo aspetta 5 secondi, mentre a database irraggiungibile la risposta arriva dopo circa 15 secondi: il container risulta quindi non sano, ma non viene riavviato (tempo misurato con un database irraggiungibile).

## 4. Flusso endpoint

```mermaid
flowchart LR
    A[GET /status] --> B[DatabaseStartupService<br/>CheckConnectionAsync]
    B --> C[DatabaseStatusResponse<br/>DatabaseReady, LastError, LastCheckedUtc]
    C --> D[200 OK sempre]
```

```mermaid
flowchart LR
    A[POST /status/retry-database] --> B[DatabaseStartupService<br/>TryInitializeAsync]
    B --> C{Connessione riuscita}
    C -- sì --> D[Seed ruoli User e Admin]
    D --> E[200 OK]
    C -- no --> F[503 ProblemDetails<br/>Base Dati non pronta]
```

Allo startup `Program.cs` invoca `TryInitializeAsync`: in caso di esito negativo scrive un warning e prosegue, lasciando all'operatore la scelta di chiamare `retry-database`.

## 5. Test ed esempi

- Test: nessun test dedicato nel progetto `test/Dr.NutrizioNino.Api.IntegrationTest`.
- Esempi di chiamata: `src/Dr.NutrizioNino.Api/Health.http`.

---
*Revisione v1.4 — 2026-12-30 15:59 — claude-opus-5-6 — criterio dell'healthcheck corretto dopo una prova*
