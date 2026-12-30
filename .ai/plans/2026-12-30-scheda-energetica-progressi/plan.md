# Piano: scheda energetica, storico dell'obiettivo, progressi e barre con range
Data: 2026-12-30
Stato: COMPLETATO
Branch: plan/scheda-energetica-progressi (da master, scelta utente con l'approvazione del piano)
Agenti paralleli: 2

## Obiettivo
Calcolare le calorie dal dispendio reale meno un deficit scelto, prevedere i tempi verso il peso ideale, seguire i progressi e mostrare nelle barre del diario il range corretto, fibre comprese.

## Decisioni

### Dell'utente (2026-12-30)
- **U1** Scheda nuova predefinita; Sciaudone resta come confronto, con storico intatto.
- **U2** Livello di attività unico, allenamenti inclusi, con indicazione chiara.
- **U3** Ritmo: lento −10%, standard −20% (predefinito), rapido −25%.
- **U4** Data di nascita nel tab «Profilo e dispositivi».
- **U5** Fibre in tutte le barre. Ordine: Kcal, Carboidrati, Proteine, Fibre, Grassi.

### Nutrizionali (Coach)
- **N1 BMR** Mifflin-St Jeor: 10 × kg + 6,25 × cm − 5 × età, +5 uomo / −161 donna, sul peso attuale.
- **N2 Attività** sedentario 1,2 · moderato 1,375 · attivo 1,55 · molto_attivo 1,725.
- **N3 Kcal** = BMR × attività × (1 − deficit). Peso attuale ≤ ideale → deficit 0 (mantenimento). L'aumento di peso non è gestito.
- **N4 Macro** proteine 2 g/kg ideale; grassi 0,8 g/kg ideale; fibre 15 g/1000 kcal, minimo 25 g; carboidrati = (kcal − 4P − 9G − 2Fibre) / 4, mai sotto 0.
- **N5 Range**

| Voce | Minimo | Massimo |
|---|---|---|
| Kcal | −10% | +10% |
| Carboidrati | −20% | +20% |
| Proteine | 1,6 g/kg ideale | 2,2 g/kg ideale |
| Fibre | l'obiettivo | nessuno |
| Grassi | 20% delle kcal | 35% delle kcal |

  Peso ideale assente, oppure obiettivo manuale fuori dal range calcolato → ±20% dell'obiettivo per quella voce. I ±20% sono una scelta pratica, non uno standard.
- **N6 Previsione** intervallo di date su circa 7700 kcal/kg: estremo vicino a deficit costante, estremo lontano +30% (margine pratico per il calo del dispendio). Non mostrata in mantenimento.
- **N7 Limiti** nessuna scheda con età < 18 o data mancante. Peso ideale con BMI < 18,5 → avviso e nessun deficit. Kcal < 1200 → avviso già esistente.

### Tecniche (warroom)
- **T1** Tabella nuova `EnergyCards` con input e risultati congelati e `FormulaVersion`. `SciaudoneCards` non si generalizza.
- **T2** `NutritionalTargets` con `ValidFrom DATE` e UNIQUE (UserId, ValidFrom); secondo cambio nello stesso giorno = aggiornamento. La riga attuale parte da `0001-01-01`: il passato resta confrontato con l'obiettivo di oggi, unico dato noto.
- **T3** Range calcolati nel backend, campo `Ranges` separato. Obiettivo per giorno nelle risposte multi-giorno, con una sola query.
- **T4** La scheda nuova non cambia l'obiettivo da sola: serve «Usa la scheda come obiettivo». Eccezione: chi non ha ancora un obiettivo.
- **T5** Pesata rapida: `POST users/me/profile/weight`, il server copia gli altri dati dall'ultima misurazione. Non cambia l'obiettivo.
- **T6** Barre in scala 0–150%, obiettivo a due terzi, colori neutri. «Sotto» solo per i giorni conclusi.
- **T7** `DateOfBirth` 0001-01-01 = mancante: nessun calcolo con età fittizia.

### Testi dei livelli di attività
Domanda: «Com'è la tua settimana tipo, allenamenti compresi?» Scelta con testo sempre visibile.
- **Sedentario** — Quasi sempre seduto, nessun allenamento regolare. Es. ufficio e auto.
- **Moderato** — Seduto, con 1–3 allenamenti leggeri a settimana o camminate quasi quotidiane.
- **Attivo** — 3–5 allenamenti a settimana, oppure lavoro in piedi e in movimento. Es. cameriere.
- **Molto attivo** — Allenamento intenso 6–7 giorni, oppure lavoro fisico pesante più allenamenti. Es. muratore che va in palestra.
- Aiuto: «In dubbio tra due? Scegli il più basso.»

## Scope
### File da modificare
Backend (`src/Dr.NutrizioNino.Api/`, `src/Dr.NutrizioNino.Models/`):
- [x] `schema-migrations/2026-12-30_target-history-fiber.sql`, `schema-migrations/2026-12-30_energy-cards.sql` — nuovi
- [x] `Infrastructure/Models/NutritionalTarget.cs`, `Infrastructure/Models/EnergyCard.cs` (nuovo) e relative configurazioni EF; `DrNutrizioNinoContext.cs`, `DrNutrizioNinoContext.EnergyCard.cs` (nuovo)
- [x] `Helpers/EnergyFormula.cs`, `Helpers/TargetRangeCalculator.cs`, `Helpers/WeightForecast.cs` — nuovi, calcolo puro
- [x] `Services/EnergyCardService.cs` (nuovo), `NutritionalTargetService.cs`, `UserProfileService.cs`, `DiaryService.cs`, `AuthService.cs`
- [x] `Endpoints/UserProfileEndpoints.cs`, `NutritionalTargetEndpoints.cs`, `AuthEndpoints.cs`; `Program.cs`
- [x] `Validators/` — data di nascita, pesata, ritmo (nuovi); `SetNutritionalTargetDtoValidator.cs` (fibre)
- [x] `Models/DiaryModels.cs`; `Dto/NutritionalTargetDto.cs`; `Dto/Auth/EnergyCardDto.cs`, `AddWeightRequest.cs` (nuovi)

Frontend (`src/Dr.NutrizioNino.WebVue/src/`):
- [x] `core/theme/macros.ts`, `core/theme/themeTokens.ts`, `tokens.css` — colore delle fibre
- [x] `components/shared/ProgressBar.vue`, `components/Diary/MacroProgress.vue`, `components/Diary/dayMacros.ts`, `modules/diary/diaryAnalysis.ts`
- [x] Consumatori: `DaySummaryCard`, `DiaryDaysList`, `DiaryDayDetail`, `DayCard`, `DaysComparison`, `WeeklyKcalChart`, `DashboardView`, `DailySimulationDetail`, `DailySimulationChart`, `NutrientName`, `RecipeComparisonTable`, `diaryTotals.ts`, `targetMapping.ts`, `useDiaryDays`, `useDiaryAnalysis`
- [x] `views/UserProfileView.vue`, `components/UserProfile/SciaudoneCardPanel.vue`; nuovi in `components/UserProfile/`: `EnergyCardPanel.vue`, `ActivityLevelPicker.vue`, `WeightProgressPanel.vue`, `QuickWeightForm.vue`, `BirthdateForm.vue`
- [x] Interfacce e client API corrispondenti

Test e documenti:
- [x] `test/Dr.NutrizioNino.Api.IntegrationTest/` — `EnergyFormulaTest`, `TargetRangeCalculatorTest`, `WeightForecastTest`, test dei validatori (nuovi); quattro DatabaseTest solo se cambia il costruttore di `NutritionalTargetService`
- [x] `docs/endpoint-user-profile.md`, `docs/endpoint-nutritional-target.md`, `docs/endpoint-diary.md`, documento degli endpoint di autenticazione, `docs/architettura.md`

### Aggiunte e scarti rispetto al piano approvato
- Colonna `IdealWeightKg` in `NutritionalTargets`: il range delle proteine di un giorno passato usa il peso ideale di allora.
- File in più, necessari alle fasi: `Helpers/UserDay.cs` (giorno Europe/Rome), `components/Dashboard/WeightCard.vue` (pesata in dashboard), `modules/userProfile/activityLevels.ts` e `weightTrend.ts`, `core/theme/chartTheme.ts` (linea dell'obiettivo per giorno), `useDashboard.ts`, `DiaryView.vue`, `DiaryAnalysisView.vue`, `FixedTimeProvider.cs` nei test.
- Il primo obiettivo automatico nasce solo dalla scheda energetica, non più dalla Sciaudone.
- `AuthService.cs`, `DailySimulationChart.vue` e `useDiaryDays` non modificati: non serviva. `AddWeightRequest`, i validatori e gli altri tipi nuovi hanno un file ciascuno; i test di range, previsione e validatori stanno in `EnergyFormulaTest.cs`; quelli su database in `EnergyCardDatabaseTest.cs`.

- La proposta «Aggiorna / Mantieni» compare solo se l'obiettivo viene dalla scheda energetica: un obiettivo scelto a mano o da Sciaudone non viene messo in discussione; resta «Usa la scheda come obiettivo». Si vede nel tab Alimentazione.
- `EnergyCardService` usa `NutritionalTargetService`: anche un cambio di ritmo crea il primo obiettivo, se manca (T4).
- La conferma del livello, finché manca la prima scheda, è ricordata nel browser (`localStorage`): da un altro dispositivo va ripetuta.
- `docs/card-Dr.NutrizioNino.WebVue.md`, `README.md`, `docs/onboarding.md`: aggiunti allo Scope e aggiornati dopo la conferma dell'utente (2026-12-30), che ha chiesto anche il commit sul branch.
- ⚠️ Divergenza (verifica isolata del 2026-12-30), corretta: riconferma doppia del livello senza data di nascita, messaggio errato nell'analisi di oggi, scala del grafico settimanale, testo di «Moderato», elenco macro duplicato nel confronto ricette, più tipi per file, form azzerati al salvataggio della data di nascita.

### Perimetro negativo
- Non toccherò: `SciaudoneFormula.cs`, schede già salvate, totali e snapshot del diario, app Android, server MCP, `briefs/`.
- Fuori da questo piano: ricalibrazione automatica del dispendio su peso e diario reali (servono 2–3 settimane di dati), obiettivo di aumento di peso.
- Nessun commit, push o rilascio senza richiesta.

## Fasi

Serie: 1→2→3 (schema e contratti). Poi 4 (backend) e 5 (frontend delle barre) in parallelo: file disgiunti, build solo dopo l'integrazione. Rilasci possibili dopo la 6 e dopo la 10.

### Fase 1: Migration dello storico dell'obiettivo
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sessione
- **Precondizione**: branch scelto; schema di `NutritionalTargets` confermato in sola lettura; backup del database fatto o rifiutato esplicitamente dall'utente
- **File**: `schema-migrations/2026-12-30_target-history-fiber.sql`
- **Operazione**: CREATE + esecuzione
- **Azione**: script idempotente: `ValidFrom` (backfill 0001-01-01, poi NOT NULL), `FiberTarget DECIMAL(6,1) NULL` (backfill dalla scheda via `SourceCardId`), nuovo UNIQUE, rimozione di `UQ_NutritionalTargets_UserId`, DOWN commentato
- **Tool ammessi**: db-schema (sola lettura), sqlcmd
- **Verifica passo**: seconda esecuzione senza errori; numero di righe invariato
- **Su divergenza**: STOP

### Fase 2: Obiettivo per giorno, fibre e range nel backend
- **Stato**: [x]
- **Dipende da**: 1
- **Modello**: sessione
- **Precondizione**: Fase 1 [x]
- **File**: `NutritionalTarget.cs` e configurazione, `NutritionalTargetService.cs`, `TargetRangeCalculator.cs`, `DiaryService.cs`, `DiaryModels.cs`, `NutritionalTargetDto.cs`, `SetNutritionalTargetDtoValidator.cs`, `NutritionalTargetEndpoints.cs`
- **Operazione**: CREATE, EDIT
- **Azione**: obiettivo valido alla data richiesta (T2), fibre, `Ranges` secondo N5, obiettivo per giorno nelle risposte multi-giorno con una sola query
- **Tool ammessi**: nessuno
- **Verifica passo**: build exit 0; test: due obiettivi con date diverse → ogni giorno riceve il proprio
- **Su divergenza**: STOP

### Fase 3: Data di nascita validata
- **Stato**: [x]
- **Dipende da**: 2
- **Modello**: sessione
- **Precondizione**: Fase 2 [x]
- **File**: validatore nuovo, `AuthEndpoints.cs`, `AuthService.cs`, `Program.cs`
- **Operazione**: CREATE, EDIT
- **Azione**: rifiuta date future ed età fuori da 18–100 con `ValidationProblem`
- **Tool ammessi**: nessuno
- **Verifica passo**: test su 0001-01-01, data futura, 17 anni, 18 anni
- **Su divergenza**: STOP

### Fase 4: Scheda energetica nel backend
- **Stato**: [x]
- **Dipende da**: 3
- **Modello**: sessione
- **Precondizione**: Fase 3 [x]
- **File**: `2026-12-30_energy-cards.sql`, `EnergyCard.cs`, configurazione e DbSet, `EnergyFormula.cs`, `WeightForecast.cs`, `EnergyCardService.cs`, `UserProfileService.cs`, `NutritionalTargetService.cs`, endpoint, validatori, DTO, `Program.cs`
- **Operazione**: CREATE, EDIT + esecuzione dello script
- **Azione**: tabella T1 e FK `SourceEnergyCardId`; calcolo N1–N4, N6, N7; scheda corrente, cambio di ritmo, «usa come obiettivo» e pesata rapida (T5); Sciaudone continua a generarsi
- **Tool ammessi**: sqlcmd
- **Verifica passo**: test: uomo, 85 kg, ideale 80, 179 cm, 40 anni, moderato, −20% → BMR 1773,75 · TDEE 2438,9 · 1951,1 kcal · P 160 · G 64 · Fibre 29,3 · C 169,1
- **Su divergenza**: STOP

### Fase 5: Barre con range e fibre
- **Stato**: [x]
- **Dipende da**: 3
- **Modello**: sessione
- **Precondizione**: contratti della Fase 2 stabili
- **File**: tema, `ProgressBar.vue`, `MacroProgress.vue`, `dayMacros.ts`, `diaryAnalysis.ts` e tutti i consumatori in Scope
- **Operazione**: EDIT
- **Azione**: scala 0–150% con due tacche (fibre: una), elenco macro unico nell'ordine U5, colore delle fibre distinto e con contrasto verificato, range e stato in testo e `aria-valuetext`, «sotto» solo per i giorni conclusi
- **Tool ammessi**: nessuno
- **Verifica passo**: `npm run type-check` ed eslint senza `--fix` exit 0; nessun elenco macro duplicato
- **Su divergenza**: STOP

### Fase 6: Integrazione e prova del diario
- **Stato**: [x]
- **Dipende da**: 4, 5
- **Modello**: sessione
- **Precondizione**: Fasi 4 e 5 [x]
- **File**: —
- **Operazione**: comandi
- **Azione**: build, test e prova nel browser di diario, dashboard, analisi e simulazioni, tema chiaro e scuro, anche a larghezza da telefono
- **Tool ammessi**: nessuno
- **Verifica passo**: exit 0 citati; valori sotto, dentro e sopra il range mostrati correttamente
- **Su divergenza**: STOP

### Fase 7: Pagina Profilo — misurazione, scheda, data di nascita
- **Stato**: [x]
- **Dipende da**: 6
- **Modello**: sessione
- **Precondizione**: Fase 6 [x]
- **File**: `UserProfileView.vue`, `EnergyCardPanel.vue`, `ActivityLevelPicker.vue`, `BirthdateForm.vue`, `SciaudoneCardPanel.vue`, client API e interfacce
- **Operazione**: CREATE, EDIT
- **Azione**: livelli con i testi approvati e richiesta di riconferma una volta; scelta del ritmo; scheda nuova con dispendio, deficit e previsione; Sciaudone in un riquadro «Confronta» chiuso; fibre nel form dell'obiettivo; data di nascita nel tab «Profilo e dispositivi» e, se manca, invito al posto della scheda
- **Tool ammessi**: nessuno
- **Verifica passo**: type-check ed eslint exit 0; senza data di nascita nessuna scheda e invito visibile
- **Su divergenza**: STOP

### Fase 8: Progressi
- **Stato**: [x]
- **Dipende da**: 7
- **Modello**: sessione
- **Precondizione**: Fase 7 [x]
- **File**: `WeightProgressPanel.vue`, `QuickWeightForm.vue`, `UserProfileView.vue`, `DashboardView.vue`, `userProfile.api.ts`
- **Operazione**: CREATE, EDIT
- **Azione**: tab «Progressi»: pesate come punti, media mobile a 7 giorni come linea principale, peso ideale tratteggiato, previsione come banda, tabella alternativa; «Registra peso» in Profilo e dashboard; proposta «Aggiorna / Mantieni» se il nuovo calcolo si scosta oltre 50 kcal
- **Tool ammessi**: nessuno
- **Verifica passo**: con 0, 1 e più pesate la pagina è corretta; la pesata conserva altezza, sesso, attività e peso ideale
- **Su divergenza**: STOP

### Fase 9: Riallinea i documenti al codice
- **Stato**: [x]
- **Dipende da**: 8
- **Modello**: sessione
- **Precondizione**: Fase 8 [x]
- **File**: documenti in Scope
- **Operazione**: EDIT
- **Azione**: formule, endpoint, storico dell'obiettivo e range, footer secondo doc-versioning
- **Tool ammessi**: nessuno
- **Verifica passo**: ogni affermazione nuova ha riscontro nel codice
- **Su divergenza**: STOP

### Fase 10: Verifica finale
- **Stato**: [x]
- **Dipende da**: 9
- **Modello**: opus (`/dr-verify-plan`, contesto isolato)
- **Precondizione**: Fasi 1–9 [x]
- **File**: —
- **Operazione**: comandi
- **Azione**: build, test, `dotnet format Dr.NutrizioNino.sln --verify-no-changes`, lint, type-check, controllo del fine riga, verifica isolata
- **Tool ammessi**: nessuno
- **Verifica passo**: exit 0 citati
- **Su divergenza**: STOP

## Criteri di verifica finale
- [x] Il caso di prova della Fase 4 dà i valori attesi; peso attuale ≤ ideale → deficit 0
- [x] Cambiare l'obiettivo oggi non altera il confronto dei giorni passati
- [x] Cinque barre nell'ordine U5 in diario, dashboard, analisi e simulazioni, con tacche visibili e nessun rosso/verde
- [x] Data di nascita modificabile in «Profilo e dispositivi»; valori non validi rifiutati dal server
- [x] Livelli di attività con descrizione sempre visibile
- [x] Previsione mostrata come intervallo, con dicitura di stima generica
- [x] Pesata rapida con un solo campo, senza perdita degli altri dati e senza cambio automatico dell'obiettivo
- [x] Schede Sciaudone storiche invariate
- [x] Lint, type-check, build e test exit 0; fine riga pulito; documenti allineati
