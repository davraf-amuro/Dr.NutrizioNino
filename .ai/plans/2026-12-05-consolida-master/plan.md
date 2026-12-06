# Piano: portare tutto il lavoro su master ed eliminare gli altri branch
Data: 2026-12-05
Stato: COMPLETATO
Branch: plan/app-android (branch di integrazione, poi PR verso master)

## Obiettivo
Richiesta utente: "porta tutto sul branch principale e distruggi tutti gli altri branch".

## Situazione
| Branch | Commit non in master | Contenuto |
|---|---|---|
| `plan/app-android` (corrente) | 1 (`7ebbbfd`) + modifiche non committate | app Android, sync, token dispositivo, orari sezioni, porta 5076 |
| `plan/skill-nutrition-coach` | 1 (`74015e7`) | skill nutrizionista (coach) |
| `claude/sql-retry-on-failure-b9bdbd` (worktree `.claude/worktrees/...`) | 1 (`29fdb40`) | retry SQL Server, piano COMPLETATO; tocca `Program.cs`, `DrRepository.Food/Recipe/DailySimulation.cs` → conflitti probabili |
| remoti | solo `origin/master` | — |

## Scope
- Commit delle modifiche non committate su `plan/app-android` (escluso `tools/dr-mcp-dbschema`, binario locale)
- Merge in `plan/app-android` di `plan/skill-nutrition-coach` e `claude/sql-retry-on-failure-b9bdbd`, con risoluzione dei conflitti mantenendo entrambi i comportamenti (soft delete/sync + retry e transazioni nella execution strategy)
- Build + test API, lint/build Vue
- Gate di push: `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes`, `npm run lint`, controlli EOL
- Push di `plan/app-android`, PR verso `master`, merge della PR
- Eliminazione: worktree `sql-retry`, branch locali `plan/app-android`, `plan/skill-nutrition-coach`, `claude/sql-retry-on-failure-b9bdbd`, branch remoto `plan/app-android`; `master` locale aggiornato
- Piano `2026-12-04-app-android`: resta IN CORSO (fase 7 docs aperta)

### Perimetro negativo
Non tocco: `master` direttamente (solo via PR), altri repository, container, DB. Niente `--no-verify`, niente force push.

## Fasi
### Fase 1: Commit del lavoro corrente
- **Stato**: [x]
### Fase 2: Merge dei due branch con risoluzione conflitti
- **Stato**: [x]
- **Verifica**: `dotnet build` + `dotnet test` exit 0; `npm run build` exit 0
### Fase 3: Gate e push, PR, merge su master
- **Stato**: [x]
- **Verifica**: comandi del gate con exit 0 citati; PR mergiata; `origin/master` contiene i 3 commit
### Fase 4: Eliminazione branch e worktree
- **Stato**: [x]
- **Verifica**: `git branch -a` → solo `master` e `origin/master`; `git worktree list` → solo la radice

## Criteri di verifica finale
- [x] `git rev-list --count master..<ogni ex-branch>` = 0 prima dell'eliminazione
- [x] Test verdi dopo il merge
- [x] Solo `master` rimasto, locale e remoto

## Esito (2026-12-05)
- Commit `1372951` (lavoro corrente), merge di `plan/skill-nutrition-coach` (`30ee2ee`) e `claude/sql-retry-on-failure-b9bdbd` (`34691ea`); conflitti in `Program.cs` (retry + interceptor insieme), `DrRepository.Food.cs` e `DrRepository.Recipe.cs` (tenuta la cancellazione logica, già compatibile col retry: un solo SaveChanges)
- `dotnet build` exit 0; `dotnet test` 184/184; `dotnet format ... --verify-no-changes` exit 0; `npm run lint` exit 0; EOL pulito
- PR #4 con CI verde (7 controlli), merge `c06f76c`
- Branch eliminati: locali `plan/app-android`, `plan/skill-nutrition-coach`, `claude/sql-retry-on-failure-b9bdbd`; remoto `plan/app-android`. `git branch -a` → solo `master`/`origin/master`
- Worktree tolto da git (`git worktree list` → solo la radice); la cartella vuota `.claude/worktrees/sql-retry-on-failure-b9bdbd` resta su disco, bloccata da un altro processo: da cancellare a mano