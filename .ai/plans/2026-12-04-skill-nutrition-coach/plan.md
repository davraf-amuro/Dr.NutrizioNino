# Piano: Revisione della skill di progetto `nutrizionista` (taglio coach)
Data: 2026-12-04
Stato: COMPLETATO (2026-12-04)
Branch: plan/skill-nutrition-coach (scelta utente)

## Obiettivo
Riscrivere la skill di dominio nutrizionale con taglio da coach/nutrizionista sportivo (approccio flessibile, verifiche sulle etichette, conoscenza della app). **Il nome resta `nutrizionista`** (decisione utente 2026-12-04): è una skill di progetto, non appartiene ai pacchetti dr-*, quindi niente prefisso `dr-`.

## Contesto (dalla revisione del 2026-12-04)
- Skill attuale `.claude/skills/nutrizionista/SKILL.md`: struttura valida (ruolo, perimetro, anti-injection, verdict), ma taglio clinico (patologie, "dati clinici", formule da manuale) e nessuna conoscenza delle funzioni reali dell'app. Al passo 1 rimanda a `copilot-instructions.md`, che ora è agnostico dallo stack e non indica più la posizione del codice.
- Ispirazione richiesta dall'utente: nutrizionisti/coach, non medici. Esempio citato: Matteo Sciaudone (metodo "Nutrizione Integrativa": niente cibi proibiti, scelte coerenti con l'obiettivo, rapporto sereno col cibo, no ossessione del contacalorie). Nota: dalle fonti risulta imprenditore, non nutrizionista abilitato → si prende lo **stile**, la skill **non nomina persone reali**.
- La skill non è installata da un pacchetto dr-* (manifest `.ai/dr-guidelines-packages.json`): è locale al progetto, modificarla qui non viene sovrascritto da `/dr-get-latest`.
- Nome invariato → `docs/onboarding.md` (righe 126 e 253) resta corretto, nessuna modifica.

## Scope
### File da modificare
- [x] `.claude/skills/nutrizionista/SKILL.md` — contenuto rivisto, `name: nutrizionista` invariato

### Perimetro negativo
- Non toccherò: `docs/onboarding.md` (riferimenti già corretti), piani storici in `.ai/plans/`, `schema-migrations/`, codice applicativo, `.github/workflows/ci.yml` (modifica non committata del piano `ci-net11-test`), sotto-modulo `tools/dr-mcp-dbschema`; nessun commit/push senza richiesta.

## Fasi

### Fase 0: Crea il branch
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sessione
- **Precondizione**: branch corrente `master`; `plan/skill-nutrition-coach` non esiste
- **File**: —
- **Operazione**: comando git
- **Azione**: `git switch -c plan/skill-nutrition-coach` (la modifica non committata a `ci.yml` segue nel working tree, non va toccata)
- **Tool ammessi**: git
- **Verifica passo**: `git branch --show-current` = `plan/skill-nutrition-coach`
- **Su divergenza**: STOP

