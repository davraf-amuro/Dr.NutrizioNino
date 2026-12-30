# Card: Dr.NutrizioNino.Api

**Minimal API** che espone il diario alimentare Dr.NutrizioNino: alimenti, nutrienti, ricette, simulazioni giornaliere, diario, profilo con scheda energetica e obiettivo giornaliero, problemi sugli alimenti, estrazione nutrienti da foto di etichette tramite provider LLM, un server MCP per caricare alimenti dalle foto e comporre ricette e la sincronizzazione offline-first con l'app Android.
Espone 22 endpoint group REST (`Foods`, `Recipes`, `Brands`, `Nutrients`, `Units Of Measures`, `Supermarkets`, `Categories`, `Auth`, `Admin`, `UserProfile`, `Users`, `NutritionalTarget`, `DailySimulations`, `Sections`, `Diary`, `Measures`, `FoodIssues`, `Service`, `DeviceTokens`, `Sync`, `Vision`, `Status`) più l'endpoint MCP `/mcp`.

## Identificazione
- **Progetto:** Dr.NutrizioNino.Api
- **Solution:** Dr.NutrizioNino.sln
- **Workspace:** —
- **Repository:** https://github.com/davraf-amuro/Dr.NutrizioNino
- **Tipo Applicazione:** Minimal API (.NET 11)
- **Pattern Architetturale:** Minimal API + Service + Repository + Scalar
- **Versione Corrente:** v1 (API version); ultimo tag del repository `v1.5.0`
- **Owner/Team:**
- **Referente:** Davide Raffagli
- **Contatto Supporto:**

## Stack Tecnologico
- **Linguaggio Principale:** C# 15 (default del compilatore su `net11.0`)
- **Framework:** .NET 11 ASP.NET Core Minimal API
- **Target Framework:** net11.0 (da `Directory.Build.props`)
- **SDK Version:** Microsoft.NET.Sdk.Web — SDK `11.0.100` (`global.json`, `rollForward: latestMajor`)

## Endpoint Groups

| Group | File Mapping | Route Base | Tag Scalar |
|-------|--------------|------------|------------|
| `Foods` | `Endpoints/FoodEndpoints.cs`, `Endpoints/FoodVisionMapping.cs` | `api/v1/foods` | Foods |
| `Recipes` | `Endpoints/RecipeEndpoints.cs` | `api/v1/recipes` | Recipes |
| `Brands` | `Endpoints/BrandsEndpoints.cs` | `api/v1/brands` | Brands |
| `Nutrients` | `Endpoints/NutrientsEndpoints.cs`, `Endpoints/NutrientAliasMapping.cs` | `api/v1/nutrients` | Nutrients |
| `Units Of Measures` | `Endpoints/UnitsOfMeasureEndpoints.cs` | `api/v1/unitsOfMeasures` | Units Of Measures |
| `Supermarkets` | `Endpoints/SupermarketsEndpoints.cs` | `api/v1/supermarkets` | Supermarkets |
| `Categories` | `Endpoints/CategoriesEndpoints.cs` | `api/v1/categories` | Categories |
| `Auth` | `Endpoints/AuthEndpoints.cs` | `api/v1/auth` | Auth |
| `Admin` | `Endpoints/AdminEndpoints.cs` | `api/v1/admin/users` | Admin |
| `UserProfile` | `Endpoints/UserProfileEndpoints.cs` | `api/v1/users/me/profile` | UserProfile |
| `Users` | `Endpoints/UserPreferencesMapping.cs` | `api/v1/users/me` | Users |
| `NutritionalTarget` | `Endpoints/NutritionalTargetEndpoints.cs` | `api/v1/users/me/nutritional-target` | NutritionalTarget |
| `DailySimulations` | `Endpoints/DailySimulationEndpoints.cs` | `api/v1/daily-simulations` | DailySimulations |
| `Sections` | `Endpoints/DailySimulationSectionEndpoints.cs` | `api/v1/sections` | Sections |
| `Diary` | `Endpoints/DiaryEndpoints.cs` | `api/v1/diary` | Diary |
| `Measures` | `Endpoints/PortionMeasureEndpoints.cs` | `api/v1/foods/{id}/measures`, `api/v1/recipes/{id}/measures`, `api/v1/measures/{id}` | Measures |
| `FoodIssues` | `Endpoints/FoodIssuesEndpoints.cs` | `api/v1/food-issues` | FoodIssues |
| `Service` | `Endpoints/ServiceEndpoints.cs` | `api/v1/service` | Service |
| `DeviceTokens` | `Endpoints/DeviceTokenEndpoints.cs` | `api/v1/device-tokens` | DeviceTokens |
| `Sync` | `Endpoints/SyncEndpoints.cs` | `api/v1/sync` | Sync |
| `Vision` | `Endpoints/VisionProvidersMapping.cs` | `api/v1/vision` | Vision |
| `Status` | `Endpoints/HealthMapping.cs` | `api/v1/status` | Status |
| MCP (13 tool, vedi [endpoint-mcp.md](endpoint-mcp.md)) | `Mcp/NutrizioNinoTools.cs` | `/mcp` | — |

