# Onboarding — Dr.NutrizioNino

## 1. Il progetto in tre righe

Dr.NutrizioNino è un diario alimentare web. Registra alimenti, marche, categorie, supermercati e nutrienti, li compone in ricette e simulazioni di giornata confrontabili con il fabbisogno personale dell'utente, e tiene il diario di ciò che si mangia.
Il valore aggiunto è l'ingresso dei dati dalle foto: estrazione dei nutrienti da un'etichetta tramite un provider LLM scelto dall'utente, e flusso dal telefono (app Android dr-photodrop, skill `dr-inbox-alimenti`, server MCP `nutrizionino`).
Backend Minimal API .NET 11, frontend SPA Vue 3, database SQL Server 2025, API e frontend in due container Docker.

## 2. Stack e scelte tecniche

| Tecnologia | Versione | Motivo della scelta |
|------------|----------|---------------------|
| .NET | 11 (`net11.0`) | Standard di progetto; SDK `11.0.100` in `global.json`, `rollForward: latestMajor` |
| C# | 15 | Default del compilatore su `net11.0`: `LangVersion` non è impostata in `Directory.Build.props`, che attiva `Nullable` e `ImplicitUsings` |
| ASP.NET Core Minimal API | 11 | Nessun Controller: gli endpoint sono extension method in `Endpoints/` |
| EF Core | 11.0.0 (`SqlServer`) | Accesso dati; registrato come `AddDbContextFactory` |
| ASP.NET Core Identity | 11.0.0 | Utenti e ruoli; `ApplicationUser` con chiave `Guid` |
| JWT Bearer | 11.0.0 | Autenticazione stateless degli utenti |
| Asp.Versioning | 10.2.x | Versionamento via URL segment (`api/v1/...`) |
| Scalar | 3.4.1 | UI di documentazione API, esposta solo in Development |
| Serilog | 11.0.0 | Logging strutturato su console e file |
| TinyHelpers.AspNetCore | 4.2.19 | `ProblemDetails` di default e transformer OpenAPI |
| ModelContextProtocol.AspNetCore | 2.4.0 | Server MCP su HTTP stateless, endpoint `/mcp` |
| SQL Server | 2025 | Database `DrNutrizioNino`, in locale sull'host Windows |
| Vue | 3.5 | Frontend SPA, Composition API |
| TypeScript | ~5.9 | Tipizzazione allineata ai DTO backend |
| Vite | 8 | Dev server e build frontend |
| Naive UI | 2.45 | Libreria componenti |
| Chart.js + vue-chartjs | 4.6 / 5.3 | Grafici nutrienti, con `chartjs-plugin-annotation` per le soglie |
| Axios | 1.21 | Client HTTP con interceptor JWT |
| xUnit | 2.9.3 | Test in `test/Dr.NutrizioNino.Api.IntegrationTest` |
| Docker | — | Due container: `api` (immagine aspnet) e `fe` (nginx), da `docker-compose.yml` |

Le versioni vengono dai `.csproj` e da `package.json`. Nel frontend vale l'intervallo semver (`^`), non la versione installata.

## 3. Come avviare il progetto

**Prerequisiti:** .NET 11 SDK, Node.js, un'istanza SQL Server raggiungibile con il database `DrNutrizioNino`, Docker per la modalità a container.

**Passo 1 — clone e submodule**

```bash
git clone https://github.com/davraf-amuro/Dr.NutrizioNino.git
cd Dr.NutrizioNino
git submodule update --init --recursive
```

Il submodule è `tools/dr-mcp-dbschema` (server MCP per leggere lo schema del database da Claude Code).

**Passo 2 — schema del database**

Gli script in `schema-migrations/` si applicano a mano con `sqlcmd`, in ordine di nome file (vedi sezione 6). Un database nuovo richiede tutti gli script.

**Passo 3 — configurazione locale del backend**

`src/Dr.NutrizioNino.Api/appsettings.local.json` non è committato. Va creato con almeno:

