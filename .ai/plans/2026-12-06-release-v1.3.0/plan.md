# Piano: release v1.3.0 (APK, documentazione, tag minor)
Data: 2026-12-06
Stato: COMPLETATO (2026-12-06)
Branch: master (richiesta utente: niente altri branch)

## Obiettivo
Richiesta utente: "ricompila apk, commit, distruggi gli altri branch, lancia dr-professor per aggiornare tutta la documentazione, tag minor e commit".

## Situazione (verificata)
- Branch: solo `master` = `origin/master` (cb11f78); nessun worktree extra → nulla da distruggere (ricontrollo a fine lavoro)
- Ultimo tag `v1.2.1` (annotato) → minor = **`v1.3.0`**
- Android `versionName = "1.0.0"`, `versionCode = 1`; l'APK in `build/` non è versionato in git

## Fasi
### Fase 1: APK
- `app/build.gradle.kts`: `versionName = "1.3.0"`, `versionCode = 2` (allineato al tag; il telefono lo installa come aggiornamento)
- `gradlew clean assembleDebug testDebugUnitTest lint`
- Commit `chore(android): versione 1.3.0`
- **Stato**: [x] — gradlew clean assembleDebug testDebugUnitTest lint exit 0; APK versionCode 2 / versionName 1.3.0 (aapt2); commit ef54d03
### Fase 2: Documentazione — `/dr-professor`
- Aggiornamento di tutta la documentazione (`docs/`, README, guida Android, OpenAPI summary/description) sullo stato di master: peso cotto delle ricette, tool MCP ricette, import pizze, sync keyset, A9; "ultimo tag" → `v1.3.0`
- Commit `docs: documentazione aggiornata per v1.3.0`
- **Stato**: [x] — 8 documenti aggiornati da due agenti; verifica a freddo opus: nessuna divergenza reale (238 casi confermati da dotnet test)
### Fase 3: Tag e push
- Gate: `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes`, `npm run lint`, EOL index; `dotnet build`/`dotnet test`
- `git tag -a v1.3.0 -m "v1.3.0 - Peso cotto ricette, tool MCP ricette, sync keyset e app Android"`; `git push origin master v1.3.0`
- Ricontrollo branch: solo `master`; eventuali altri → `git branch -d` (rifiuta se non mergiati)
- Piano → COMPLETATO, commit e push
- **Stato**: [x] — build/test 238/238/format/lint exit 0, EOL pulito; tag v1.3.0 e push; solo master

## Fuori perimetro
- `tools/dr-mcp-dbschema`, container Docker, rinomina del file APK

## Criteri di verifica finale
- [x] gradle exit 0, APK con versionName 1.3.0
- [x] Documentazione aggiornata e committata
- [x] Tag `v1.3.0` su origin
- [x] `git branch -a` → solo master
