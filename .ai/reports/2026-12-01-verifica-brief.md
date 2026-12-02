# Verifica dei brief in `briefs/`

Data: 2026-12-01 (sola lettura del codice; nessun brief o piano modificato)

Legenda esiti: FATTA, PARZIALE, NON FATTA, SUPERATA.
I percorsi SPA sono relativi a `src/Dr.NutrizioNino.WebVue/src/`, quelli API a `src/Dr.NutrizioNino.Api/`.

## 1. briefs/20260406-01.md

| Richiesta | Esito | Prova |
|---|---|---|
| Dettaglio piatti (ora ricette): nutrienti ordinati come nella maschera food | FATTA | `components/Recipes/RecipeNutritionPreview.vue:20,29` usa `sortNutrients`, lo stesso helper di `components/Foods/FoodDetail.vue:216,332` (`core/utils/sortNutrients.ts`: per `positionOrder`, 0 in fondo). Il DTO ricetta porta `positionOrder` (`Interfaces/recipes/RecipeDetailDto.ts:4`; `Infrastructure/DrRepository.Recipe.cs:59-60`). Rinomina piatti->ricette: piano `2026-08-15-dish-to-recipe-rename` COMPLETATO. |
| Diario alimentare: registrazione | PARZIALE | Piano `2026-12-01-alimenti-foto-e-diario` (Stato IN CORSO, fasi 0-7 `[x]`, prova da telefono aperta in Fase 8). Tabella `FoodDiaryEntries` (`schema-migrations/2026-12-01_food-issues-and-diary.sql`), entity `Infrastructure/Models/FoodDiaryEntry.cs`, endpoint `Endpoints/DiaryEndpoints.cs` (GET :24, totals :36, unresolved :48, POST entries :60, PUT :98, DELETE :139), pagina `views/DiaryView.vue`. |
| Ogni utente vede solo il suo diario | FATTA | Tutte le operazioni filtrano per `userId`: `Services/DiaryService.cs:23,31,66-68,116,127,134`. |
| Giornata con un nome, creata dall'utente | NON FATTA | Il diario ha un giorno (`DateOnly day`, `DiaryEndpoints.cs:24`), non una "giornata" con nome come `DailySimulation`. Il piano 2026-12-01 non lo prevede. |
| Sotto-sezioni (colazione, pranzo, spuntino, merenda...) | FATTA | `FoodDiaryEntry.SectionId` (`FoodDiaryEntry.cs:15`) verso `DailySimulationSection`; la pagina Diario raggruppa per sezione (piano, Fase 4). |
| Aggiungere sia piatti (ricette) sia singoli alimenti | PARZIALE | Solo alimenti: `FoodDiaryEntry` ha `FoodId`/`FoodName`/`Grams`, nessun `RecipeId` (`FoodDiaryEntry.cs`; nessun riferimento a Recipe in `Services/DiaryService.cs`). Le ricette non entrano nel diario. |
| Ogni asset copiato, non referenziato (storico immutabile) | SUPERATA | Il piano 2026-12-01 decide esplicitamente "nessuno snapshot": totali da VIEW `vw_DiaryDailyTotals` su `FoodsNutrients`; si copia solo `FoodName`. Decisione warroom (1 utente; la correzione di un alimento corregge il diario). Da riconfermare con l'utente se il requisito storico resta voluto. |
| CRUD completo delle giornate | PARZIALE | CRUD sulle voci (POST/PUT/DELETE, `DiaryEndpoints.cs:60,98,139`); non esiste la "giornata" come entità da creare/rinominare/eliminare. |
| Funzione "confronta" tra giornate | NON FATTA | Nessun riferimento a confronto in `views/DiaryView.vue` e `components/Diary/`. (Esiste solo per simulazioni, `DailySimulationCompareModal.vue`, e per ricette, `RecipeComparisonView.vue`.) |
| Usare i server MCP per progettare il DB | FATTA (processo) | Non verificabile dal codice; schema presente e applicato (piano, Fase 1, sqlcmd). |
| Esempi/proposte di progettazione della sezione | FATTA | Warroom del 2026-12-01 riassunto nel piano (tabella Decisioni). |

