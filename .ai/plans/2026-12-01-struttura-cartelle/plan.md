# Struttura delle cartelle allineata alle linee guida

Data: 2026-12-01
Stato: COMPLETATO
Branch: plan/alimenti-foto-diario (proposto: branch corrente, il working tree ha già modifiche non committate di oggi) (scelta utente)

## Obiettivo

Allineare le cartelle del repository alle regole dei pacchetti installati:
- `TODO/` → `briefs/` (core: "Brief dell'utente — cartella `briefs/`")
- progetti .NET in `src/<progetto>/`, test in `test/` (`minimal-api-architecture.instructions.md`, "Struttura progetto")

## Stato attuale e scostamenti

| Oggi | Regola | Azione |
|---|---|---|
| `TODO/` (11 file, tracciati) | `briefs/` (esiste, vuota) | spostare i file |
| `Dr.NutrizioNino.Models/` in radice | `src/<progetto>/` | → `src/Dr.NutrizioNino.Models/` |
| `src/Testing/Dr.NutrizioNino.Api.Test/` (csproj `...Api.IntegrationTest`) | `test/` | → `test/Dr.NutrizioNino.Api.IntegrationTest/` (cartella = nome csproj) |
| `src/Infrastructure/Dr.NutrizioNino.Provider.Sql/` | — | orfano: solo il csproj, nessun sorgente, fuori dalla solution → eliminare |

## Scope

### File da modificare / spostare
- `TODO/*` → `briefs/*` (`git mv`)
- `src/Dr.NutrizioNino.Api/Helpers/SciaudoneFormula.cs` (commento `TODO/20260816-02.md` → `briefs/...`)
- `.ai/plans/2026-08-16-confronto-ricette/plan.md`, `.ai/plans/2026-08-16-scheda-sciaudone/plan.md` (link al brief)
- `Dr.NutrizioNino.Models/` → `src/Dr.NutrizioNino.Models/` (`git mv`)
- `src/Testing/Dr.NutrizioNino.Api.Test/` → `test/Dr.NutrizioNino.Api.IntegrationTest/` (`git mv`)
- `Dr.NutrizioNino.sln` (percorsi, cartella di solution `Testing` → `test`, refuso `propts` → `prompts`)
- `src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj`, csproj dei test (`ProjectReference`)
- `src/Dr.NutrizioNino.Api/Dockerfile` (`COPY` di Models)
- `docs/onboarding.md`, `docs/architecture-backend-findings.md`, `.claude/skills/nutrizionista/SKILL.md` (percorsi)
- `src/Infrastructure/` (DELETE)

### Perimetro negativo
- Contenuto dei brief (solo spostati), namespace C# (`Dr.NutrizioNino.Models` resta invariato)
- Piani storici che citano `TODO/` solo come "non toccare" (`2026-08-15-dish-to-recipe-rename`)
- Struttura interna di `src/Dr.NutrizioNino.Api` e della SPA
- Submodule `tools/dr-mcp-dbschema`, `schema-migrations/`, `scripts/`
- `__pycache__/` in radice: ignorato da git, solo segnalato
- Nessun deploy dei container; nessun commit automatico

## Fasi (in serie: tutte toccano `.sln` o file collegati)

### Fase 1: TODO → briefs
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sessione
- **Precondizione**: `briefs/` vuota
- **File**: `TODO/*`, `briefs/*`, `SciaudoneFormula.cs`, i 2 plan.md
- **Operazione**: EDIT (git mv + 3 ritocchi)
- **Azione**: `git mv` degli 11 file, rimozione di `TODO/`, aggiornamento dei 3 riferimenti
- **Tool ammessi**: git
- **Verifica passo**: `TODO/` assente; `git grep "TODO/"` trova solo il piano storico dish-to-recipe
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 1: <cosa>` in plan.md, non procedere

### Fase 2: Models in src/
- **Stato**: [x]
- **Dipende da**: 1
- **Modello**: sessione
- **Precondizione**: build verde prima dello spostamento
- **File**: `Dr.NutrizioNino.Models/` → `src/Dr.NutrizioNino.Models/`, `.sln`, csproj API e test, `Dockerfile`
- **Operazione**: EDIT (git mv + percorsi)
- **Azione**: spostare il progetto e aggiornare `ProjectReference`, `.sln`, `COPY` del Dockerfile
- **Tool ammessi**: git, dotnet
- **Verifica passo**: `dotnet build` della solution exit 0
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 2: <cosa>` in plan.md, non procedere

