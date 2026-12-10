# Piano: pulizia di master (piano pizze, hook nutrizionista, worktree)
Data: 2026-12-10
Stato: COMPLETATO (2026-12-10)
Branch: `master` diretto (solo file di piano e configurazione Claude, nessun codice applicativo)

## Scope
- [x] Commit di `.ai/plans/2026-12-08-pizze-impasto-220/` (piano COMPLETATO, script SQL senza credenziali, `prima.json`)
- [x] Commit di `.claude/hooks/nutrizionista-reminder.js` e `.claude/settings.json` (hook UserPromptSubmit)
- [x] Push su `origin/master` (exit 0, a414269)
- [x] Rimozione del worktree `.claude/worktrees/sql-retry-on-failure-b9bdbd` (nessuna modifica) e del branch `plan/sql-retry-errori-connessione` (0 commit avanti a master)

### Perimetro negativo
- Non toccherò: codice applicativo, `tools/dr-mcp-dbschema` (punto 6), altri piani.

## Gate
- [x] `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes` → exit 0 (eseguito)
- [x] Fine riga: index e working tree puliti (grep exit 1, nessuna riga)

## Criteri di verifica finale
- [x] `master` = `origin/master`, working tree pulito (salvo `tools/dr-mcp-dbschema`, ignorato nel punto 6)
- [x] `git worktree list` → solo la radice; `git branch` → solo `master`
