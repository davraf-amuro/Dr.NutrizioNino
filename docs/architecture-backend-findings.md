# Backend Architecture Findings

> **Documento storico**: analisi dell'aprile 2026 con verifica al 2026-12-02 (e note puntuali successive). Non descrive lo stato attuale: vedi [architettura.md](architettura.md).

## Executive Summary

Il backend adotta Minimal API con separazione `Endpoints → Services → Repository → DbContext`.

I problemi principali di versioning, CRUD incompleto e metadata OpenAPI sono stati risolti nelle prime revisioni (2026-03-02 / 2026-03-26).

Feature aggiunte (2026-04-03): dominio Categorie con relazione M:N `FoodCategory`, gestione utenti admin completa (CRUD + cambio ruolo), autenticazione migrata da cookie httpOnly a localStorage + header Bearer.

Feature aggiunte (2026-04-04): gestione errori DB con 503, rimozione colonna `Calorie` da `Foods` e `Dishes` (ora calcolata nelle view da nutriente "Energia"), FK pre-check DELETE esteso a Categories/Brands/Supermarkets, fix `Foods.BrandId` nullable.

Feature aggiunte (2026-04-06): fix bug concorrenza DbContext in AdminUserService, reorder nutrienti via endpoint dedicato, ordinamento alfabetico dashboard alimenti, nuovo DTO `NutrientReorderItem`.

Rimangono aperti: uniformità `CancellationToken`, logging con redaction, integration test, baseline metriche.

---

## Mappa architettura corrente

| Livello | File/Cartella |
|---------|---------------|
| Entry point | `src/Dr.NutrizioNino.Api/Program.cs` |
| Route handlers | `src/Dr.NutrizioNino.Api/Endopints/` — Foods, Nutrients, Brands, Units, Dishes, Supermarkets, Categories, Auth, Admin, UserProfile |
| Business logic | `src/Dr.NutrizioNino.Api/Services/` — BrandService, CategoryService, DishService, FoodService, NutrientService, SupermarketService, UnitsOfMeasureService, AuthService, AdminUserService |
| Data access | `src/Dr.NutrizioNino.Api/Infrastructure/DrRepository*.cs` — partial class per dominio |
| EF Core context | `src/Dr.NutrizioNino.Api/Infrastructure/DrNutrizioNinoContext.cs` + partial per Dish, Supermarket, Category |
| Configurazioni EF | `src/Dr.NutrizioNino.Api/Infrastructure/Models/Configurations/` |
| Middleware | `Middleware/HttpContextLogger.cs`, `Middleware/ValidatorMiddleware.cs` |
| OpenAPI | `src/Dr.NutrizioNino.Api/Transformers/` |
| DTO condivisi | `src/Dr.NutrizioNino.Models/Dto/` — progetto separato |
| Test backend | `test/Dr.NutrizioNino.Api.IntegrationTest/` |
| Migrazioni SQL | `schema-migrations/` — file `.sql` con script UP e commenti DOWN |

---

## Stato dei rischi

| ID | Area | Evidenza | Impatto | Stato |
|----|------|----------|---------|-------|
| B01 | API versioning | Route group `api/v{version:apiVersion}/...` su tutti gli endpoint | Alto | ✅ Risolto |
| B02 | Sicurezza request | `ValidatorMiddleware` controlla `/api` — allineato al prefisso reale | Alto | ✅ Risolto |
| B03 | CORS | Policy include `PUT`, `DELETE`. Non richiede più `AllowCredentials` (JWT via header) | Alto | ✅ Risolto |
| B04 | Integrità funzionale | CRUD completo per tutti i domini. Validazione duplicati e FK protection | Alto | ✅ Risolto |
| B05 | Async/EF consistency | Alcuni metodi repository mancano di `CancellationToken` | Medio | ⚠️ Parziale |
| B06 | Logging sensibilità | Header filtrati. `EnableSensitiveDataLogging` ancora attivo in dev | Medio | ⚠️ Parziale |
| B08 | Test coverage | Integration test presenti ma con copertura minima | Alto | ⚠️ Aperto |
| B09 | Metriche baseline | Nessuna misura P95/query-per-request | Medio | ⚠️ Aperto |

---

## Funzionalità aggiunte

### Sessioni 2026-03-25 / 2026-03-26

| ID | Area | Descrizione |
|----|------|-------------|
| B11 | Dominio Piatti | `DishEndpoints`, `DishService`, `DrRepository.Dish`. Calcolo nutrienti proporzionale a 100g. Tabella `DishIngredients` come distinta base storica |
| B13 | Separazione Dishes | Tabella `Dishes` separata da `Foods`. Flag `IsDish` rimosso. View `Foods_Dashboard` aggiornata |
| B14 | Dettaglio piatto | `GET /api/v1/dishes/{id}` → `DishDetailDto` con ingredienti e nutrienti |
| B15 | Dominio Supermercati | Tabella `Supermarkets` + join `FoodSupermarket` (M:N). CRUD con 409 su nome duplicato. 9 catene italiane in seed |