## 2. briefs/20260409-01.md e briefs/20260409-01-plan.md

Il file `-plan.md` è il piano di esecuzione del brief (5 commit); le sue richieste coincidono con le caselle del brief. Nessuna casella `[ ]` del brief è stata spuntata, ma il codice le soddisfa quasi tutte.

| Richiesta | Esito | Prova |
|---|---|---|
| Dropdown "Cerca": elimina Alimento/Piatto, lista unica | FATTA | `components/DailySimulations/DailySimulationDetail.vue:21-30` e `combinedOptions` (chiavi `food:`/`recipe:`). |
| Quantità: unità di misura dell'elemento scelto | FATTA | `DailySimulationDetail.vue:33` (label `Quantità (${selectedUnit ?? 'g'})`), `selectedUnit` da `combinedOptions[].unit` (abbreviazione). |
| Layout: Cerca e Quantità sulla stessa riga, Quantità piccola | PARZIALE | Stessa riga in `n-grid :cols=2` (`DailySimulationDetail.vue:15-42`), ma ciascuno occupa metà larghezza e l'input è `width: 100%` (riga 39): non è un campo "piccolo". Cosmetico. |
| Sezione ordinata per `ordine`, non per nome | FATTA | `modules/sectionConfigs/composables/useSectionConfigs.ts:17` (`sort` su `displayOrder`). |
| Titolo browser "DrNutrizioNino" | FATTA | `src/Dr.NutrizioNino.WebVue/index.html:7`. |
| Nutrienti a 3 decimali | FATTA | `core/utils/formatNutrient.ts:1-2` (`decimals = 3`), usato in `DailySimulationDetail.vue:111-135` e `DailySimulationCompareModal.vue:56,95,102`. Piano `2026-07-14-sale-precisione-3-decimali`. |
| Incolla immagine, compila nutrienti (LLM vision) | FATTA | `Endpoints/FoodVisionMapping.cs:23`, `Services/VisionExtractionService.cs`, UI in `components/Foods/FoodDetail.vue` (~110-180). Piani giugno 2026 (`2026-06-19-multi-provider-llm`, `2026-06-20-vision-*`, `2026-06-28-vision-*`). |
| Riconciliazione nutrienti sconosciuti (nuovo o mappa a esistente) | FATTA | `components/Foods/ExtractionReconciliation.vue` (usato in `FoodDetail.vue:178`); alias `schema-migrations/2026-06-19_nutrient-alias.sql`; piano `2026-06-28-vision-nutrient-reconciliation`. |
| Unità canonica per nutriente, conversione all'inserimento | SUPERATA (realizzata in altra forma) | La colonna `Nutrients.UnitaMisura` (`2026-04-09_nutrient-canonical-uom.sql`) è stata rimossa (`2026-06-28_drop-nutrient-unitamisura.sql`, violava la 3NF): l'unità canonica è `DefaultUnitOfMeasureId`; conversioni in `Services/UnitConversionService.cs` e tabella `UnitConversions` (`2026-06-20_unit-conversions.sql`); `Services/FoodDraftService.cs` le usa. |
| UI mostra la conversione effettuata | FATTA | `FoodDetail.vue:172-174` ("Conversioni: ..."). |
| Rate limiting vision (3/min) e cache estrazioni (piano, commit 4) | FATTA | `Program.cs` policy `vision` con `PermitLimit = 3` (blocco `AddRateLimiter`, ~riga 197-207), `FoodVisionMapping.cs:51`; tabella `NutrientExtractionCache` (`2026-04-09_nutrient-extraction-cache.sql`, `Infrastructure/Models/NutrientExtractionCache.cs`). |
| Grafico: default Energia, Grassi, Carboidrati, Fibre, Proteine | FATTA | `components/DailySimulations/DailySimulationChart.vue:70` (`DEFAULT_NUTRIENTS`). |
| Grafico: scelta nutrienti per utente salvata a DB | FATTA | `Endpoints/UserPreferencesMapping.cs:25,48`, colonna `NutrientChartPreferences` (`Infrastructure/Models/ApplicationUser.cs`, `schema-migrations/2026-04-09_user-chart-preferences.sql`), client `modules/userPreferences/api/userPreferences.api.ts`, uso in `DailySimulationChart.vue`. |

