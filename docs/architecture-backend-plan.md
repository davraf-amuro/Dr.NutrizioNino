# Backend Architecture — Piano interventi

> **Documento storico**: analisi dell'aprile 2026 con verifica al 2026-12-02 (e note puntuali successive). Non descrive lo stato attuale: vedi [architettura.md](architettura.md).

## Obiettivi

- Uniformare `CancellationToken` su tutti i metodi repository I/O.
- Rimuovere `EnableSensitiveDataLogging` dalla configurazione di produzione.
- Introdurre suite di integration test sui path CRUD principali.
- Baseline metriche di latenza endpoint.

---

## Backlog

| ID | Intervento | Effort | Stato |
|----|------------|--------|-------|
| B01 | Versioning URL `api/v{version}/...` su tutti gli endpoint | M | ✅ Completato |
| B02 | `ValidatorMiddleware` allineato alle route reali | S | ✅ Completato |
| B03 | CORS per `PUT`, `DELETE` | S | ✅ Completato |
| B04 | CRUD completo, validazioni duplicati, FK protection su tutti i domini | M | ✅ Completato |
| B10 | `DatabaseExceptionHandler` — 503 su errori connessione DB | S | ✅ Completato |
| B11 | Rimozione `Calorie` da `Foods`/`Dishes` — calcolata nelle view da nutriente Energia | M | ✅ Completato |
| B05 | `CancellationToken` uniforme nei repository | M | ⚠️ Parziale |
| B06 | Logging: disabilitare `EnableSensitiveDataLogging` in prod | S | ⚠️ Parziale |
| B07 | OpenAPI metadata uniformi (`Produces`, `WithName`, `WithSummary`) | M | ✅ Completato |
| B08 | Integration test — happy-path + 404 + 409 per endpoint CRUD | M | ⚠️ Da fare |
| B09 | Baseline metriche latenza P95 | M | ⚠️ Da fare |

---

## Prossime priorità

### Quick Wins

- **B05**: aggiungere `CancellationToken` ai metodi repository che ne sono privi.
- **B06**: rimuovere o condizionare `EnableSensitiveDataLogging` all'ambiente di sviluppo.

### Mid-term

- **B08**: integration test per endpoint Foods, Nutrients, Categories, Supermarkets:
  - happy-path GET / POST / PUT / DELETE
  - not-found (404)
  - conflict (409) su duplicati e FK in uso

### Strategic

- **B09**: misurare P95 latenza e query-count per i path principali.

---

## KPI

| KPI | Target | Stato |
|-----|--------|-------|
| Endpoint con route versionata | 100% | ✅ |
| Endpoint con metadata OpenAPI completa | 100% | ✅ |
| Errori runtime da metodi non implementati | 0 | ✅ |
| Middleware allineato alle route reali | ✅ | ✅ |
| Metodi repository con `CancellationToken` | 100% | ⚠️ Parziale |
| `EnableSensitiveDataLogging` disabilitato in prod | ✅ | ⚠️ Da fare |
| Copertura integration test endpoint core | ≥ happy-path + 404 + 409 | ⚠️ Da fare |

---

## Verifica sul codice attuale (2026-12-02)

Il backlog sopra è storico (2026-04-04) e viene conservato com'è. Stato di ogni voce confrontato con `src/Dr.NutrizioNino.Api` e `test/`. Legenda: **Risolto**, **Ancora aperto**, **Non più applicabile**, **Da verificare**. Nota: nel backlog gli ID `B10` e `B11` indicano interventi diversi da quelli di `architecture-backend-findings.md` (qui `B10` = `DatabaseExceptionHandler`, `B11` = rimozione `Calorie`).

| ID | Intervento | Stato al 2026-12-02 | Nota |
|----|------------|---------------------|------|
| B01 | Versioning URL | Risolto | Tutti i gruppi su `api/v{version:apiVersion}/...` |
| B02 | `ValidatorMiddleware` allineato alle route | Non più applicabile | Il middleware non esiste più; la validazione usa `IValidator<T>` negli handler (`Validators/`) |
| B03 | CORS per `PUT`, `DELETE` | Risolto | Metodi `GET`, `POST`, `PUT`, `PATCH`, `DELETE`, `OPTIONS`; resta `AllowCredentials()` (vedi findings, B03) |
| B04 | CRUD completo, duplicati, FK protection | Risolto | Per le unità di misura manca un endpoint `is-in-use` dedicato; il controllo c'è nella `DELETE` |
| B10 | `DatabaseExceptionHandler` (503) | Risolto | Registrato in `Program.cs` |
| B11 | Rimozione `Calorie` da tabelle | Da verificare lo schema | I DTO delle liste espongono `Calorie` calcolata dalle view |
| B05 | `CancellationToken` nei repository | Risolto | 111 metodi `public ... Async` di `DrRepository*.cs` su 111 lo accettano; i servizi non sono stati verificati uno a uno |
| B06 | `EnableSensitiveDataLogging` solo in sviluppo | Parzialmente risolto | `Program.cs` lo limita a `IsDevelopment()`; resta il fallback in `DrNutrizioNinoContext.OnConfiguring`, raggiungibilità in produzione **Da verificare**. **Aggiornamento 2026-12-30: chiuso**, `OnConfiguring` imposta solo il logger factory. |
| B07 | Metadata OpenAPI uniformi | Risolto per i gruppi esaminati | I gruppi letti per questa verifica (marche, supermercati, categorie, nutrienti, unità, auth, admin, profilo, fabbisogno, stato) usano `Produces`, `WithName`, `WithSummary`; i gruppi aggiunti dopo il 2026-04 non sono stati controllati tutti: **Da verificare** |
| B08 | Integration test happy-path + 404 + 409 | Ancora aperto | Esistono test di autorizzazione delle scritture sui cataloghi, servizio/diario, validatori e calcolo bozza alimento; mancano `404`/`409` per i CRUD |
| B09 | Baseline latenza P95 | Ancora aperto | Nessuna misura trovata |

### KPI: stato

| KPI | Stato al 2026-12-02 |
|-----|---------------------|
| Endpoint con route versionata | Rispettato |
| Endpoint con metadata OpenAPI completa | Da verificare sui gruppi aggiunti dopo il 2026-04 |
| Errori runtime da metodi non implementati | Nessuno noto (non misurato) |
| Middleware allineato alle route reali | Non più applicabile |
| Metodi repository con `CancellationToken` | Rispettato nel repository (111 su 111) |
| `EnableSensitiveDataLogging` disabilitato in prod | Rispettato in `Program.cs`; fallback in `OnConfiguring` Da verificare. **Aggiornamento 2026-12-30: chiuso**, `OnConfiguring` imposta solo il logger factory. |
| Copertura integration test endpoint core | Non rispettato (mancano `404` e `409`) |

### Priorità residue

1. **B08**: casi `404` e `409` per Foods, Nutrients, Categories, Supermarkets, Units; `401`/`403` per `Auth` e `Admin`; `401` per le scritture di `Brands`.
2. **B06**: chiarire il fallback in `OnConfiguring`. **Aggiornamento 2026-12-30: chiuso**, `OnConfiguring` imposta solo il logger factory.
3. **B09**: baseline P95 e numero di query per richiesta.
4. Nuovi punti emersi: valutare `AllowCredentials()` nel CORS e l'esposizione di `lastError` nell'endpoint di stato anonimo.

---
*Revisione v1.2 — 2026-12-30 15:42 — claude-sonnet-5-6 — avviso di documento storico, B06 chiuso*