```json
{
  "ConnectionStrings": {
    "DrNutrizioNinoSql": "Data Source=<server>;Initial Catalog=DrNutrizioNino;Integrated Security=True;Encrypt=True;Trust Server Certificate=True"
  },
  "Jwt": { "Secret": "<segreto di almeno 32 caratteri>" },
  "AllowedOrigins": [ "http://localhost:5173" ]
}
```

Per usare l'estrazione da immagine serve anche la sezione `Vision` con endpoint e credenziali di almeno un provider (`Ollama`, `Claude`, `Azure`). Le sezioni `Mcp` e `Service` (chiavi e utente proprietario) servono solo se si usano il server MCP e l'app dr-photodrop: senza `ApiKey` i due accessi rifiutano ogni richiesta.

**Passo 4 — avvio backend**

```bash
cd src/Dr.NutrizioNino.Api
dotnet run
```

API su `http://localhost:5083`, documentazione Scalar su `http://localhost:5083/scalar`.

Se il database non risponde, l'API parte comunque in stato degradato: `GET /api/v1/status` riporta l'errore, `POST /api/v1/status/retry-database` ritenta connessione e seed dei ruoli.

**Passo 5 — avvio frontend**

```bash
cd src/Dr.NutrizioNino.WebVue
npm install
npm run dev
```

Frontend su `http://localhost:5173`. La base URL dell'API si configura in `.env.development` tramite `VITE_API_BASE_URL`. Dettagli nel [README del frontend](../src/Dr.NutrizioNino.WebVue/README.md).

**Avvio in Docker**

```bash
cp .env.example .env     # poi compilare i segnaposto
docker compose up -d --build
```

| Aspetto | Valore |
|---------|--------|
| Container | `api` (`dr-nutrizionino-api`) e `fe` (`dr-nutrizionino-fe`, nginx) |
| Rete | `spectre-net`, esterna: deve esistere prima dell'avvio |
| Accesso browser | `http://nutrizionino.spectre.local`, tramite nginx-proxy sulla rete `spectre-net`; il container `fe` inoltra `/api/` all'`api` |
| Porta pubblicata | solo `127.0.0.1:5070` → `8080` dell'`api`, per il server MCP (`http://localhost:5070/mcp`) |
| Ambiente | sempre `Production` nel container: niente Scalar né OpenAPI |
| SQL Server | sull'host, raggiunto come `host.docker.internal` (login SQL, non Integrated Security) |
| Segreti | nel `.env`, non committato; modello in `.env.example` |
| Healthcheck API | `GET /api/v1/status` |

**Avvio da VS Code:** `.vscode/launch.json` e `.vscode/tasks.json` sono versionati (profili `API (.NET)`, `Vue Dev Server`, `Full Stack (API + Vue)`). Si rigenerano con la skill `/dr-create-launch-profiles`.

## 4. Struttura del codice

```
Dr.NutrizioNino/
├── src/
│   ├── Dr.NutrizioNino.Api/        # Backend Minimal API + server MCP
│   ├── Dr.NutrizioNino.Models/     # DTO condivisi tra API e frontend
│   └── Dr.NutrizioNino.WebVue/     # Frontend Vue 3 (non è nella solution .NET)
├── test/
│   └── Dr.NutrizioNino.Api.IntegrationTest/  # Test xUnit
├── briefs/                         # Richieste dell'utente in Markdown
├── docs/                           # Documentazione
├── schema-migrations/              # Script SQL di evoluzione schema
├── scripts/                        # normalize-eol.ps1
├── tools/dr-mcp-dbschema/          # Submodule: MCP server per la lettura dello schema DB
├── .claude/skills/                 # Skill dr-* (installate dai pacchetti dr-guidelines) + nutrizionista
├── .github/                        # Istruzioni modulari, prompt, workflow CI
├── .ai/                            # Piani di lavoro (plans/), manifest pacchetti dr-*
├── docker-compose.yml              # Container api + fe
└── Directory.Build.props, global.json
```

**Backend — `src/Dr.NutrizioNino.Api/`**