I tool MCP sono: `get_catalogs`, `find_similar_foods`, `get_food`, `preview_food`, `create_food`, `update_food`, `quick_add_brand`, `quick_add_supermarket`, `report_food_issue`, `list_food_issues`, `find_similar_recipes`, `get_recipe`, `create_recipe`.

## Dipendenze

### Progetti Interni
- `Dr.NutrizioNino.Models` — DTO condivisi tra API e frontend

### Pacchetti Esterni
| Pacchetto | Versione | Scopo |
|-----------|----------|-------|
| Asp.Versioning.Http | 10.2.3 | Versionamento API via URL segment |
| Asp.Versioning.Mvc.ApiExplorer | 10.2.1 | Esposizione delle versioni a OpenAPI |
| EfCore.SchemaCompare | 10.0.0 | Confronto modello EF ↔ schema database |
| Microsoft.AspNetCore.Authentication.JwtBearer | 11.0.0 | Validazione token JWT |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 11.0.0 | Utenti, ruoli e password hashing |
| Microsoft.AspNetCore.OpenApi | 11.0.0 | Generazione documento OpenAPI |
| Microsoft.EntityFrameworkCore.Design | 11.0.0 | Tooling design-time EF Core |
| Microsoft.EntityFrameworkCore.SqlServer | 11.0.0 | Provider SQL Server |
| Microsoft.VisualStudio.Azure.Containers.Tools.Targets | 1.23.0 | Supporto build container da Visual Studio |
| ModelContextProtocol.AspNetCore | 2.4.0 | Server MCP su HTTP stateless (`/mcp`) |
| Scalar.AspNetCore | 3.4.1 | UI interattiva di documentazione API |
| Serilog.AspNetCore | 11.0.0 | Logging strutturato |
| Serilog.Sinks.Console | 6.1.1 | Sink console |
| Serilog.Sinks.File | 7.0.0 | Sink file con rolling giornaliero |
| Tinyhelpers.AspNetCore | 4.2.19 | ProblemDetails di default, transformer OpenAPI |

## Database
| Connection String Key | Nome Database | Tipo | Server/Host | Username | Provider/ORM |
|-----------------------|---------------|------|-------------|----------|--------------|
| `ConnectionStrings:DrNutrizioNinoSql` | `DrNutrizioNino` | SQL Server 2025 | da `appsettings.local.json` o `.env` | da `appsettings.local.json` o `.env` | EF Core 11 |

