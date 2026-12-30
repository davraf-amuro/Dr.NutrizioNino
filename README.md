# Dr.NutrizioNino

Diario alimentare web. Censisce alimenti con i relativi nutrienti, li compone in ricette (con peso cotto facoltativo), li organizza in simulazioni di giornata confrontabili con il fabbisogno nutrizionale personale e tiene il diario di ciò che si mangia davvero: alimenti e ricette in grammi o in misure casalinghe ("2 cucchiai"), totali del giorno con barre di avanzamento verso l'obiettivo, analisi per pasto e confronto fra giorni. Dalle misurazioni, dall'età e dal livello di attività calcola la scheda energetica (dispendio stimato meno il deficit scelto), da cui si prende l'obiettivo giornaliero, e prevede in quanto tempo si arriva al peso ideale. La scheda Sciaudone resta come confronto.

I nutrienti entrano in tre modi: a mano, dalla foto di un'etichetta tramite un provider LLM a scelta (estrazione Vision) oppure dal telefono, con l'app dr-photodrop, la skill `dr-inbox-alimenti` e il server MCP `nutrizionino`. Un'app Android offline-first (`src/Dr.NutrizioNino.Android`) tiene il diario e crea ricette sul telefono e si sincronizza con il PC quando il telefono è nella Wi-Fi di casa.

Backend Minimal API .NET 11 con EF Core e SQL Server 2025, frontend SPA Vue 3 con Naive UI, autenticazione JWT con ruoli `User` e `Admin` (più chiavi dedicate per app Android, dr-photodrop e MCP). API e frontend girano in due container Docker (`api` e `fe`, vedi `docker-compose.yml`).

Per installazione, avvio locale, struttura del codice e convenzioni: [`docs/onboarding.md`](docs/onboarding.md). Per come sono fatti i componenti e perché: [`docs/architettura.md`](docs/architettura.md).

## Struttura del repository

