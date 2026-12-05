# Piano: retry sui guasti transitori di SQL Server (EF Core)
Data: 2026-12-05
Stato: COMPLETATO
Branch: claude/sql-retry-on-failure-b9bdbd (branch del worktree, indicato nel task)

## Obiettivo
Le finestre brevi di indisponibilità di SQL Server non devono far fallire le richieste.

## Scope
### File da modificare
- [x] `src/Dr.NutrizioNino.Api/Infrastructure/SqlResilience.cs` (nuovo) — costanti del retry
- [x] `src/Dr.NutrizioNino.Api/Program.cs` — `EnableRetryOnFailure`
- [x] `src/Dr.NutrizioNino.Api/Infrastructure/DrRepository.Food.cs` — 2 transazioni
- [x] `src/Dr.NutrizioNino.Api/Infrastructure/DrRepository.Recipe.cs` — 5 transazioni
- [x] `src/Dr.NutrizioNino.Api/Infrastructure/DrRepository.DailySimulation.cs` — 3 transazioni
- [x] `test/Dr.NutrizioNino.Api.IntegrationTest/SqlResilienceTest.cs` (nuovo) — strategia con retry attiva

### Perimetro negativo
- Non toccherò: cartella principale del repo, `DatabaseStartupService`, `DatabaseExceptionHandler`, frontend, schema del DB, `errorNumbersToAdd` (resta `null`)
- Niente push, niente PR

## Scelta sulle transazioni
- 9 metodi aprono una transazione attorno a **un solo** `SaveChangesAsync`: già atomico di suo. La transazione esplicita si **rimuove**; il retry di EF copre il `SaveChanges`.
- `UpdateRecipeAsync` ha due `SaveChangesAsync`: transazione dentro `CreateExecutionStrategy().ExecuteAsync(...)`. Ogni tentativo riparte pulito (`ChangeTracker.Clear()`, rilettura della ricetta, copie nuove di ingredienti e nutrienti), altrimenti il secondo tentativo perderebbe modifiche.

## Fasi

### Fase 1: costanti e configurazione
- **Stato**: [x]
- **File**: `SqlResilience.cs`, `Program.cs`
- **Verifica passo**: build verde

### Fase 2: transazioni nei repository
- **Stato**: [x]
- **Dipende da**: 1
- **File**: i 3 `DrRepository.*.cs`
- **Verifica passo**: unico `BeginTransactionAsync` rimasto in `UpdateRecipeAsync`

### Fase 3: test e verifiche
- **Stato**: [x]
- **Dipende da**: 2
- **Azione**: test sulla strategia; `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes` (Api e test); prova di `UpdateRecipeAsync` con guasto transitorio simulato su un DB temporaneo del SQL Server locale (creato e poi eliminato, script nello scratchpad, mai sul DB dell'app)
- **Verifica passo**: exit code 0

### Fase 4: commit locale
- **Stato**: [x]
- **Dipende da**: 3
- **Azione**: commit Conventional Commits sul branch del worktree

## Criteri di verifica finale
- [x] `RetriesOnFailure` vero sul DbContext registrato
- [x] Nessuna transazione utente fuori da una execution strategy
- [x] Build, test, format puliti
- [x] Un commit locale, nessun push

## Esito verifiche
- `dotnet build Dr.NutrizioNino.sln`: 0 errori
- `dotnet test`: 132/132 su un DB temporaneo con una riga di prova in `Brands` (poi eliminato), segreto JWT fittizio via variabili d'ambiente
- `dotnet format --verify-no-changes`: exit 0 su Api e test
- Guasto simulato in `UpdateRecipeAsync` (al commit e al primo INSERT): ritentato, dati finali corretti
- SQL irraggiungibile (porta chiusa): nessun retry; errore 1225 su Windows e 0 da container Linux, non classificati come transitori
- Verifica indipendente (dr-verify-plan, opus): file e direttive conformi, nessun file fuori scope