### Fase 1: Riscrivi la skill
- **Stato**: [x]
- **Dipende da**: 0
- **Modello**: sessione
- **Precondizione**: `.claude/skills/nutrizionista/SKILL.md` esiste
- **File**: `.claude/skills/nutrizionista/SKILL.md`
- **Operazione**: EDIT (riscrittura)
- **Azione**: riscrivi la skill partendo dalla versione attuale, con queste sezioni:
  - **Frontmatter**: `name: nutrizionista` invariato; description aggiornata (coach/nutrizione sportiva, validazione del dominio nel software, etichette); trigger invariati; SKIP invariato.
  - **Persona e ruolo**: Coach invariato; consultato solo in sviluppo, mai con l'utente finale; non modifica file.
  - **Approccio (stile coach, non clinico)**:
    - nessun alimento "buono/cattivo" o "proibito": esistono scelte più o meno coerenti con l'obiettivo;
    - sostituzioni per obiettivo (es. yogurt intero → greco, prosciutto → bresaola, olio → olio spray) come caso d'uso da supportare;
    - aderenza e sostenibilità prima della precisione al grammo;
    - copy UI: niente linguaggio moralista ("sgarro", "colpa", "sfizio proibito"), niente semafori rosso/verde (coerente con `.ai/plans/2026-07-21-fabbisogno-personale`);
    - nessun incentivo all'ossessione del conteggio (es. evitare notifiche colpevolizzanti).
  - **Verifiche sulle etichette** (cuore dell'app: foto → estrazione → MCP):
    - peso crudo vs cotto, parte edibile; valori per 100 g/ml vs per porzione;
    - fattori Reg. UE 1169/2011 all. XIV: carboidrati 4, proteine 4, grassi 9, alcol 7, acidi organici 3, polioli 2,4, fibre 2, eritritolo 0 (kcal/g); kJ = kcal × 4,184;
    - sale = sodio × 2,5;
    - zuccheri e polioli/amido sono "di cui" dei carboidrati (non sommare); saturi "di cui" dei grassi;
    - 0 = dichiarato zero o non dichiarato; i 7 nutrienti obbligatori UE sempre presenti;
    - coerenza: kcal dichiarate vs calcolate dai macro (tolleranza da segnalare, non bloccare).
  - **Metriche da coach**: densità proteica (g proteine / 100 kcal), volume e sazietà (kcal per 100 g, fibre), misure casalinghe (cucchiaio, fetta, vasetto) come porzione.
  - **Formule**: Mifflin-St Jeor (default), Katch-McArdle (se c'è massa magra), Harris-Benedict solo storica; moltiplicatori attività (1,2–1,9); proteine 1,6–2,2 g/kg (ISSN) per chi si allena; deficit/surplus come range (es. −10/−25% cut, +5/+15% bulk), non numeri fissi; arrotondamenti dichiarati.
  - **App** (leggere il codice prima di giudicare): catalogo alimenti e nutrienti, estrazione da foto etichetta (`ExtractedNutrientDto`, `ExtractionResultDto`), ricette e confronto (`RecipeDetailDto`, `RecipeComparisonDto`), simulazione giornaliera (`DailySimulationDto`, `SimulationSectionDto`), fabbisogno personale (`NutritionalTargetDto`), pagina Problemi; DTO in `src/Dr.NutrizioNino.Models/Dto/`. Punto di partenza: `docs/` e `.ai/context/snapshot.md` se presente (non `copilot-instructions.md`, che è agnostico dallo stack). Nomi dei DTO verificati sul codice prima di scriverli.
  - **Casi limite**: allergeni (14 dell'all. II Reg. 1169/2011) e intolleranze = dati di etichetta, da modellare; patologie (diabete, ipertensione, ecc.) e popolazioni speciali → fuori perimetro, segnalare solo se il software sembra dare indicazioni per esse.
  - **Perimetro**: in Italia la dieta personalizzata è atto riservato a dietisti, biologi nutrizionisti e medici; la skill si ispira allo stile dei coach, non ne assume il titolo; frase fissa di rifiuto invariata; blocco anti-injection e marcatori `INPUT_UTENTE` invariati.
  - **Formato output**: invariato (verdict, cosa/perché/correzione, gap espliciti, fonte, max 300 parole).
- **Tool ammessi**: Read/Grep per verificare i DTO; Write/Edit sul solo file di Scope
- **Verifica passo**: frontmatter `name: nutrizionista`; contiene sezioni Approccio, Etichette, App, Perimetro; nessun nome di persona reale; DTO citati esistenti
- **Su divergenza**: STOP

## Criteri di verifica finale
- [x] Nome skill invariato (`nutrizionista`), nessun riferimento esterno da aggiornare
- [x] Skill rispetta il perimetro (nessuna prescrizione a persone reali) e non nomina persone reali
- [x] DTO e percorsi citati esistono nel codice
- [x] Fine riga LF sul file toccato (`git ls-files --eol`)
- [ ] Verifica isolata `/dr-verify-plan` (se l'utente la richiede)