| Cartella | Cosa contiene |
|----------|---------------|
| `Endpoints/` | Un file per gruppo di route, ognuno con un extension method `Map*Endpoints` invocato da `Program.cs`. È qui che si aggiunge un endpoint |
| `Services/` | Logica applicativa, una classe per dominio. Gli handler iniettano il Service, mai il livello dati |
| `Services/Vision/` | `IVisionProvider` e le tre implementazioni (Ollama, Claude, Azure) più la factory |
| `Validators/` | `IValidator<T>` e un validatore esplicito per ogni body che lo richiede (diario, problemi, ricette, bozza alimento, profilo) |
| `Mcp/` | Server MCP: `NutrizioNinoTools` (10 tool), autenticazione `X-Api-Key`, opzioni |
| `ServiceAuth/` | Autenticazione `X-Service-Key` per gli endpoint `service/*` (app dr-photodrop) |
| `Infrastructure/` | `DrNutrizioNinoContext` e `DrRepository`, entrambi divisi in file parziali per dominio |
| `Infrastructure/Models/` | Entità EF Core (tra cui `FoodIssue`, `FoodDiaryEntry`, `DiaryDailyTotal`) |
| `Infrastructure/Models/Configurations/` | `IEntityTypeConfiguration` per ogni entità: il mapping vive qui, non nel `DbContext` |
| `Infrastructure/Extensions/` | Metodi di proiezione entità → DTO |
| `Middleware/` | `HttpContextLogger`, `DatabaseExceptionHandler` |
| `Transformers/` | Transformer OpenAPI (`AddDocumentInformations`, `AddHeaders`, `AddGenericsInformations`) |
| `Helpers/` | `ClaimsPrincipalExtensions.GetUserId()`, costanti, mapper, `SciaudoneFormula` |

**Frontend — `src/Dr.NutrizioNino.WebVue/src/`**

| Cartella | Cosa contiene |
|----------|---------------|
| `modules/<feature>/api/` | Chiamate HTTP di una feature |
| `modules/<feature>/composables/` | Stato e logica riusabile della feature |
| `components/<Dominio>/` | Componenti UI raggruppati per dominio |
| `Interfaces/<dominio>/` | Tipi TypeScript allineati ai DTO backend |
| `core/http/` | `apiClient` Axios, interceptor JWT, `ApiError`, `tokenStorage` |
| `core/composables/`, `core/utils/` | Composable e helper trasversali |
| `views/` e `router/` | Pagine e route con navigation guard |

**Test — `test/Dr.NutrizioNino.Api.IntegrationTest/`**

131 test xUnit (numero fornito dal team, non ricontato nel codice) con `WebApplicationFactory<Program>`: validatori, calcolo della bozza alimento, autorizzazione degli endpoint di servizio e del diario, scritture dei cataloghi. Chiamano endpoint reali e richiedono un SQL Server raggiungibile.

## 5. Convenzioni obbligatorie

Fonte: `.github/copilot-instructions.md` e i file in `.github/instructions/`.