### Sessione 2026-04-06

| ID | Area | Descrizione |
|----|------|-------------|
| B28 | Fix DbContext threading | `AdminUserService.GetUsersAsync`: rimosso `Task.WhenAll(adminsTask, usersTask)`. Le due chiamate a `UserManager.GetUsersInRoleAsync` ora sono await sequenziali — `UserManager` usa lo stesso `DbContext` Scoped e non supporta operazioni concorrenti |
| B29 | Reorder nutrienti | Nuovo endpoint `PUT /api/v1/nutrients/reorder` (AdminOnly). Accetta `IList<NutrientReorderItem>`. `DrRepository.Nutrients`: `GetMaxNutrientPositionOrderAsync` + `ReorderNutrientsAsync` (update batch). Nuovo DTO `NutrientReorderItem(Guid Id, int PositionOrder)` in `Dr.NutrizioNino.Models.Dto` |
| B30 | Nuovo nutriente in ultima posizione | `NutrientService.CreateNutrientAsync`: recupera `MAX(PositionOrder)` dal repository prima della creazione e assegna `PositionOrder = max + 1` automaticamente, ignorando il valore passato dal client |
| B31 | Ordinamento dashboard alimenti | `DrRepository.Food.GetFoodsDashboardAsync`: aggiunto `.OrderBy(f => f.Name)` alla query — l'ordinamento avviene a livello SQL |

### Sessione 2026-04-04

| ID | Area | Descrizione |
|----|------|-------------|
| B23 | Gestione errori DB | `DatabaseExceptionHandler` (IExceptionHandler): intercetta `SqlException` e `InvalidOperationException` con messaggi SQL-correlati, restituisce 503 `"Base Dati non pronta"` invece di 500 |
| B24 | Schema Foods | Colonna `Calorie` rimossa dalla tabella `Foods`. View `Foods_Dashboard` aggiornata: calcola `Calorie` via subquery su `Foods_Nutrients JOIN Nutrients WHERE Name = 'Energia'`. Entità, DTO e repository aggiornati |
| B25 | Schema Dishes | Colonna `Calorie` rimossa dalla tabella `Dishes`. View `Dishes_Dashboard` aggiornata con lo stesso pattern. `DishDetailDto`, `DishService`, `DrRepository.Dish` aggiornati |
| B26 | FK protection DELETE | Pre-check DELETE esteso a Categories, Brands e Supermarkets (pattern già in uso per Nutrients e Units): ritorna 409 Conflict se il record è referenziato da Foods |
| B27 | BrandId nullable | `Foods.BrandId` era `NOT NULL` nel DB ma `Guid?` nell'entità. Allineato con `ALTER TABLE Foods ALTER COLUMN BrandId uniqueidentifier NULL` |

### Sessione 2026-04-03

| ID | Area | Descrizione |
|----|------|-------------|
| B19 | Autenticazione → localStorage | Login restituisce `{ token, userName, role }`. Il token è gestito dal frontend via localStorage + header `Authorization: Bearer`. Rimossa gestione cookie server-side |
| B20 | Dominio Categorie | Entità `Category`, join `FoodCategory` (M:N analoga a Supermarkets). `CategoryService`, `CategoriesEndpoints` CRUD + `is-in-use`. `FoodInfo` esteso con `CategoryIds`. Migration `2026-04-03_categories.sql` |
| B21 | Admin utenti CRUD | `AdminEndpoints`: GET lista, GET per id, POST crea, PUT aggiorna (username/email/data nascita), DELETE, PATCH cambio ruolo. Tutti protetti da `AdminOnly`. `AdminUserService` con Identity `UserManager` |
| B22 | Nutrienti migliorati | `CreateNutrientDto` esteso con `DefaultUnitOfMeasureId`, `PositionOrder`, `DefaultQuantity`. `ModelsFactory.CreateNutrient` li applica |

---

## Bug corretti

| ID | Area | Fix |
|----|------|-----|
| B10 | Precisione DB | `Foods_Nutrients.Quantity`: `numeric(4,2)` → `numeric(6,2)` |
| B17 | FoodNutrient tracking | `contributions` dict re-keyed da `(NutrientId, UomId)` a `NutrientId` |
| B18 | BrandId NOT NULL su Dish | Risolto separando `Dishes` in tabella propria |
| B28 | DbContext concurrency in AdminUserService | `Task.WhenAll` su `GetUsersInRoleAsync` causava `InvalidOperationException`. Fix: await sequenziale |