## 3. briefs/20260410-01-md (maschera UserProfileEntries)

| Richiesta | Esito | Prova |
|---|---|---|
| Maschera per registrare un record quando l'utente vuole | FATTA | `views/UserProfileView.vue:46-55,100-113` (form misurazione, `addProfileEntry`), endpoint `POST api/v1/users/me/profile` (`Endpoints/UserProfileEndpoints.cs:43`), validator `Validators/AddProfileEntryRequestValidator.cs` (piano `2026-08-16-scheda-sciaudone`). |
| Il record può essere modificato in ogni momento | NON FATTA | Nessun `MapPut`/`MapDelete` in `UserProfileEndpoints.cs` (solo GET `/` storico :22, GET `current` :32, POST :43). L'UI precarica l'ultima misurazione (`UserProfileView.vue:78-86`) ma ogni salvataggio crea una nuova riga; l'elenco storico delle misurazioni non è mostrato nella UI (esiste solo lo storico schede, `userProfile.api.ts:38-40`). Mancano: PUT/DELETE e un elenco storico con modifica nella SPA. |

## 4. briefs/20260720-01.md (fabbisogno personale e soglie)

| Richiesta | Esito | Prova |
|---|---|---|
| Fabbisogno personale kcal, carboidrati, proteine, grassi nel profilo | FATTA | Piano `2026-07-21-fabbisogno-personale` COMPLETATO. Tabella `NutritionalTargets` (`schema-migrations/2026-07-21_nutritional-targets.sql`), `Endpoints/NutritionalTargetEndpoints.cs:23`, form in `views/UserProfileView.vue:37-44,69-76`. |
| Nessuno storico, valore corrente unico, vale anche per giornate passate | FATTA | Una sola riga per utente (piano, decisione "NO storicizzazione"); le simulazioni leggono sempre il target corrente (`DailySimulationDetail.vue`, `getMyNutritionalTarget`). |
| Griglia: dopo il totale giornata riga con % del fabbisogno | FATTA | `DailySimulationDetail.vue:141-150` (riga "% Fabbisogno", `targetPercent` :348) con CTA se non impostato. |
| Grafico: soglia per vedere se si raggiunge il livello | FATTA | `DailySimulationChart.vue:39,47` (`chartjs-plugin-annotation`), mapping condiviso `modules/nutritionalTarget/targetMapping.ts`. |
| "Magari successivamente altri" nutrienti | NON FATTA (facoltativa) | Il target ha solo 4 campi fissi; il brief lo dice "magari successivamente". |

Relazione con la scheda Sciaudone (`briefs/20260816-02.md`, piano `2026-08-16-scheda-sciaudone` COMPLETATO 2026-11-26): sono due funzioni distinte e complementari. Il fabbisogno è un input dichiarato dall'utente (tabella `NutritionalTargets`, senza storico); la scheda Sciaudone è un calcolo da peso e peso ideale, con storico (`SciaudoneCards`, `Helpers/SciaudoneFormula.cs`), che produce kcal, proteine, grassi, fibre, carboidrati. Nessuna integrazione automatica: la scheda NON precompila né alimenta il fabbisogno e le simulazioni leggono solo `NutritionalTargets`. Possibile follow-up (non richiesto dai brief): pulsante "Usa la scheda come fabbisogno". Il piano del fabbisogno non cita la Sciaudone: nessuna sovrapposizione né conflitto.

## 5. Controlli rapidi