| Regola | Dove è definita |
|--------|-----------------|
| Endpoint solo come extension method in `Endpoints/`, mai Controller | `minimal-api-architecture.instructions.md` |
| Route sempre `api/v{version:apiVersion}/{gruppo}/{comando?}`, con `WithTags` + `WithApiVersionSet` + `MapToApiVersion` | `minimal-api-architecture.instructions.md` |
| Metadata OpenAPI completi su ogni endpoint: `WithSummary`, `WithDescription`, `WithName`, `Produces<T>` per ogni risultato | `minimal-api-architecture.instructions.md` |
| Handler iniettano il Service, mai direttamente il livello dati | `minimal-api-architecture.instructions.md` |
| Ogni body validato con un validatore esplicito | `input-validation.instructions.md` |
| Primary constructor e `async`/`await` su ogni I/O | `copilot-instructions.md` |
| Logging strutturato con placeholder, mai interpolazione di stringa nei log | `copilot-instructions.md`, `logging.instructions.md` |
| Naming: namespace `snake_case`, classi `PascalCase`, variabili `camelCase` | `copilot-instructions.md` |
| Un tipo per file, record inclusi | `code-organization.instructions.md` |
| Nessun valore letterale hardcoded: centralizzare in costanti o configurazione | `no-hardcoded-values.instructions.md` |
| Credenziali mai in file committati; `appsettings.local.json` e `.env` sono in `.gitignore` | `sensitive-data.instructions.md` |
| File di testo in LF, normalizzati con `scripts/normalize-eol.ps1` | `line-endings.instructions.md` |
| Task con ≥ 2 operazioni: piano su disco in `.ai/plans/<YYYY-MM-DD>-<slug>/` prima di agire | `plan-tracking.instructions.md` |
| Richiesta dell'utente in `briefs/`: piano sempre, anche per una sola operazione | `plan-tracking.instructions.md` |
| Ogni documento in `docs/` chiude con `*Revisione vN — YYYY-MM-DD HH:MM — modello*` | `doc-versioning.instructions.md` |
| Ogni regola condivisa deve funzionare sia con Claude Code sia con GitHub Copilot | `CLAUDE.md` |

**Regole di dominio da non rompere.**

- Le scritture dei cataloghi (marche, categorie, supermercati, unità di misura, nutrienti, alimenti) richiedono autenticazione; le sole letture sono anonime dove la documentazione dell'endpoint lo dichiara.
- I problemi sugli alimenti (`FoodIssues`) si vedono solo nel backoffice (`/food-issues`, policy `AdminOnly`), mai sul telefono e mai restituiti all'app dr-photodrop.
- Le ricette si modificano con `PUT /recipes/{id}`; `usageCount` indica quante volte una ricetta è usata e `POST /recipes/{id}/clone` la copia. Le simulazioni di giornata lavorano su una copia propria della ricetta.

**Divergenza nota tra istruzioni e codice.** `minimal-api-architecture.instructions.md` prescrive un Provider con `Filter.ToExpression()` e DTO con `static Projection`. Il codice usa invece `DrRepository`, diviso in file parziali per dominio, con proiezioni negli extension method di `Infrastructure/Extensions/`. Prima di allineare il codice alle istruzioni o viceversa, concorda la direzione: la scelta tocca tutti i gruppi di endpoint.

La copertura dei validatori sui singoli endpoint (alcuni controlli restano inline negli handler o in un `AddEndpointFilter`) non è stata ricontrollata endpoint per endpoint: Da verificare.

## 6. Flusso di lavoro

| Attività | Come si fa |
|----------|-----------|
| Branch di lavoro | Si parte da `dev`; `master` è il branch principale. I piani eseguibili usano un branch `plan/<slug>` |
| Promozione | Skill `/dr-promote-to <target-branch>`: commit, push e apertura della PR |
| Lint .NET (gate di push) | `dotnet format Dr.NutrizioNino.sln --verify-no-changes` (come in CI) |
| Lint frontend (gate di push) | `npm run lint` da `src/Dr.NutrizioNino.WebVue` (riscrive i file: la CI usa ESLint senza `--fix`) |
| Type-check frontend | `npm run type-check` |
| Test di integrazione | `dotnet test test/Dr.NutrizioNino.Api.IntegrationTest/Dr.NutrizioNino.Api.IntegrationTest.csproj` (serve SQL Server) |
| Aggiornamento linee guida | Skill `/dr-get-latest`: riesegue con `-Update` l'installer di ogni pacchetto dr-* elencato in `.ai/dr-guidelines-packages.json` |

> Regola assoluta: nessun `git push` senza verifica pulita. Exit code diverso da zero blocca la push.

**CI.** `.github/workflows/ci.yml` gira su push e pull request verso `master` e `dev`. Job Backend (.NET 11): `dotnet restore`, `dotnet format --verify-no-changes`, build in Release. Job Frontend: `npm ci`, ESLint, `type-check`, `build-only`. I test di integrazione non girano in CI perché manca un SQL Server raggiungibile. Altri job (CodeQL, pubblicazione NuGet): Da verificare, nel repository c'è solo `ci.yml`.

