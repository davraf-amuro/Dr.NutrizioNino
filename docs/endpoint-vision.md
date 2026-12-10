# Endpoint group: Vision

## 1. Introduzione

Il gruppo `Vision` espone l'elenco dei provider LLM registrati per l'estrazione dei nutrienti da foto di etichette. Il frontend lo interroga per popolare la scelta del provider prima di chiamare `POST /api/v1/foods/extract-nutrients` (gruppo `Foods`, vedi `endpoint-foods.md`). Il flusso delle foto degli alimenti dal telefono non usa questi provider: passa dalla skill `dr-inbox-alimenti` e dal server MCP (vedi `endpoint-mcp.md`).

- **Route base:** `api/v1/vision`
- **Tag Scalar:** `Vision`
- **File di mapping:** `Endpoints/VisionProvidersMapping.cs`
- **Versione API:** v1

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `VisionProvidersMapping` | Mapping dell'endpoint di elenco |
| `VisionProviderFactory` | Conosce le implementazioni registrate e ne espone chiave ed etichetta |
| `IVisionProvider` | Contratto dei provider |
| `OllamaVisionProvider` | Modello locale servito da Ollama |
| `ClaudeVisionProvider` | API Anthropic Claude |
| `AzureVisionProvider` | Azure AI Foundry |
| `VisionProviderInfo` | DTO di risposta: `key` ed `label` |

I provider sono registrati come singleton in `Program.cs`: `OllamaVisionProvider` usa un `SemaphoreSlim` per serializzare le richieste al modello locale. L'elenco riporta i provider **registrati**, non verifica che siano configurati o raggiungibili: la loro configurazione sta nella sezione `Vision` di `appsettings`. Da verificare cosa risponde un provider registrato ma non configurato quando viene chiamato.

## 3. Descrizione endpoint

| Metodo | URL | Auth | Descrizione | Parametri | Risposta |
|--------|-----|------|-------------|-----------|----------|
| GET | `/api/v1/vision/providers` | JWT | Elenco dei provider LLM registrati | — | `200` `IReadOnlyList<VisionProviderInfo>`: `[{ key, label }]` · `401` |

Chiavi e etichette restituite: `ollama` (`Ollama (locale)`), `claude` (`Claude API`), `azure` (`Azure AI Foundry`). L'ordine dell'elenco non è garantito (deriva da un dizionario).

**Autenticazione:** richiesta su tutto il gruppo (`RequireAuthorization()` sul `MapGroup`); senza token `401`. Nessun ruolo particolare.

Uso della chiave: il valore `key` è quello da passare come `providerKey` a `POST /api/v1/foods/extract-nutrients`. Una chiave sconosciuta in quella chiamata ricade su `ollama` (con un warning nel log). Quell'endpoint è limitato a 3 richieste al minuto (policy `vision`, finestra scorrevole **condivisa da tutti gli utenti**: il contatore non è per utente) e risponde `400` (`ValidationProblem`) se `base64Image` o `providerKey` mancano o l'immagine supera circa 10 MB, `422` se non estrae nutrienti, `429` oltre il limite.

## 4. Flusso endpoint

```mermaid
flowchart LR
    A[GET /vision/providers] --> B{Token valido}
    B -- no --> C[401]
    B -- sì --> D[VisionProviderFactory]
    D --> E[IVisionProvider registrati:<br/>Ollama, Claude, Azure]
    E --> F[VisionProviderInfo<br/>key + label]
    F --> G[200 OK]
```

L'endpoint non accede al database: legge solo i provider registrati nel container di dipendenze, senza validatore perché non ha input.

## 5. Esempi

Per i casi d'uso dell'estrazione vera e propria fare riferimento a `src/Dr.NutrizioNino.Api/FoodVision.http`.

---
*Revisione v1.3 — 2026-12-10 20:56 — claude-opus-5-5 — 400 di `extract-nutrients` come `ValidationProblem`, tetto di circa 10 MB*