### Fase 3: test in test/
- **Stato**: [x]
- **Dipende da**: 2
- **Modello**: sessione
- **Precondizione**: Fase 2 [x]
- **File**: `src/Testing/Dr.NutrizioNino.Api.Test/` → `test/Dr.NutrizioNino.Api.IntegrationTest/`, `.sln`, csproj dei test
- **Operazione**: EDIT (git mv + percorsi)
- **Azione**: spostare, correggere i `ProjectReference` relativi, cartella di solution `Testing` → `test`, refuso `propts`
- **Tool ammessi**: git, dotnet
- **Verifica passo**: `dotnet test` 118/118
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 3: <cosa>` in plan.md, non procedere

### Fase 4: rimozione progetto orfano
- **Stato**: [x]
- **Dipende da**: 3
- **Modello**: sessione
- **Precondizione**: nessun riferimento a `Provider.Sql` (git grep)
- **File**: `src/Infrastructure/`
- **Operazione**: DELETE
- **Azione**: `git rm` del csproj e cancellazione della cartella (bin/obj locali)
- **Tool ammessi**: git
- **Verifica passo**: `src/Infrastructure/` assente, build verde
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 4: <cosa>` in plan.md, non procedere

### Fase 5: documentazione e skill
- **Stato**: [x]
- **Dipende da**: 3
- **Modello**: sessione
- **Precondizione**: percorsi finali noti
- **File**: `docs/onboarding.md`, `docs/architecture-backend-findings.md`, `.claude/skills/nutrizionista/SKILL.md`
- **Operazione**: EDIT
- **Azione**: sostituire i vecchi percorsi con i nuovi
- **Tool ammessi**: nessuno
- **Verifica passo**: `git grep -E "src/Testing|Api\.Test/"` vuoto fuori da `.ai/plans`
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 5: <cosa>` in plan.md, non procedere

### Fase 6: verifica complessiva
- **Stato**: [x]
- **Dipende da**: 4, 5
- **Modello**: sessione
- **Precondizione**: fasi 1–5 [x]
- **File**: —
- **Operazione**: comando (verifica)
- **Azione**: `dotnet build` sln, `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes`, `dotnet test`, `docker build -f src/Dr.NutrizioNino.Api/Dockerfile .` (solo build, nessun deploy), controllo fine riga
- **Tool ammessi**: dotnet, docker, git
- **Verifica passo**: tutti exit 0
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 6: <cosa>` in plan.md, non procedere

## Criteri di verifica finale
- [x] `TODO/`, `Dr.NutrizioNino.Models/` in radice, `src/Testing/`, `src/Infrastructure/` assenti
- [x] build, format, test e docker build con esito riportato
- [x] `git status` mostra rename (R) e non coppie delete/add per i file spostati
- [x] Nessun riferimento ai vecchi percorsi fuori dai piani storici
- [x] Nessun commit automatico

## Divergenze
- ⚠️ Divergenza Fase 2: `git mv Dr.NutrizioNino.Models src/...` → `Permission denied` anche dopo `dotnet build-server shutdown`. Cartella bloccata dal language server C# di VS Code (`Microsoft.CodeAnalysis.LanguageServer`, PID 47756). Riferimenti (.sln, 2 csproj, Dockerfile) già aggiornati al nuovo percorso: build rotta finché lo spostamento non riesce. Risolta: su scelta dell'utente chiuso il processo 47756, spostamento riuscito al secondo tentativo.

## Note di esecuzione
- Build exit 0, `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes` exit 0, test 118/118, `docker build` exit 0 (immagine di prova rimossa).
- BOM UTF-8 di `.sln` e csproj dei test ripristinato dopo la sostituzione dei percorsi.
- Controllo fine riga: 6 file con `w/crlf` contro `eol=lf` (SPA e piano alimenti-foto-diario), **non toccati da questo piano**: da normalizzare prima della push.
- Spostamenti e cancellazione registrati nell'index (`git add`/`git mv`), nessun commit.
