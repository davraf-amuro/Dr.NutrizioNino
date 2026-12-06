# Piano: import pizze in NutrizioNino (alimenti + ricette) e tool MCP `create_recipe`
Data: 2026-12-06
Stato: IN CORSO (approvato dall'utente il 2026-12-06)
Branch: plan/import-pizze (da `master`)

## Obiettivo
Importare 34 pizze (35 meno "Ciccio") (unione delle liste di giuseppe_healthy IG/Pinterest e cena_una_volta IG) in Dr.NutrizioNino:
- come **ricette** (ingredienti generici + grammi, nutrienti calcolati dal server);
- come **alimenti** (valori per 100 g, presi dalla ricetta calcolata, per coerenza).

Le fonti social danno solo kcal per pizza intera (divergenti: Margherita 890 vs 700). Scelta utente: nutrienti **ricostruiti da ingredienti** con valori CREA/BDA, definiti dalla skill `nutrizionista`; le kcal social restano solo controllo di plausibilità.
L'MCP non sa creare ricette → scelta utente: **nuovi tool MCP** che riusano `RecipeService`.

## Scope
### File da modificare
- `src/Dr.NutrizioNino.Api/Mcp/NutrizioNinoTools.cs` — tool `find_similar_recipes`, `get_recipe`, `create_recipe`; `ServerInstructions` aggiornate
- `src/Dr.NutrizioNino.Api/Validators/CreateRecipeToolRequestValidator.cs` (nuovo) + registrazione in `Program.cs` — nome 1-50, 1-100 ingredienti, FoodId non vuoti/non duplicati, grammi >0 ≤9999,99, peso cotto opzionale >0 (stesse regole di `UpdateRecipeRequestValidator`)
- `src/Dr.NutrizioNino.Api/Infrastructure/DrRepository.Recipe.cs` + `RecipeService.cs` — ricerca nomi simili ricette (stesso schema di `GetSimilarFoodNamesAsync`)
- `test/Dr.NutrizioNino.Api.IntegrationTest/CreateRecipeToolValidatorTest.cs` (nuovo)
- `docs/endpoint-mcp.md`, `docs/card-Dr.NutrizioNino.Api.md` — tool, flusso, errori
- `.ai/plans/2026-12-06-import-pizze/` — piano, dataset del nutrizionista
- Dati: scritture nel DB via MCP (ingredienti, ricette, alimenti pizza)

### Perimetro negativo
Non tocco: endpoint REST ricette (incluso il messaggio 409 "alimento" errato: lo segnalo, fuori scope), frontend Vue, app Android, photodrop, schema DB, alimenti esistenti (riuso solo "Olio extra vergine d'oliva" Montanetto se il nutrizionista lo approva). Nessun commit/push senza richiesta.

## Design tool MCP
- `find_similar_recipes(query)` — fino a 8 ricette con nome simile (anti-duplicato).
- `get_recipe(recipeId)` — `RecipeDetailDto` (ingredienti, peso, nutrienti totali) per la rilettura.
- `create_recipe(name, ingredients[{foodId, grams}], cookedWeightGrams?)` — valida, controlla nome duplicato, crea con owner `Mcp:OwnerId` (`IOptions<McpOptions>`), poi se `cookedWeightGrams` è dato riscala il peso con `RecipeService.UpdateWeightAsync(id, w, recalculate:false)` (gestisce l'acqua evaporata in cottura: nutrienti totali invariati, per 100 g corretti). Errori del service → `McpException`. Conferma utente imposta dalle `ServerInstructions` (i valori sono calcolati dal server, non letti da etichetta: niente token).

## Fasi
### Fase 1: Dataset nutrizionista
- **Stato**: [ ] bozza pronta (metodo, 36 ingredienti, 35 composizioni)
- **Bozza (skill `nutrizionista`)**: impasto 250 g (pizza tonda da pizzeria 30-32 cm), mozzarella 100 g, passata 70 g, EVO 5 g → Margherita ≈ 850 kcal (social: 890 / 700). Ingredienti **crudi** in grammi crudi, un solo alimento "Impasto pizza crudo" (farina 00, acqua, sale, lievito, olio); peso cotto con coefficienti di resa (impasto 0,88, mozzarella 0,85, passata 0,75, verdure/funghi 0,70, salumi 0,75-0,90, pesce 0,95). Riuso "Olio extra vergine d'oliva" (Montanetto).
- **Azione**:
  1. Verifica online di **ogni** valore ingrediente su CREA (alimentinutrizione.it) / BDA IEO (anche via Chrome se servono pagine dinamiche); i valori non verificabili restano `uncertain` → avviso in pagina Problemi
  2. Script Python (scratchpad) che calcola totali, peso cotto, per 100 g, controlli (kcal vs 4C+4P+9G+2F, sale, "di cui" ≤ totale), confronto con le fonti social
  3. Scrive `.ai/plans/2026-12-06-import-pizze/nutrizionista.md` (tabelle + JSON)
- **Versioni dichiarate** (nomi ambigui): Deliziosa = cotto+funghi+carciofini; Contadina = salsiccia+funghi+verdure; Principessa = cotto+panna+funghi; Crudaiola = pomodorini+rucola+grana; Siciliana = acciughe+olive+capperi+cipolla. **Ciccio esclusa** (non identificabile) salvo tua indicazione della composizione → 34 pizze.
- **Verifica**: ti mostro la tabella sintetica (pizza · peso cotto · kcal intera · kcal/100 g · kcal social) prima di ogni scrittura nel DB

### Fase 2: Tool MCP + test + doc
- **Stato**: [x] — build 0 errori; `dotnet test` 193/193; `dotnet format` api e test exit 0; validatore `McpCreateRecipeRequestValidator` riusa `UpdateRecipeRequestValidator`; doc endpoint-mcp v1.4, card v1.3, README
- **Azione**: codice come da Scope/Design
- **Verifica**: `dotnet build`, `dotnet test test/Dr.NutrizioNino.Api.IntegrationTest`, `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes` → exit 0

### Fase 3: Deploy locale API
- **Stato**: [ ]
- **Azione**: `docker compose up -d --build api`; riconnessione MCP `nutrizionino`
- **Verifica**: i 3 nuovi tool compaiono e `find_similar_recipes("pizza")` risponde

### Fase 4: Import ingredienti (alimenti)
- **Stato**: [ ]
- **Azione**: `preview_food` per ogni ingrediente (per100, nessuna marca, categoria adatta), elenco compatto numerato, **una conferma cumulativa**, poi `create_food` con stesso `batchId`
- **Verifica**: `get_food` su ognuno = valori del dataset

### Fase 5: Import ricette pizza
- **Stato**: [ ]
- **Azione**: elenco compatto (nome, peso, kcal intera, kcal/100 g), conferma, `create_recipe` per ogni pizza con `cookedWeightGrams`
- **Verifica**: `get_recipe` → kcal entro ±2% del dataset

### Fase 6: Import pizze come alimenti
- **Stato**: [ ]
- **Azione**: `preview_food` con i valori per 100 g ricavati dalla ricetta salvata (7 UE + fibre), categoria "Prodotti da forno", stesso nome della ricetta (es. "Pizza Margherita"); conferma cumulativa; `create_food`
- **Verifica**: `get_food` = ricetta/peso×100; `list_food_issues(batchId)` per il riepilogo

## Criteri di verifica finale
- [ ] Build, test, format exit 0
- [ ] Tool MCP nuovi funzionanti in locale
- [ ] Ogni pizza presente come ricetta e come alimento, valori coerenti fra loro e col dataset
- [ ] Ingredienti senza avvisi aperti non motivati
- [ ] Doc `endpoint-mcp.md` e card aggiornate
- [ ] Nessun commit eseguito senza richiesta

### Documenti che descrivono il sistema
`docs/endpoint-mcp.md`, `docs/card-Dr.NutrizioNino.Api.md` (conteggio tool), `README.md` se cita MCP solo per alimenti.

## Note
- Dopo l'approvazione copio questo piano in `.ai/plans/2026-12-06-import-pizze/plan.md` (regola di progetto).
- Bug segnalato, fuori scope: `RecipeEndpoints.cs:99` dice "Esiste già un **alimento**" per una ricetta duplicata.
- Esecuzione: Fase 1 (dati) e Fase 2 (codice) toccano file disgiunti → in parallelo (sub-agente per la Fase 1, io sulla Fase 2).
- Piano `2026-12-05-audit-fix-sync` ancora IN CORSO sul branch corrente con modifiche non committate al suo plan.md: non lo tocco; il nuovo branch parte da `master`.