**Evoluzione dello schema database.** Il progetto non usa le migration EF Core. Gli script SQL stanno in `schema-migrations/` (nome `AAAA-MM-GG_descrizione.sql`) e si applicano con `sqlcmd` sul database prima di avviare il codice che li richiede. Gli ultimi aggiungono le tabelle `FoodIssues` e `FoodDiaryEntries` con la vista `vw_DiaryDailyTotals` (`2026-12-01_food-issues-and-diary.sql`) e l'indice sull'uso delle ricette (`2026-12-02_recipe-usage-index.sql`). `docs/migrations/` contiene due script storici.

**Rilasci.** Ultimo tag: `v1.2.0`.

## 7. Dati sensibili e configurazione locale

| File | Contenuto | Committato |
|------|-----------|------------|
| `src/Dr.NutrizioNino.Api/appsettings.json` | Solo placeholder | Sì |
| `src/Dr.NutrizioNino.Api/appsettings.local.json` | Connection string, `Jwt:Secret`, chiavi dei provider vision, `Mcp` e `Service` | No — in `.gitignore` |
| `.env` | Segreti per `docker compose` (`ConnectionStrings__...`, `Jwt__Secret`, `Vision__*`, `Mcp__*`, `Service__*`) | No — usare `.env.example` come modello |
| `src/Dr.NutrizioNino.WebVue/.env.development` | `VITE_API_BASE_URL` | Regolato dal `.gitignore` del frontend |
| `.mcp.json` | Configurazione MCP con percorsi reali | No — usare `.mcp.example.json` come modello |
| `docs/*-wiki.md` | Schede operative con valori reali | No — in `.gitignore` |

Ogni configurazione è sovrascrivibile da variabile d'ambiente: `Program.cs` chiama `AddEnvironmentVariables()` e il separatore di sezione è `__` (esempio: `ConnectionStrings__DrNutrizioNinoSql`).

Le chiavi `Mcp:ApiKey` e `Service:ApiKey` devono essere diverse tra loro e lunghe almeno 32 caratteri: sotto la soglia l'avvio fallisce.

Regole complete in `.github/instructions/sensitive-data.instructions.md`.

## 8. Dove chiedere / cosa leggere dopo

| Documento | Contenuto |
|-----------|-----------|
| [`CLAUDE.md`](../CLAUDE.md) | Regole di collaborazione con gli agenti AI, invocazione delle skill |
| [`.github/copilot-instructions.md`](../.github/copilot-instructions.md) | Standard di progetto, checklist pre e post generazione, gate di push |
| [`.github/instructions/`](../.github/instructions/) | Istruzioni modulari: architettura, logging, validazione, dati sensibili |
| [`README.md`](../README.md) | Indice della documentazione |
| [`docs/card-Dr.NutrizioNino.Api.md`](card-Dr.NutrizioNino.Api.md) | Scheda del backend: stack, dipendenze, endpoint group, hosting |
| [`docs/card-Dr.NutrizioNino.WebVue.md`](card-Dr.NutrizioNino.WebVue.md) | Scheda del frontend |
| [`docs/authentication.md`](authentication.md) | JWT, accesso di servizio, chiave MCP |
| [`docs/endpoint-mcp.md`](endpoint-mcp.md) | Server MCP `nutrizionino` e flusso dalle foto |
| [`docs/endpoint-service.md`](endpoint-service.md) | Endpoint dell'app dr-photodrop |
| `docs/endpoint-*.md` | Un documento per gruppo di endpoint, con tabelle e diagrammi di flusso |
| `http://localhost:5083/scalar` | Documentazione API interattiva, disponibile in Development |

Le domande sul dominio nutrizionale (formule, categorie, correttezza dei dati) hanno una skill dedicata: `/nutrizionista`.

---
*Revisione v2.2 — 2026-12-02 03:48 — claude-sonnet-5-5*
