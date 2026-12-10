# CI: nome job .NET 11, test senza DB, pulizia repository

Data: 2026-12-02
Stato: COMPLETATO (2026-12-10)
Branch: master (scelta dell'utente, 2026-12-10)

## Obiettivo

Allineare il workflow CI a .NET 11 e far girare in CI i test che non richiedono SQL Server.

## Stato attuale

- `.github/workflows/ci.yml`: nome job già cambiato in "Backend (.NET 11)" nel working tree di `master`, **non committato** (l'utente ha scelto di non fare PR subito). SDK già `11.0.x`.
- In CI non gira nessun test: `Dr.NutrizioNino.Api.IntegrationTest` usa `WebApplicationFactory<Program>` con SQL Server.
- `tools/dr-mcp-dbschema` risulta repository annidato non tracciato e manca nel `.gitignore` (la regola `mcp-server-discovery` chiede di ignorarlo).

## Fasi

- [x] 1. Branch: nessuno, si lavora su master (scelta dell'utente); nome job "Backend (.NET 11)" già in master
- [x] 2. Individuare i test puri (senza DB): validatori (`*ValidatorTest`, `DiaryValidatorsTest`), `FoodDraftCalculatorTest`; marcarli con `[Trait("Category", "Unit")]` o filtrarli per nome
- [x] 3. Step CI `dotnet test --filter Category=Unit --configuration Release --no-build` nel job Backend
- [x] 4. ~~Aggiungere `tools/dr-mcp-dbschema/` al `.gitignore`~~ — ⚠️ Divergenza: è un submodule voluto (`.gitmodules`, commit 17fb7e8 → v0.5.0), già tracciato; ignorarlo non ha senso. Nessuna modifica
- [x] 5. Verifica: `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes`, `dotnet test --filter Category=Unit` in locale, controllo fine riga
- [x] 6. Commit e push su `master`, check CI verdi — commit 7a99471, run CI 48634295259 success

## Note di esecuzione (2026-12-10)
- `[Trait("Category", "Unit")]` su 11 classi senza DB: CreateRecipeDtoValidatorTest, DiaryValidatorsTest, FoodDraftCalculatorTest, McpCreateRecipeValidatorTest, ReportFoodIssueValidatorTest, SectionClockTest, SyncValidatorsTest, UpdateRecipeValidatorTest, SyncKeysetTest, SyncServerTimeTest, ExtractNutrientsValidatorTest (nuovo).
- Step CI `Test (unit, senza DB)` dopo la build Release.
- Locale: `dotnet test ... --configuration Release --no-build --filter Category=Unit` → 0 (157/157); `dotnet format Dr.NutrizioNino.sln --verify-no-changes` → 0.
- Verifica isolata (opus, 2026-12-10): le 11 classi `Category=Unit` non usano DB né `WebApplicationFactory`, nessun fixture di assembly; step CI dopo la build Release con `--no-build`, filtro corretto. Rieseguito: `dotnet build Dr.NutrizioNino.sln --configuration Release` → 0; `dotnet test test/Dr.NutrizioNino.Api.IntegrationTest --configuration Release --no-build --filter Category=Unit` → 0 (157/157). Restano aperti fase 6 e criterio "test in CI verdi" (dopo la push).

## Perimetro negativo

- Nessun SQL Server in CI (container di servizio): fuori scope, eventuale piano separato.
- Nessuna modifica ai job Frontend/CodeQL/submit-nuget.

## Criteri di verifica

- [x] Job CI chiamato "Backend (.NET 11)"
- [x] Test unitari eseguiti in CI e verdi, test con DB esclusi — step "Test (unit, senza DB)": 157/157
- [x] ~~`tools/dr-mcp-dbschema` ignorato da git~~ — non applicabile: submodule voluto
