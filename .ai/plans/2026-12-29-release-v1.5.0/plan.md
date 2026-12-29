# Piano: release v1.5.0 (commit, merge su master, tag minor, Docker)
Data: 2026-12-29
Stato: COMPLETATO
Branch: restiling → master (richiesta utente: «va bene, merge tag minor, commit e portalo su doker»)

## Fasi
- [x] Gate: `npm run lint`, `npm run type-check`, `dotnet format Dr.NutrizioNino.sln --verify-no-changes`, fine riga dell'index
- [x] Commit su `restiling` di restyling, margini, documento, piani e brief
- [x] `git merge --no-ff restiling` su `master`
- [x] Tag annotato `v1.5.0`
- [x] `docker compose up -d --build` da `master`; esito nel messaggio all'utente

## Fuori perimetro
Push, cancellazione del branch, `.ai/dr-guidelines-packages.json`, `.ai/plans/2026-12-10-import-crea/`, `tools/dr-mcp-dbschema`.
