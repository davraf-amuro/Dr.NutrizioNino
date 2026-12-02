# CI: nome job .NET 11, test senza DB, pulizia repository

Data: 2026-12-02
Stato: PROPOSTO — punto aperto, da eseguire su richiesta dell'utente
Branch: da decidere (proposto: plan/ci-net11-test)

## Obiettivo

Allineare il workflow CI a .NET 11 e far girare in CI i test che non richiedono SQL Server.

## Stato attuale

- `.github/workflows/ci.yml`: nome job già cambiato in "Backend (.NET 11)" nel working tree di `master`, **non committato** (l'utente ha scelto di non fare PR subito). SDK già `11.0.x`.
- In CI non gira nessun test: `Dr.NutrizioNino.Api.IntegrationTest` usa `WebApplicationFactory<Program>` con SQL Server.
- `tools/dr-mcp-dbschema` risulta repository annidato non tracciato e manca nel `.gitignore` (la regola `mcp-server-discovery` chiede di ignorarlo).

## Fasi

- [ ] 1. Branch dedicato da `master`, porta con sé la modifica a `ci.yml`
- [ ] 2. Individuare i test puri (senza DB): validatori (`*ValidatorTest`, `DiaryValidatorsTest`), `FoodDraftCalculatorTest`; marcarli con `[Trait("Category", "Unit")]` o filtrarli per nome
- [ ] 3. Step CI `dotnet test --filter Category=Unit --configuration Release --no-build` nel job Backend
- [ ] 4. Aggiungere `tools/dr-mcp-dbschema/` al `.gitignore`
- [ ] 5. Verifica: `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes`, `dotnet test --filter Category=Unit` in locale, controllo fine riga
- [ ] 6. Commit, push, PR verso `master`, check CI verdi

## Perimetro negativo

- Nessun SQL Server in CI (container di servizio): fuori scope, eventuale piano separato.
- Nessuna modifica ai job Frontend/CodeQL/submit-nuget.

## Criteri di verifica

- [ ] Job CI chiamato "Backend (.NET 11)"
- [ ] Test unitari eseguiti in CI e verdi, test con DB esclusi
- [ ] `tools/dr-mcp-dbschema` ignorato da git