> Il `DbContext` è registrato via `AddDbContextFactory<DrNutrizioNinoContext>` con `EnableRetryOnFailure` (6 tentativi, attesa massima 30 s, costanti in `Infrastructure/SqlResilience.cs`): le transazioni manuali stanno dentro la execution strategy. `EnableSensitiveDataLogging`, `EnableDetailedErrors` e il log SQL su console sono attivi solo in Development, perché stampano i valori dei parametri. Lo schema evolve con script SQL in `schema-migrations/` applicati con `sqlcmd`, non con migration EF (ultimi: `2026-12-06_recipe-cooked-weight`, `2026-12-10_portion-measures-diary-snapshot`, `2026-12-29_sciaudone-weight-nullable`, `2026-12-29_target-source-formula-version`, `2026-12-30_energy-cards`, `2026-12-30_target-history-fiber`). `Recipes.CookedWeightGrams` (nullable) conserva il peso cotto facoltativo delle ricette. Tabelle recenti: `FoodIssues`, `FoodDiaryEntries`, `DiaryEntryNutrients` (snapshot dei nutrienti di ogni voce), `PortionMeasures` (misure casalinghe), `DeviceTokens` e la vista `vw_DiaryDailyTotals`, che somma gli snapshot. `NutritionalTargets` è storicizzata per giorno (`ValidFrom`, unico su `UserId, ValidFrom`) e ha le fibre, `IdealWeightKg`, `Source` (`Manual`, `Card`, `Energy`), `SourceCardId` e `SourceEnergyCardId`; `EnergyCards` conserva le schede energetiche; `SciaudoneCards` ha `IdealWeightKg`, `WeightKg` facoltativo, `CarbsResidualG` e `FormulaVersion` (3 = calcolo sul peso ideale). `Foods`, `Recipes` e `FoodDiaryEntries` hanno `UpdatedAt` e `IsDeleted` (cancellazione logica con filtro globale EF): `SyncTimestampInterceptor` aggiorna `UpdatedAt` a ogni salvataggio, anche sul padre quando cambia una riga figlia.

## Servizi Esterni
| Tipo | Nome/Endpoint | Protocollo | Autenticazione | Scopo/Descrizione |
|------|---------------|------------|----------------|-------------------|
| LLM vision | Ollama — chiave `Vision:Ollama:Endpoint` | HTTP | nessuna | Estrazione nutrienti da immagine, modello locale |
| LLM vision | Anthropic Claude — chiave `Vision:Claude:ApiKey` | HTTPS | API key | Estrazione nutrienti da immagine |
| LLM vision | Azure OpenAI — chiavi `Vision:Azure:Endpoint`, `Vision:Azure:ApiKey`, `Vision:Azure:DeploymentName` | HTTPS | API key | Estrazione nutrienti da immagine |

## Client dell'API
| Client | Accesso | Note |
|--------|---------|------|
| Frontend `Dr.NutrizioNino.WebVue` | JWT Bearer | Backoffice e app web |
| App Android dr-photodrop | header `X-Service-Key`, policy `ServiceOnly` | Endpoint `api/v1/service/*`: elenchi di scelta e voci di diario |
| App Android Dr.NutrizioNino ([card](card-Dr.NutrizioNino.Android.md)) | header `X-Device-Key`, policy `DeviceOnly` | Endpoint `api/v1/sync/*`, in LAN sulla porta `5076`; il token si genera dalla pagina profilo (`api/v1/device-tokens`, JWT) |
| Claude Code (skill `dr-inbox-alimenti`, server MCP `nutrizionino`) | header `X-Api-Key`, policy `McpApiKey` | Endpoint `/mcp`, usato su `127.0.0.1:5070`; risponde anche sulla porta `5076` in LAN |

