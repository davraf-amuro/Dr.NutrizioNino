# Piano: release v1.4.0 (merge su master, documentazione, Docker, tag minor, push)
Data: 2026-12-29
Stato: COMPLETATO
Branch: master (richiesta utente: merge su main = `master`, poi branch distrutti)
Agenti paralleli: 2

## Obiettivo
Richiesta utente: «merge su main, distruggi il branch, /dr-professor aggiorna la documentazione, rilascio su docker, tag minor, push. usa sub agenti».

## Situazione (verificata)
- Branch corrente `plan/sciaudone-peso-ideale` = catena `plan/diario-come-simulazioni` (50ce0c0) → `plan/obiettivi-macro-profilo` (c9489da) → modifiche non committate (scheda sul peso ideale, tab di /profile, card «Oggi» tolta).
- `master` = `origin/master` = 6068dd2; ultimo tag `v1.3.0` → minor = **v1.4.0**. Le modifiche Android dopo v1.3.0 sono zero: nessun aggiornamento dell'APK.
- Altri branch locali: `plan/diario-analisi`, `plan/misure-ricette-diario` (già mergiati in master con le PR #7 e #6, presenti anche su origin), `plan/diario-come-simulazioni`, `plan/obiettivi-macro-profilo`.
- Restano fuori da ogni commit (preesistenti, non legati al rilascio): `.ai/dr-guidelines-packages.json` modificato, `.ai/plans/2026-12-10-import-crea/` non tracciato, submodule `tools/dr-mcp-dbschema`.

## Fasi

### Fase 1: Chiusura del branch di lavoro
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sessione
- **Azione**: cancello `src/Dr.NutrizioNino.WebVue/src/components/UserProfile/TodayMacrosPanel.vue` (non più usato, confermato dall'utente). Gate: `dotnet format Dr.NutrizioNino.sln --verify-no-changes`, `npm run lint`, `npm run type-check`, EOL dell'index. Commit `feat(profilo): scheda Sciaudone sul peso ideale e profilo in due tab` con i file dei piani `sciaudone-peso-ideale` e `release-v1.4.0`.
- **Verifica passo**: exit 0 citati; `git status` senza file del lavoro pendenti

### Fase 2: Merge su master
- **Stato**: [x]
- **Dipende da**: 1
- **Modello**: sessione
- **Azione**: `git switch master`, `git pull --ff-only`, `git merge --no-ff plan/sciaudone-peso-ideale` (porta 50ce0c0, c9489da e il commit della Fase 1)
- **Verifica passo**: merge senza conflitti; `git log master` contiene i 3 commit

### Fase 3: Documentazione — `/dr-professor` (sub-agente)
- **Stato**: [x]
- **Dipende da**: 2
- **Modello**: sessione — sub-agente che segue la skill `dr-professor`
- **Azione**: aggiorna `docs/` e README sullo stato di master da v1.3.0: diario (misure casalinghe, ricette, snapshot, dashboard e analisi, pagina come le simulazioni), obiettivi macro con barre, scheda Sciaudone sul peso ideale, /profile in due tab; «ultimo tag» → v1.4.0. Commit `docs: documentazione aggiornata per v1.4.0`.
- **Verifica passo**: verifica a freddo delle affermazioni nuove rispetto al codice (sub-agente opus)

### Fase 4: Rilascio Docker (in parallelo alla Fase 3)
- **Stato**: [x]
- **Dipende da**: 2
- **Modello**: — (comando in background)
- **Azione**: `docker compose up -d --build` da master. Le migration del 2026-12-29 sono già applicate al DB condiviso.
- **Verifica passo**: container `healthy`; `POST .../nutritional-target/from-card` senza token → 401; `nutrizionino.spectre.local/profile` → 200

### Fase 5: Gate, tag e push
- **Stato**: [x]
- **Dipende da**: 3, 4
- **Modello**: sessione
- **Azione**: gate su master (`dotnet build`, `dotnet test`, `dotnet format Dr.NutrizioNino.sln --verify-no-changes`, `npm run lint`, EOL); `git tag -a v1.4.0 -m "v1.4.0 - Diario con analisi e obiettivi macro, scheda Sciaudone sul peso ideale"`; `git push origin master v1.4.0`
- **Verifica passo**: exit 0 citati; tag su origin

### Fase 6: Distruzione dei branch
- **Stato**: [x]
- **Dipende da**: 5
- **Modello**: sessione
- **Azione**: `git branch -d` dei 5 branch `plan/*` (rifiuta se non mergiati); `git push origin --delete plan/diario-analisi plan/misure-ricette-diario`; piano → COMPLETATO, commit e push del piano
- **Verifica passo**: `git branch -a` → solo `master` e `origin/master`

## Fuori perimetro
- APK Android (nessuna modifica da v1.3.0), `tools/dr-mcp-dbschema`, `.ai/dr-guidelines-packages.json`, il piano `2026-12-10-import-crea`

## Criteri di verifica finale
- [x] master contiene il lavoro dei 3 piani ed è su origin
- [x] Documentazione aggiornata e committata (README, architettura, onboarding, card Api/WebVue, README WebVue; verifica a freddo opus: corrette le 2 divergenze reali)
- [x] Container Docker ricostruiti da master e sani (healthy, from-card 401, /profile 200)
- [x] Tag `v1.4.0` su origin (`git ls-remote --tags origin v1.4.0` → 9ddc897)
- [x] `git branch -a` → solo master (5 plan/* locali e 2 remoti cancellati)