---

## Anti-pattern risolti

| Anti-pattern | Risolto con |
|--------------|-------------|
| Route non versionate | Route group `api/v{version:apiVersion}/...` su tutti i domini |
| CRUD repository incompleto | Tutti i metodi CRUD implementati |
| Metadata OpenAPI mancante | `Produces`, `WithName`, `WithSummary` uniformi |
| Nessuna validazione duplicati | Check nome/abbreviazione su create/update per tutti i domini |
| Delete senza FK protection | 409 Conflict se record in uso (tutti i domini: Nutrients, UdM, Supermarkets, Categories, Brands) |
| God Table (`IsDish` flag su Foods) | Tabella `Dishes` separata |
| Header autenticazione loggati | `HttpContextLogger` filtra `authorization`, `cookie`, `set-cookie` |

## Anti-pattern ancora presenti

- Metodi `async` repository senza `CancellationToken`.
- `EnableSensitiveDataLogging` attivo in `Program.cs` (dev).
- Test di integrazione con copertura insufficiente.

---

## Verifica sul codice attuale (2026-12-02)

Il documento sopra è un'analisi storica ferma al 2026-04-06 e viene conservato com'è. Questa sezione confronta ogni rilievo con il codice di `src/Dr.NutrizioNino.Api` alla data indicata. Legenda: **Risolto**, **Ancora aperto**, **Non più applicabile**, **Da verificare** (non dimostrabile dal solo codice).

### Cambiamenti di contesto che rendono datati i riferimenti

- Il dominio **Piatti (Dish)** è stato rinominato **Ricette (Recipe)** (migration `schema-migrations/2026-08-15_dish-to-recipe-rename.sql`): oggi esistono `RecipeEndpoints`, `RecipeService`, `DrRepository.Recipe`, route `api/v1/recipes`. I riferimenti a `Dishes`, `DishService`, `DishEndpoints` vanno letti con questo nome.
- La struttura è ora `src/` (Api, Models, WebVue) e `test/`. Il percorso `Endopints/` citato nella mappa è un refuso storico: la cartella reale è `Endpoints/`.
- Nuovi elementi non presenti nell'analisi: gruppi `Diary`, `FoodIssues`, `Service` (dr-photodrop), `FoodVision`, `NutritionalTarget`, sezioni delle simulazioni, scheda Sciaudone, server MCP (`Mcp/`), autenticazione a chiave per MCP e servizio (`ServiceAuth/`), validatori `IValidator<T>` (`Validators/`), tabelle `FoodIssues` e `FoodDiaryEntries` (migration `2026-12-01_food-issues-and-diary.sql`).
- Le migration SQL stanno in `schema-migrations/` (43 file); `docs/migrations/` contiene solo due script storici.

### Stato dei rischi

| ID | Rilievo originale | Stato al 2026-12-02 | Evidenza nel codice |
|----|-------------------|---------------------|---------------------|
| B01 | Versioning API | Risolto | Tutti i gruppi usano `api/v{version:apiVersion}/...` con `ApiVersionSet` in `Program.cs` |
| B02 | `ValidatorMiddleware` allineato a `/api` | Non più applicabile | `Middleware/` contiene solo `DatabaseExceptionHandler` e `HttpContextLogger`: il middleware non esiste più. La validazione degli input passa da `IValidator<T>` negli handler (profilo, diario, ricette, segnalazioni, bozze alimento) |
| B03 | CORS con `PUT`/`DELETE`, senza `AllowCredentials` | Parzialmente difforme | I metodi consentiti sono `GET`, `POST`, `PUT`, `PATCH`, `DELETE`, `OPTIONS`, ma la policy chiama ancora `.AllowCredentials()` (origini da `AllowedOrigins`). Il rilievo "non richiede più AllowCredentials" non è più vero: serve verificare se è necessario con il JWT in header |
| B04 | CRUD completo, duplicati, FK protection | Risolto | Controlli di duplicato e `409` in uso presenti per marche, supermercati, categorie, nutrienti, unità. Per le unità non esiste `is-in-use` dedicato |
| B05 | `CancellationToken` mancante nei repository | Risolto | In `Infrastructure/DrRepository*.cs` tutti i 111 metodi `public ... Async` rilevati accettano `CancellationToken` (verifica a scansione del sorgente). Nei servizi applicativi non verificato metodo per metodo |
| B06 | `EnableSensitiveDataLogging` | Parzialmente risolto | In `Program.cs` è attivo solo con `IsDevelopment()`. Resta una chiamata in `DrNutrizioNinoContext.OnConfiguring`, eseguita solo se il contesto non è configurato e c'è un `ILoggerFactory`: se si possa raggiungere in produzione è **Da verificare**. `HttpContextLogger` filtra gli header `authorization`, `cookie`, `set-cookie`, `internal-authorization`. **Aggiornamento 2026-12-30: chiuso**, `OnConfiguring` imposta solo il logger factory. |
| B08 | Copertura integration test minima | Ancora aperto (migliorato) | Il progetto `test/Dr.NutrizioNino.Api.IntegrationTest` ha 7 file di test: autorizzazione delle scritture sui cataloghi (`401`), servizio e diario, validatori (diario, segnalazioni, ricette), calcolo bozza alimento. Mancano ancora i casi `404` e `409` per gli endpoint CRUD, `Auth`, `Admin` e le scritture di `Brands` |
| B09 | Baseline metriche P95 | Ancora aperto | Nessuna misura o strumentazione trovata nel codice o nei documenti oltre al presente rilievo |