## Configurazione e Hosting
- **Entrypoint:** `src/Dr.NutrizioNino.Api/Program.cs`
- **Container:** `src/Dr.NutrizioNino.Api/Dockerfile` (immagine `mcr.microsoft.com/dotnet/aspnet:11.0`, porta 8080), servizio `api` di `docker-compose.yml`; nel container l'ambiente è `Production`
- **Porte pubblicate:** `127.0.0.1:5070` → `8080` (da questo PC, usata dal server MCP) e `5076` → `8080` in LAN per il telefono, con regola del firewall di Windows in ingresso TCP 5076 limitata al profilo Privato. La porta interna è la stessa: `/mcp` risponde anche sulla 5076, protetto dalla chiave `X-Api-Key` in HTTP (dedotto dalla configurazione, non provato a runtime)
- **Ambiente Test:** non pubblicato
- **Ambiente Produzione:** container Docker sul PC di sviluppo (rete `spectre-net`, accesso dal browser tramite il container `fe` di nginx); ambiente dedicato: Da verificare
- **URL Scalar (dev):** `http://localhost:5083/scalar` (profilo `http`), `https://localhost:7048` (profilo `https`)
- **MCP (Docker):** `http://localhost:5070/mcp`; la porta 5070 è pubblicata solo su `127.0.0.1`, ma `/mcp` risponde anche sulla 5076 in LAN
- **Configurazione:** `appsettings.json` (segnaposto), `appsettings.local.json` e variabili d'ambiente; segreti in `.env` per Docker (modello `.env.example`)

## Documentazione API
- **OpenAPI/Swagger:** Scalar (esposto solo in ambiente Development)
- **Versioning API:** `UrlSegmentApiVersionReader`, formato gruppo `'v'VVV`
- **Versioni Supportate:** v1

## Sicurezza e resilienza
- **Autenticazione utenti:** JWT Bearer HMAC-SHA256, chiave da `Jwt:Secret`, `ClockSkew` 5 minuti
- **Autenticazione MCP:** schema `McpApiKey`, header `X-Api-Key` confrontato a tempo costante con `Mcp:ApiKey`; vale solo per `/mcp`
- **Autenticazione dispositivi (app Android):** schema `DeviceKey`, header `X-Device-Key`; il token (256 bit casuali, Base64Url) è confrontato per hash SHA-256 con la tabella `DeviceTokens` (nel DB non c'è mai il token in chiaro); un token revocato o sconosciuto non autentica; il claim `NameIdentifier` è l'utente del token, mai un `userId` del body. Dettagli in [authentication.md](authentication.md)
- **Autenticazione di servizio:** schema `ServiceApiKey`, header `X-Service-Key`, chiave `Service:ApiKey` e utente `Service:OwnerId`; senza uno dei due gli endpoint `service/*` rispondono `401`
- **Autorizzazione:** policy `AdminOnly` (ruolo `Admin`), `McpApiKey`, `ServiceOnly`, `DeviceOnly`; ruoli seedati all'avvio. Le scritture dei cataloghi richiedono autenticazione
- **Validazione input:** validatori espliciti `IValidator<T>` in `Validators/` (diario e analisi del diario, misure, obiettivo nutrizionale, problemi, ricette, bozza alimento, estrazione Vision, confronto ricette, profilo, data di nascita, pesata rapida, ritmo della scheda energetica, filtri e pagina delle griglie, nome del dispositivo, query e batch di sincronizzazione)
- **CORS:** policy `permitGetPost`, origini da `AllowedOrigins`, credenziali ammesse
- **Rate limiting:** sliding window — `vision` 3 req/min, `aliases` 10 req/min, `food-search` 30 req/min, `mcp` 60 req/min; rifiuto con `429`. Gli endpoint `sync/*` non hanno un limite dedicato
- **Avvio degradato:** se il database non è raggiungibile l'API parte comunque; stato su `GET api/v1/status`, retry su `POST api/v1/status/retry-database`
- **Healthcheck container:** richiesta a `GET /api/v1/status` ogni 30 secondi; controlla solo il codice 200, quindi il container risulta sano anche a database giù

---
*Revisione v1.7 — 2026-12-30 15:42 — claude-sonnet-5-6 — tag v1.5.0, script e tabelle nuovi, obiettivo storicizzato, validatori, /mcp, healthcheck*
