# Piano: portare tutti i branch su master senza perdere modifiche
Data: 2026-12-06
Stato: COMPLETATO (2026-12-06)
Branch: master (consolidamento diretto; nessun branch nuovo)

## Obiettivo
Richiesta utente: "porta tutti i branch su master controllando di non perdere o sovrascrivere modifiche".

## Situazione verificata (git fetch --prune, 2026-12-06)
| Branch | Stato rispetto a master locale (5956573) |
|---|---|
| `master` | 1 commit avanti a `origin/master` (5956573, doc consolidamento) |
| `plan/import-pizze` (ee58842) | 7 commit; tutti contenuti in `plan/peso-cotto-ricette` |
| `plan/peso-cotto-ricette` (d16b329) | 8 commit = import-pizze + peso cotto; discende da master → fast-forward |
| `plan/audit-fix-sync` (8aa69d2, PR #5) | 6 commit; 5 già in peso-cotto, manca solo 8aa69d2 (A9 Android, 7 file, nessun file in comune con peso-cotto) |

- Prova `git merge-tree --write-tree plan/peso-cotto-ricette plan/audit-fix-sync` → exit 0, nessun conflitto
- Working tree pulito (solo `tools/dr-mcp-dbschema`, fuori perimetro, non toccato); nessuno stash
- Worktree `E:\Davide\Progetti\Dr.NutrizioNino-wt-apk` (detached su 8aa69d2) pulito: residuo del rebuild APK interrotto

## Fasi
### Fase 1: Merge locale
- `git checkout master`; `git merge --ff-only plan/peso-cotto-ricette`; `git merge --no-ff plan/audit-fix-sync`
- Controllo: `git branch --no-merged master` vuoto
- **Stato**: [x] — ff exit 0, merge exit 0, --no-merged vuoto
### Fase 2: Verifica sul risultato
- `dotnet build` + `dotnet test`; `gradlew assembleDebug testDebugUnitTest lint`
- Gate di push: `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes`, `npm run lint`, controllo EOL dell'index
- **Stato**: [x] — dotnet build exit 0, dotnet test 238/238 exit 0, gradlew assembleDebug testDebugUnitTest lint exit 0, dotnet format exit 0, npm run lint exit 0, EOL index pulito
### Fase 3: Push e chiusura
- `git push origin master` (PR #5 risulta merged da GitHub perché il suo head entra in master)
- Cancellazione branch: locali `plan/audit-fix-sync`, `plan/import-pizze`, `plan/peso-cotto-ricette` (`git branch -d`, rifiuta se non mergiati); remoto `origin/plan/audit-fix-sync`
- Rimozione worktree `wt-apk` (`rd /s /q` + `git worktree prune`)
- Piano audit-fix-sync: fase 6 `[x]`; restano aperti la prova A9 dal telefono e l'eccezione di logging → stato non COMPLETATO finché l'utente non conferma
- **Stato**: [x] — push c06f76c..c4228a0 exit 0, PR #5 MERGED, 3 branch locali e 1 remoto cancellati, worktree rimosso

## Fuori perimetro
- `tools/dr-mcp-dbschema`, container Docker (nessun rebuild), rinomina APK

## Criteri di verifica finale
- [x] `git branch -a` → solo `master` e `origin/master`
- [x] `git log origin/master` contiene d16b329, ee58842, 8aa69d2
- [x] Build/test/lint exit 0 citati
- [x] PR #5 MERGED