| Brief | Esito | Prova |
|---|---|---|
| 20260406-02.md | FATTA (dichiarato). Le due voci "da fare" sono coperte: dipendenze npm/NuGet SUPERATE dai piani `2026-11-26-aggiornamento-net11-npm`, `2026-12-01-npm-update-minor`, `2026-12-01-nuget-update-net11`; gap backend in `docs/architecture-backend-findings.md` non verificati in questo giro. | piani citati |
| 20260619-01.md (Ollama, multi-provider, scelta LLM, Rivaluta, cronometro, Annulla) | FATTA | Piano `2026-06-19-multi-provider-llm`; `FoodDetail.vue:110` (`LlmProviderSelect`), `:133` Rivaluta, `:149-153` cronometro e Annulla, `:404` `useExtractionTimer`; `Program.cs:182,191` provider Ollama. |
| 20260713-01.md (estrazione da etichetta: alimento esistente, UoM per nome o sigla, colonna 100 g) | FATTA | Piani `2026-07-14-foods-similar-name-suggestions`, `2026-06-28-vision-nutrient-reconciliation`, `2026-06-28-vision-etichetta-non-riconosciuta`; `FoodDetail.vue:510` (UoM creata dalla riconciliazione). Verifica puntuale dei singoli punti non fatta in profondità. |
| 20260816-01.md (confronto 3 ricette) | FATTA | Piano `2026-08-16-confronto-ricette` COMPLETATO; `views/RecipeComparisonView.vue`, `components/Recipes/RecipeComparisonTable.vue`, `modules/recipes/composables/useRecipeComparison.ts`. |
| 20260816-02.md (scheda Sciaudone) | FATTA | Piano `2026-08-16-scheda-sciaudone` COMPLETATO (nota del piano: casi autenticati 400/404/storico/peso mancante verificati solo nel codice). |
| 2020620-ollama.txt | SUPERATA / non è un brief | Output JSON di prova di Ollama (nutrienti con `confidenceScore`), nessuna richiesta. |
| 20261201-01.md | Non toccato (come richiesto). | |

## Lavoro ancora aperto

Candidati a piani nuovi:
1. Profilo utente (`20260410-01-md`): modificare/eliminare una misurazione `UserProfileEntries` (PUT/DELETE e elenco storico misurazioni con modifica nella SPA). NON FATTA.
2. Diario (`20260406-01`): confronto tra giornate del diario. NON FATTA.
3. Diario (`20260406-01`): inserire ricette (non solo alimenti) nelle voci. PARZIALE.
4. Diario (`20260406-01`): "giornata" con nome e CRUD completo (oggi solo giorno + voci). PARZIALE; da decidere con l'utente se il modello a giorno basta.
5. Diario (`20260406-01`): storico immutabile (copia dei valori nutrizionali). Oggi SUPERATO da una decisione del piano 2026-12-01 (nessuno snapshot): serve conferma esplicita dell'utente.
6. Piano `2026-12-01-alimenti-foto-e-diario` ancora IN CORSO: prove end-to-end da telefono (Fase 8, due caselle `[ ]`) e consegna manuale dell'APK.
7. Minore (`20260409-01`): campo Quantità "piccolo" nel form Aggiungi voce delle simulazioni. PARZIALE, cosmetico.
8. Facoltativo (`20260720-01`): ulteriori nutrienti nel fabbisogno; eventuale collegamento Sciaudone verso fabbisogno.
9. Fuori brief: gap backend residui in `docs/architecture-backend-findings.md` (richiamati da `20260406-02`), non verificati qui.

## Archiviabili

Brief interamente fatti o superati (nessun lavoro residuo rilevante):
- `briefs/20260406-02.md`
- `briefs/20260409-01.md` e `briefs/20260409-01-plan.md` (resta solo il punto cosmetico 7; unità canonica realizzata in altra forma)
- `briefs/20260619-01.md`
- `briefs/20260713-01.md`
- `briefs/20260720-01.md` (restano solo le estensioni facoltative del punto 8)
- `briefs/20260816-01.md`
- `briefs/20260816-02.md`
- `briefs/2020620-ollama.txt` (output di prova, non un brief)

Da NON archiviare: `briefs/20260406-01.md` (diario incompleto; la correzione dell'ordine nutrienti è però fatta), `briefs/20260410-01-md` (modifica record non fatta), `briefs/20261201-01.md` (non esaminato).