| Cartella | Contenuto |
|----------|-----------|
| `src/Dr.NutrizioNino.Api` | Backend Minimal API, server MCP su `/mcp`, sincronizzazione `api/v1/sync/*`, `Dockerfile` |
| `src/Dr.NutrizioNino.Models` | DTO condivisi |
| `src/Dr.NutrizioNino.WebVue` | Frontend Vue 3 ([README del frontend](src/Dr.NutrizioNino.WebVue/README.md)) |
| `src/Dr.NutrizioNino.Android` | App Android Kotlin/Compose offline-first, versione 1.3.0 ([README dell'app](src/Dr.NutrizioNino.Android/README.md)); progetto Gradle, fuori dalla solution .NET |
| `test/Dr.NutrizioNino.Api.IntegrationTest` | Test xUnit (356 casi da 200 metodi: 157 `Fact` e 43 `Theory`, una riga di dati = un caso); quelli con `Category=Unit` (15 file) girano in CI, gli altri richiedono un SQL Server raggiungibile |
| `schema-migrations/` | Script SQL di evoluzione dello schema, applicati a mano con `sqlcmd` |
| `briefs/` | Richieste dell'utente in Markdown, da cui nascono i piani |
| `.ai/plans/` | Piani di lavoro |
| `scripts/` | `normalize-eol.ps1` (normalizzazione dei fine riga) |

## Avvio rapido

Prerequisiti, configurazione locale e comandi completi sono in [`docs/onboarding.md`](docs/onboarding.md). In sintesi:

| Cosa | Comando |
|------|---------|
| API in sviluppo (Scalar su `http://localhost:5083/scalar`) | `dotnet run --project src/Dr.NutrizioNino.Api` |
| Frontend in sviluppo | `npm install` e `npm run dev` in `src/Dr.NutrizioNino.WebVue` |
| API e frontend in Docker | `docker compose up -d --build` (serve un `.env`, modello in `.env.example`) |
| App Android (APK di debug) | `.\gradlew.bat assembleDebug testDebugUnitTest lint` in `src/Dr.NutrizioNino.Android` (JDK 21 e Android SDK) |

## Integrazione continua

Il workflow `.github/workflows/ci.yml` gira su push e pull request verso `master` e `dev`.

| Job | Cosa fa |
|-----|---------|
| Backend (.NET 11) | `dotnet restore`, `dotnet format --verify-no-changes`, build in Release della solution, test con filtro `Category=Unit` (senza database) |
| Frontend (Vue 3) | `npm ci`, ESLint senza `--fix`, `npm run type-check`, `npm run build-only` |

Gli altri test di integrazione e l'app Android non sono nel workflow: per i primi servirebbe un SQL Server raggiungibile. Altri workflow (CodeQL, pubblicazione NuGet): non presenti, in `.github/workflows/` c'è solo `ci.yml`.

Ultimo tag: `v1.5.0`.

## Documentazione

### Schede di progetto e guide

| File | Contenuto |
|------|-----------|
| [docs/card-Dr.NutrizioNino.Api.md](docs/card-Dr.NutrizioNino.Api.md) | Scheda del backend: stack, dipendenze, endpoint group, database, servizi esterni, hosting |
| [docs/card-Dr.NutrizioNino.WebVue.md](docs/card-Dr.NutrizioNino.WebVue.md) | Scheda del frontend: stack, dipendenze, struttura, comandi |
| [docs/card-Dr.NutrizioNino.Android.md](docs/card-Dr.NutrizioNino.Android.md) | Scheda dell'app Android: stack, dipendenze, database locale, regole, comandi |
| [docs/architettura.md](docs/architettura.md) | Componenti, decisioni, flussi principali, modello dati, limiti noti |
| [docs/onboarding.md](docs/onboarding.md) | Guida di ingresso: stack, avvio, struttura del codice, convenzioni, flusso di lavoro |
| [docs/authentication.md](docs/authentication.md) | Flusso JWT, navigation guard, endpoint protetti, chiavi di servizio, MCP e dispositivi |

### Endpoint API

| File | Contenuto |
|------|-----------|
| [docs/endpoint-foods.md](docs/endpoint-foods.md) | Alimenti: CRUD, dashboard, nomi simili, estrazione nutrienti da immagine |
| [docs/endpoint-recipes.md](docs/endpoint-recipes.md) | Ricette: CRUD, modifica, peso cotto, clonazione, ricalcolo nutrizionale, riscalamento del peso |
| [docs/endpoint-brands.md](docs/endpoint-brands.md) | Marche: CRUD, verifica utilizzo, clonazione |
| [docs/endpoint-nutrients.md](docs/endpoint-nutrients.md) | Nutrienti: CRUD, riordino, alias riconosciuti dall'AI |
| [docs/endpoint-units-of-measures.md](docs/endpoint-units-of-measures.md) | Unità di misura: CRUD |
| [docs/endpoint-supermarkets.md](docs/endpoint-supermarkets.md) | Supermercati: CRUD, verifica utilizzo |
| [docs/endpoint-categories.md](docs/endpoint-categories.md) | Categorie merceologiche: CRUD, verifica utilizzo |
| [docs/endpoint-auth.md](docs/endpoint-auth.md) | Login, logout, dati dell'utente autenticato |
| [docs/endpoint-admin.md](docs/endpoint-admin.md) | Gestione utenti riservata agli amministratori |
| [docs/endpoint-user-profile.md](docs/endpoint-user-profile.md) | Storico misurazioni, pesata rapida, scheda energetica con ritmo e previsione, scheda Sciaudone di confronto |
| [docs/endpoint-users.md](docs/endpoint-users.md) | Preferenze di visualizzazione dei grafici |
| [docs/endpoint-nutritional-target.md](docs/endpoint-nutritional-target.md) | Obiettivo nutrizionale giornaliero con data di validità, fibre e range: manuale o copiato da una scheda |
| [docs/endpoint-daily-simulations.md](docs/endpoint-daily-simulations.md) | Simulazioni di giornata: CRUD, voci, confronto |
| [docs/endpoint-sections.md](docs/endpoint-sections.md) | Sezioni della giornata alimentare |
| [docs/endpoint-diary.md](docs/endpoint-diary.md) | Diario alimentare: voci di alimenti e ricette, snapshot dei nutrienti, totali, dashboard dei giorni, analisi per pasto, voci provvisorie da riconciliare |
| [docs/endpoint-measures.md](docs/endpoint-measures.md) | Misure casalinghe di alimenti e ricette ("1 cucchiaio = 20 g") |
| [docs/endpoint-food-issues.md](docs/endpoint-food-issues.md) | Problemi sugli alimenti (solo backoffice, solo amministratori) |
| [docs/endpoint-service.md](docs/endpoint-service.md) | Accesso di servizio per l'app dr-photodrop (header `X-Service-Key`) |
| [docs/endpoint-sync.md](docs/endpoint-sync.md) | Sincronizzazione dell'app Android: pull incrementale con cursore, push idempotente (header `X-Device-Key`) |
| [docs/endpoint-device-tokens.md](docs/endpoint-device-tokens.md) | Token dei dispositivi: genera, elenca, revoca |
| [docs/endpoint-mcp.md](docs/endpoint-mcp.md) | Server MCP `nutrizionino` su `/mcp`: tool, autenticazione, flusso dalle foto, ricette |
| [docs/endpoint-vision.md](docs/endpoint-vision.md) | Elenco dei provider LLM disponibili |
| [docs/endpoint-status.md](docs/endpoint-status.md) | Stato del database e retry della connessione |

### Analisi architetturale (storiche)

Sono fotografie datate, non lo stato attuale: per quello vedi [docs/architettura.md](docs/architettura.md).

| File | Contenuto |
|------|-----------|
| [docs/architecture-backend-findings.md](docs/architecture-backend-findings.md) | Mappa dell'architettura backend, rischi, anti-pattern rilevati |
| [docs/architecture-backend-plan.md](docs/architecture-backend-plan.md) | Backlog e KPI del backend |
| [docs/architecture-frontend-findings.md](docs/architecture-frontend-findings.md) | Mappa dell'architettura frontend, anti-pattern rilevati |
| [docs/architecture-frontend-plan.md](docs/architecture-frontend-plan.md) | Backlog e KPI del frontend |

La cartella `docs/migrations/` contiene due script SQL storici (`001_separate_dishes_table.sql`, `002_supermarkets.sql`); gli script correnti stanno in `schema-migrations/`.

---

*Revisione v2.7 — 2026-12-30 15:42 — claude-sonnet-5-6 — conteggio test, tag v1.5.0, analisi architetturali indicate come storiche*
