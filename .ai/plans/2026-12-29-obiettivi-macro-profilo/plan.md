# Piano: obiettivi macro (carboidrati/grassi), barre di progresso nel diario e dashboard del profilo
Data: 2026-12-29
Stato: COMPLETATO
Branch: plan/obiettivi-macro-profilo (da plan/diario-come-simulazioni, scelta utente)
Agenti paralleli: 3

## Obiettivo
Calcolare carboidrati e grassi nella scheda del profilo in modo coerente con le kcal, collegare la scheda all'obiettivo giornaliero, mostrare barre di progresso per kcal/carboidrati/proteine/grassi nel diario e riorganizzare /profile come dashboard su più colonne.

## Decisioni (da tavolo warroom + Coach, 2026-12-29 — correggibili in approvazione)
- **D1 Formula dei carboidrati**: la formula del committente `(kcal − 990)/4` resta e il suo valore resta in `CarbsG`. Accanto si aggiunge `CarbsResidualG = (kcal − 4·P − 9·F)/4` (quota residua). Le schede nuove hanno `FormulaVersion = 2`; quelle storiche restano `1`, senza ricalcolo. Per l'obiettivo si usa la quota residua.
- **D2 Collegamento scheda → obiettivo**: alla prima scheda, se l'utente non ha un obiettivo, la scheda viene copiata in automatico (`Source = Card`). Poi c'è solo il pulsante «Usa la scheda come obiettivo» (`POST .../nutritional-target/from-card`, i valori li copia il server). Un salvataggio manuale imposta `Source = Manual`.
- **D3 Carboidrati in g/kg** (i 4 g/kg dell'utente): sono solo informazione («= 2,2 g/kg»), mai il driver del calcolo. Coach: fascia ACSM 3–5 g/kg con attività moderata.
- **D4 Grassi**: restano 0,66 g/kg. Avviso non bloccante se sono < 20% delle kcal oppure < 0,5 g/kg. L'avviso compare solo su /profile, non nel diario.
- **D5 Testi**: «obiettivo» al posto di «fabbisogno» per i macro. Barre neutre (niente rosso/verde), fascia ±10% indicata con un tick, oltre il 100% barra piena con il valore reale, nessun messaggio punitivo.
- **D6 Dashboard /profile**: `n-grid` responsive (1 colonna su mobile, 2 da `m`, 3 da `l`), al posto della colonna unica larga 480 px. Nuova card «Oggi» con le barre macro della giornata corrente.

## Scope
### File da modificare
- [x] `schema-migrations/2026-12-29_target-source-formula-version.sql` — nuovo: colonne su NutritionalTargets e SciaudoneCards
- [x] `src/Dr.NutrizioNino.Api/Infrastructure/Models/NutritionalTarget.cs` — `Source`, `SourceCardId`
- [x] `src/Dr.NutrizioNino.Api/Infrastructure/Models/SciaudoneCard.cs` — `CarbsResidualG`, `FormulaVersion`
- [x] `src/Dr.NutrizioNino.Api/Infrastructure/Models/Configurations/NutritionalTargetConfiguration.cs` — mapping + FK ON DELETE SET NULL
- [x] `src/Dr.NutrizioNino.Api/Infrastructure/Models/Configurations/SciaudoneCardConfiguration.cs` — mapping delle nuove colonne
- [x] `src/Dr.NutrizioNino.Api/Helpers/SciaudoneFormula.cs` — `CarbGramsResidual`, `GramsPerKg`, `FatKcalShare`, costanti delle soglie
- [x] `src/Dr.NutrizioNino.Api/Services/SciaudoneCardService.cs` — calcolo residuo, `FormulaVersion`, avvisi nel DTO
- [x] `src/Dr.NutrizioNino.Api/Services/UserProfileService.cs` — copia automatica alla prima scheda (stesso SaveChanges)
- [x] `src/Dr.NutrizioNino.Api/Services/NutritionalTargetService.cs` — `ApplyFromCardAsync`, `Source` su upsert
- [x] `src/Dr.NutrizioNino.Api/Endpoints/NutritionalTargetEndpoints.cs` — `POST from-card`, validator esplicito per PUT
- [x] `src/Dr.NutrizioNino.Api/Validators/` (cartella esistente dei validator) — `SetNutritionalTargetDtoValidator` (> 0, range plausibili)
- [x] `src/Dr.NutrizioNino.Models/Dto/NutritionalTargetDto.cs` — `Source`
- [x] `src/Dr.NutrizioNino.Models/Dto/Auth/SciaudoneCardDto.cs` — `CarbsResidualG`, `FormulaVersion`, g/kg, quota grassi, avvisi
- [x] `src/Dr.NutrizioNino.WebVue/src/components/Diary/MacroProgress.vue` — nuovo componente barra
- [x] `src/Dr.NutrizioNino.WebVue/src/modules/diary/diaryAnalysis.ts` — helper per la fascia ±10% (riuso di `percentOfTarget`)
- [x] `src/Dr.NutrizioNino.WebVue/src/components/Diary/DiaryDaysList.vue` — colonna «Obiettivo» con 4 mini-barre (2×2)
- [x] `src/Dr.NutrizioNino.WebVue/src/components/DiaryAnalysis/DayCard.vue` — MacroProgress al posto della n-progress solo kcal
- [x] `src/Dr.NutrizioNino.WebVue/src/components/Diary/DiaryDayDetail.vue` — riga «% obiettivo» + barre sopra la tabella
- [x] `src/Dr.NutrizioNino.WebVue/src/Interfaces/nutritionalTarget/NutritionalTargetDto.ts`, `Interfaces/userProfile/SciaudoneCardDto.ts` — allineamento ai DTO
- [x] `src/Dr.NutrizioNino.WebVue/src/modules/nutritionalTarget/api/nutritionalTarget.api.ts` — `applyTargetFromCard()`
- [x] `src/Dr.NutrizioNino.WebVue/src/components/UserProfile/SciaudoneCardPanel.vue` — residuo, g/kg, avvisi, pulsante
- [x] `src/Dr.NutrizioNino.WebVue/src/components/UserProfile/TodayMacrosPanel.vue` — nuovo: card «Oggi»
- [x] `src/Dr.NutrizioNino.WebVue/src/views/UserProfileView.vue` — layout dashboard, testi «obiettivo», tag della fonte
- [x] `docs/endpoint-nutritional-target.md`, `docs/endpoint-user-profile.md` — endpoint e campi nuovi
- [x] `src/Dr.NutrizioNino.WebVue/src/components/DiaryAnalysis/DaysComparison.vue` — testi «obiettivo» (aggiunto dopo la verifica isolata: criterio «obiettivo» non soddisfatto in /diary/analysis)
- [x] `src/Dr.NutrizioNino.Api/Program.cs` — registrazione di `IValidator<SetNutritionalTargetDto>` (aggiunto in esecuzione, Fase 5)
- [x] `test/Dr.NutrizioNino.Api.IntegrationTest/{DiaryAnalysis,DiaryDayDetail,DiarySnapshot,EntryCorrections}DatabaseTest.cs` — `NullLogger` nel costruttore di `NutritionalTargetService` (aggiunto in esecuzione, Fase 4: il logger nuovo rompeva la compilazione dei test)

### Perimetro negativo
- Non toccherò: la formula del committente esistente (`CarbGrams` con 990), le schede storiche (nessun backfill di `CarbsResidualG`), il calcolo dei totali del diario (`DiaryService` resta com'è), le simulazioni giornaliere, l'app Android, il server MCP, `tokens.css`/tema (si usano solo i token esistenti), lo storico dell'obiettivo (resta una riga unica).

## Fasi

Serie obbligata: 1→2 (schema). Dopo la Fase 2: rami paralleli BE (3→4→5) e FE diario (6→7). La Fase 8 dipende da 5 e 6.

### Fase 1: Migration SQL
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sessione — schema
- **Precondizione**: tipi delle colonne esistenti verificati con db-schema (sola lettura)
- **File**: `schema-migrations/2026-12-29_target-source-formula-version.sql`
- **Operazione**: CREATE + esecuzione con sqlcmd
- **Azione**: script idempotente (`IF COL_LENGTH ... IS NULL`). Su NutritionalTargets: `Source nvarchar(10) NOT NULL DEFAULT 'Manual'` e `SourceCardId uniqueidentifier NULL`, con FK verso SciaudoneCards `ON DELETE SET NULL`. Su SciaudoneCards: `CarbsResidualG decimal(6,1) NULL` e `FormulaVersion int NOT NULL DEFAULT 1`. Eseguirlo sul DB.
- **Tool ammessi**: db-schema (read-only), sqlcmd
- **Verifica passo**: le colonne compaiono nello schema; una seconda esecuzione non dà errori
- **Su divergenza**: STOP
- **Nota esecuzione**: FK `SourceCardId` creata in NO ACTION, non SET NULL: SET NULL dà errore 1785 (più percorsi di cascata verso AspNetUsers), verificato in una transazione annullata. Le schede non si cancellano singolarmente; la cancellazione dell'utente elimina schede e obiettivo nello stesso statement.

### Fase 2: Entità e mapping EF
- **Stato**: [x]
- **Dipende da**: 1
- **Modello**: sessione
- **Precondizione**: Fase 1 [x]
- **File**: `NutritionalTarget.cs`, `SciaudoneCard.cs`, le due configurazioni EF
- **Operazione**: EDIT
- **Azione**: proprietà e mapping coerenti con lo script (precisione, default, FK SetNull)
- **Tool ammessi**: nessuno
- **Verifica passo**: `dotnet build` dell'API → exit 0
- **Su divergenza**: STOP

### Fase 3: Formula
- **Stato**: [x]
- **Dipende da**: 2
- **Modello**: sessione — formula nutrizionale
- **Precondizione**: Fase 2 [x]
- **File**: `Helpers/SciaudoneFormula.cs`
- **Operazione**: EDIT
- **Azione**: aggiungere `CarbGramsResidual(kcal, proteinG, fatG)` (minimo 0), `GramsPerKg(grams, weightKg)`, `FatKcalShare(fatG, kcal)`, le costanti `KcalPerProteinGram = 4`, `KcalPerFatGram = 9`, `FatMinKcalShare = 0.20`, `FatMinGramsPerKg = 0.5`, `CurrentFormulaVersion = 2`. Il metodo esistente resta invariato.
- **Tool ammessi**: nessuno
- **Verifica passo**: a 75 kg con peso ideale 75 → kcal 1650, P 150, F 49,5, carboidrati residui (1650−600−445,5)/4 = 151,1
- **Su divergenza**: STOP

### Fase 4: Servizi
- **Stato**: [x]
- **Dipende da**: 3
- **Modello**: sessione
- **Precondizione**: Fase 3 [x]
- **File**: `SciaudoneCardService.cs`, `UserProfileService.cs`, `NutritionalTargetService.cs`
- **Operazione**: EDIT
- **Azione**:
  - `StageForEntry` valorizza `CarbsResidualG` e `FormulaVersion`.
  - `UserProfileService`, alla generazione della scheda: se non esiste un obiettivo, ne crea uno da scheda nello stesso SaveChanges.
  - `NutritionalTargetService.ApplyFromCardAsync(userId)`: legge l'ultima scheda dell'utente (filtro per UserId) e copia kcal, P, F e carboidrati residui (se nulli, `CarbsG`) con `Source = Card`.
  - L'upsert manuale imposta `Source = Manual` e `SourceCardId = null`.
  - Log strutturato con placeholder, async ovunque.
- **Tool ammessi**: nessuno
- **Verifica passo**: build exit 0; nessun metodo accetta un userId dal client
- **Su divergenza**: STOP

### Fase 5: DTO, validator, endpoint
- **Stato**: [x]
- **Dipende da**: 4
- **Modello**: sessione
- **Precondizione**: Fase 4 [x]
- **File**: `NutritionalTargetDto.cs`, `SciaudoneCardDto.cs`, `NutritionalTargetEndpoints.cs`, validator nuovo, mapping DTO in `SciaudoneCardService`
- **Operazione**: EDIT + CREATE
- **Azione**:
  - `SciaudoneCardDto` aggiunge `CarbsResidualG`, `FormulaVersion`, `CarbsGPerKg`, `FatGPerKg`, `FatKcalShare` e `Warnings` (codici: `FatBelowKcalShare`, `FatBelowGramsPerKg`).
  - `NutritionalTargetDto` aggiunge `Source`.
  - `POST users/me/nutritional-target/from-card`: 404 se non c'è una scheda, 200 con l'obiettivo.
  - Il PUT usa un `IValidator<SetNutritionalTargetDto>` (> 0, kcal ≤ 10000, grammi ≤ 1000) al posto del controllo inline.
- **Tool ammessi**: nessuno
- **Verifica passo**: build exit 0; Scalar/OpenAPI mostra l'endpoint nuovo
- **Su divergenza**: STOP

### Fase 6: Componente MacroProgress
- **Stato**: [x]
- **Dipende da**: —  (parallela al ramo BE)
- **Modello**: sessione
- **Precondizione**: —
- **File**: `components/Diary/MacroProgress.vue`, `modules/diary/diaryAnalysis.ts`
- **Operazione**: CREATE + EDIT
- **Azione**:
  - Props: `label`, `value`, `target`, `unit`, `compact?`. Usa `n-progress` con colore neutro dal tema, tick al 90–110%, testo «120 / 200 g · 60%».
  - Oltre il 100%: barra piena e testo «oltre l'obiettivo» (senza colore di errore). Senza obiettivo: solo il valore.
  - Accessibilità: `role="progressbar"`, `aria-valuenow`/`aria-valuemax`, `aria-label`. Nessun colore letterale.
- **Tool ammessi**: nessuno
- **Verifica passo**: `npm run type-check` exit 0
- **Su divergenza**: STOP

### Fase 7: Barre nel diario
- **Stato**: [x]
- **Dipende da**: 6
- **Modello**: sessione
- **Precondizione**: Fase 6 [x]
- **File**: `DiaryDaysList.vue`, `DayCard.vue`, `DiaryDayDetail.vue`
- **Operazione**: EDIT
- **Azione**:
  - `DiaryDaysList`: la colonna Kcal mostra MacroProgress compatto per le kcal, più una colonna «Obiettivo» con P/C/G compatti in griglia 2×2 (su mobile restano sotto la riga).
  - `DayCard`: sostituire la n-progress kcal con 4 MacroProgress.
  - `DiaryDayDetail`: blocco con 4 barre sopra la tabella; la riga «% Fabbisogno» diventa «% obiettivo».
- **Tool ammessi**: nessuno
- **Verifica passo**: type-check exit 0; /diary mostra le barre con l'obiettivo impostato e il link a /profile senza obiettivo
- **Su divergenza**: STOP

### Fase 8: Dashboard /profile
- **Stato**: [x]
- **Dipende da**: 5, 6
- **Modello**: sessione
- **Precondizione**: Fasi 5 e 6 [x]
- **File**: interfacce TS, `nutritionalTarget.api.ts`, `SciaudoneCardPanel.vue`, `TodayMacrosPanel.vue` (nuovo), `UserProfileView.vue`
- **Operazione**: EDIT + CREATE
- **Azione**:
  - Layout `n-grid responsive="screen" cols="1 m:2 l:3"`, con il vincolo `max-width: 480px` rimosso.
  - Card «Oggi»: MacroProgress dei totali di oggi da `diary/days` con from = to = oggi.
  - Card Misurazione.
  - Card Scheda: valori, carboidrati residui con g/kg, quota dei grassi, avvisi neutri con `n-alert type="info"`, pulsante «Usa la scheda come obiettivo» con conferma.
  - Card Obiettivo giornaliero: tag «da scheda»/«manuale».
  - Card Tema e Dispositivi.
  - Testi «obiettivo».
- **Tool ammessi**: nessuno
- **Verifica passo**: type-check exit 0; nessun colore letterale; la pagina regge a 375 px e a 1440 px
- **Su divergenza**: STOP

### Fase 9: Riallinea i documenti al codice
- **Stato**: [x]
- **Dipende da**: 5, 8
- **Modello**: sonnet — testo da DTO già scritti
- **Precondizione**: Fasi 5 e 8 [x]
- **File**: `docs/endpoint-nutritional-target.md`, `docs/endpoint-user-profile.md`
- **Operazione**: EDIT
- **Azione**: endpoint `from-card`, campi nuovi dei DTO, formula a quota residua, footer secondo `doc-versioning`
- **Tool ammessi**: nessuno
- **Verifica passo**: ogni campo dei DTO compare nel documento
- **Su divergenza**: STOP

### Fase 10: Build, lint, verifica isolata
- **Stato**: [x]
- **Dipende da**: 1–9
- **Modello**: opus (verifica isolata via `/dr-verify-plan`)
- **Precondizione**: tutte le fasi [x]
- **File**: —
- **Operazione**: comandi
- **Azione**: `dotnet build`, `dotnet format <csproj API> --verify-no-changes`, `npm run lint`, `npm run type-check`, controllo EOL, poi `/dr-verify-plan`
- **Tool ammessi**: nessuno
- **Verifica passo**: tutti gli exit code a 0, citati nell'output
- **Su divergenza**: STOP

## Esito della verifica isolata (dr-verify-plan, opus, 2026-12-29)

Varianti accettate, con motivo:
- FK `SourceCardId` in NO ACTION invece di SET NULL (script e `NutritionalTargetConfiguration`): errore 1785, vedi nota della Fase 1.
- `MacroProgress`: la fascia ±10% è disegnata dal 90 al 100%, perché la barra è limitata al 100%. Oltre il 100% c'è il testo «oltre l'obiettivo» e il `title` dice «±10%».
- `DiaryDaysList`: colonna «Macro» con C/P/G in pila (3 barre) invece della griglia 2×2 «Obiettivo». Su mobile vale lo scorrimento orizzontale della tabella.
- Nomi `ApplyFromLatestCardAsync` e `applyMyNutritionalTargetFromCard` al posto di quelli indicativi del piano.
- `NutritionalTargetSource` e `SciaudoneCardWarning` come costanti stringa: stesso pattern di `FoodDiarySource`, colonna nvarchar.
- Soglie dei grassi ripetute nel testo di `SciaudoneCardPanel.vue`, con il commento che rimanda a `SciaudoneFormula`.

Corrette dopo la verifica:
- Testi «fabbisogno» in /diary/analysis (`diaryAnalysis.ts`, `DaysComparison.vue`). Le simulazioni giornaliere restano nel perimetro negativo.
- Unità `'g'` centralizzata in `GRAM_UNIT` (`diaryAnalysis.ts`).
- `aria-valuenow` limitato al massimo, testo completo in `aria-valuetext`.
- Dopo le correzioni: `npm run type-check` exit 0, `npm run lint` exit 0.

Fuori piano, nella stessa sessione: `.vscode/launch.json` puntava a `bin/Debug/net10.0` (build obsoleta, API senza gli endpoint nuovi) → corretto in `net11.0`.

## Criteri di verifica finale
- [x] Le schede nuove hanno `FormulaVersion = 2` e `CarbsResidualG` corretto (caso a 75 kg = 151,1 g); le storiche restano invariate
- [x] 4·P + 9·F + 4·C_residuo = kcal della scheda (scarto ≤ 1 kcal per l'arrotondamento)
- [x] Prima scheda senza obiettivo → obiettivo creato con `Source = Card`; con un obiettivo esistente nessuna sovrascrittura
- [x] `POST from-card` usa solo l'utente autenticato; PUT validato da un validator esplicito
- [x] /diary: barre (dal codice; resa nel browser da confermare dall'utente) kcal/C/P/G nella lista, in DayCard e nel dettaglio; nessun colore rosso/verde; aria presenti
- [x] /profile: dashboard (resa confermata dall'utente in localhost, 2026-12-29) a più colonne su desktop, una colonna su mobile; avvisi sui grassi solo qui, in tono neutro
- [x] Testi «obiettivo» al posto di «fabbisogno» per i macro
- [x] Lint .NET e Vue exit 0; nessun file `i/crlf` nell'index
- [x] Documenti endpoint allineati