### Funzionalità e correzioni elencate (B10-B31)

| ID | Stato | Nota |
|----|-------|------|
| B10 (precisione `Foods_Nutrients.Quantity`) | Da verificare | È una modifica di schema: non dimostrabile dal codice C#. Controllare `schema-migrations/` |
| B11, B13, B14, B18 (Piatti) | Risolto, rinominato | Oggi `Recipe` (vedi sopra) |
| B15 (Supermercati) | Risolto | CRUD con `409` su nome duplicato; dal 2026-12-01 anche vincolo `UNIQUE` e collation `CI_AI` sul nome. "9 catene in seed": **Da verificare** |
| B17 (`contributions` per `NutrientId`) | Da verificare | Dettaglio interno del calcolo, non ricontrollato |
| B19 (login con localStorage) | Risolto | `LoginResponse { token, userName, role }`, token Bearer. Il token dura 8 ore |
| B20 (Categorie) | Risolto | `CategoriesEndpoints` con `is-in-use` |
| B21 (Admin CRUD) | Risolto | `AdminEndpoints` protetto da `AdminOnly`. Restano non protetti l'auto-declassamento e l'eliminazione dell'ultimo admin (vedi `endpoint-admin.md`) |
| B22 (nutrienti con unità, ordine, quantità) | Risolto | `CreateNutrientDto` con `DefaultUnitOfMeasureId`, `PositionOrder`, `DefaultQuantity` |
| B23 (503 su errore DB) | Risolto | `DatabaseExceptionHandler` registrato in `Program.cs`. Inoltre `/api/v1/status` e `retry-database` per l'avvio resiliente |
| B24, B25 (colonna `Calorie` rimossa da tabelle, calcolata nelle view) | Risolto per i DTO, schema Da verificare | Le liste dashboard espongono ancora `Calorie` (`FoodEndpoints`, `RecipeEndpoints`), calcolata dalle view |
| B26 (FK pre-check su DELETE) | Risolto | Presente per marche, supermercati, categorie, nutrienti, unità |
| B27 (`Foods.BrandId` nullable) | Da verificare | Modifica di schema |
| B28 (concorrenza `DbContext` in `AdminUserService`) | Risolto | `GetUsersAsync` usa `await` sequenziali |
| B29, B30 (reorder e nuovo nutriente in coda) | Risolto | `PUT /nutrients/reorder` (AdminOnly), `MAX(PositionOrder) + 1` alla creazione |
| B31 (ordinamento dashboard) | Risolto | `OrderBy(f => f.Name)` in `DrRepository.Food` |

### Anti-pattern ancora presenti: stato

| Voce originale | Stato |
|----------------|-------|
| Metodi `async` repository senza `CancellationToken` | Risolto nel repository (vedi B05) |
| `EnableSensitiveDataLogging` in `Program.cs` | Risolto in `Program.cs` (solo sviluppo); fallback in `OnConfiguring` da verificare (vedi B06). **Aggiornamento 2026-12-30: chiuso**, `OnConfiguring` imposta solo il logger factory. |
| Test di integrazione con copertura insufficiente | Ancora aperto, in miglioramento (vedi B08) |

### Rilievi nuovi emersi dal confronto

- `AllowCredentials()` ancora attivo nel CORS (vedi B03).
- Le scritture dei cataloghi (marche, supermercati, categorie, nutrienti, unità) richiedono ora un JWT (`401` anonimo, coperto da `CatalogWriteAuthorizationTest`, tranne le marche).
- Endpoint di stato anonimi che espongono il messaggio d'errore del database (`lastError`): vedi `endpoint-status.md`.
- Cambio ruolo e creazione utente non sono atomici (vedi `endpoint-admin.md`).

---
*Revisione v1.2 — 2026-12-30 15:42 — claude-sonnet-5-6 — avviso di documento storico, B06 chiuso*
