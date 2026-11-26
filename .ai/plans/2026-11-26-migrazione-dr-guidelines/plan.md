# Migrazione davraf-guidelines → dr-guidelines

Stato: COMPLETATO
Branch: plan/migrazione-dr-guidelines
Data: 2026-11-26

## Obiettivo
Rimuovere il submodule `davraf-guidelines` e tutti gli artefatti che ha copiato nel progetto
(skill, istruzioni, prompt, sezione CLAUDE.md, AGENTS.md), sostituendoli con la suite `dr-*`
installata dall'installer ufficiale: core `dr-guidelines` + `dr-minimalapi` (porta `dr-dotnet-backend`),
`dr-efdb`, `dr-fe`.

## Scope
Da rimuovere:
- Submodule `davraf-guidelines` (`.gitmodules`, cartella, `.git/modules/davraf-guidelines`)
- `.claude/skills/`: CreateLaunchProfiles, audit-api, audit-fe, eseguilo, get-latest, handoff,
  professor, promote-to, snapshot, tattico, tech, warroom (nessuna personalizzazione: verificato con diff)
- `.agents/` (non tracciata) e `AGENTS.md`
- `.github/instructions/*` (19 file) e `.github/prompts/*` (7 file), identici al submodule
- `.github/copilot-instructions.md` e `CLAUDE.md` (interamente blocco davraf) → ricreati dall'installer
- Permesso `setup.ps1 -Update` in `.claude/settings.json`

Da aggiornare dopo l'installazione:
- `Dr.NutrizioNino.sln`: solution item che punta a `davraf-guidelines\...`
- `docs/onboarding.md`: riferimenti a submodule e `/get-latest`

## Perimetro negativo (NON si tocca)
- `.claude/skills/nutrizionista` (skill di progetto)
- `.github/workflows/ci.yml` (versione del progetto, diversa dall'originale)
- `.editorconfig`, `.gitignore`, `.gitattributes`, `Directory.Build.props`, `global.json`, `.mcp.json`,
  `.mcp.example.json`: l'installer senza `-Update` li salta (`[SKIP]`)
- Submodule `tools/dr-mcp-dbschema` e il suo contenuto
- `.claude/worktrees/` (worktree di agenti obsoleti: da valutare a parte)
- Codice applicativo

## Fasi
- [x] 1. Crea branch `plan/migrazione-dr-guidelines`
- [x] 2. Rimuovi submodule: `git submodule deinit -f davraf-guidelines`, `git rm -f davraf-guidelines`, pulizia `.git/modules/davraf-guidelines`
- [x] 3. Cancella artefatti davraf elencati nello scope; togli permesso `setup.ps1` da `.claude/settings.json`
- [x] 4. Installa core: `dr-guidelines-install.ps1` (via `gh api`, da GitHub `main`)
- [x] 5. Installa pacchetti: `-Package dr-minimalapi`, `-Package dr-efdb`, `-Package dr-fe`
- [x] 6. Aggiorna riferimenti residui: `.sln`, `docs/onboarding.md`
- [x] 7. Verifica (criteri sotto)
- [x] 8. Commit sul branch (nessun push senza richiesta)
- [x] 9. Aggiorna memory locali che citano il submodule davraf-guidelines

## Criteri di verifica
- [x] `git submodule status` mostra solo `tools/dr-mcp-dbschema`
- [x] Nessun riferimento a `davraf-guidelines` fuori da `.ai/plans/`, `.claude/worktrees/`, `tools/` e dal sentinel globale
- [x] `.claude/skills/` contiene le skill `dr-*` + `nutrizionista`
- [x] `CLAUDE.md` contiene la sezione `<!-- dr-guidelines -->`
- [x] `.ai/dr-guidelines-packages.json` elenca dr-guidelines, dr-dotnet-backend, dr-minimalapi, dr-efdb, dr-fe
- [x] `dotnet build` della solution OK (sln modificata)
