# Piano: Alimenti e ricette, griglie caricate solo dopo un filtro

Stato: COMPLETATO
Branch: master (richiesta dell'utente: «falla su main»; il branch principale è `master`)
Data: 2026-12-29

## Obiettivo
Le pagine `/foods` e `/recipes` non caricano più la griglia all'apertura: la caricano solo quando c'è un filtro, e il filtro lo applica il backend.
- **Alimenti**: filtri per nome, marca, categorie e supermercati, più un pulsante «Filtra» che lancia la ricerca.
- **Ricette**: solo la ricerca per nome. Parte da sola mezzo secondo dopo l'ultima battuta, con almeno 3 caratteri.

## Scope
- `src/Dr.NutrizioNino.Api/Infrastructure/DrRepository.Food.cs`: `GetFoodsDashboardAsync` accetta anche i filtri su marche, categorie e supermercati. Valori diversi nello stesso filtro sono in OR, filtri diversi in AND; marche, categorie e supermercati si filtrano con sottoquery su `Foods`, `FoodCategories` e `FoodSupermarkets`, quindi la vista non cambia.
- `src/Dr.NutrizioNino.Api/Infrastructure/DrRepository.Recipe.cs`: `GetRecipesDashboardAsync(string? name)` con LIKE e ordinamento per nome.
- `src/Dr.NutrizioNino.Api/Services/FoodService.cs`, `RecipeService.cs`: passano i filtri.
- `src/Dr.NutrizioNino.Api/Endpoints/FoodEndpoints.cs`: `GET dashboard?name=&brandIds=&categoryIds=&supermarketIds=` con validatore; la lista vuota risponde 200 `[]` e non più 404 (con un filtro, nessun risultato è un esito normale).
- `src/Dr.NutrizioNino.Api/Endpoints/RecipeEndpoints.cs`: `GET dashboard?name=` con validatore.
- Nuovi `Validators/FoodDashboardFilterValidator.cs` e `RecipeDashboardFilterValidator.cs`, con i record dei filtri in `Dr.NutrizioNino.Models/Dto`. Regole: nome lungo al massimo quanto `Food.Name`, al massimo 50 id per lista. Si registrano in `Program.cs`.
- FE `modules/foods/api/foods.api.ts` e `modules/recipes/api/recipes.api.ts`: parametri opzionali. Senza parametri restituiscono tutto come oggi, quindi il builder delle ricette, le simulazioni e il confronto ricette non cambiano.
- FE `modules/foods/composables/useFoods.ts`: `searchFoods(filter)`, `hasSearched`, niente cache del dashboard (la cache per filtro sarebbe incoerente dopo una creazione o una modifica).
- FE `modules/recipes/composables/useRecipes.ts`: `searchRecipes(name)`; dopo creazione, modifica, clonazione o eliminazione la ricerca corrente si ripete.
- FE `components/Foods/FoodsList.vue`: barra filtri con nome, marche, categorie e supermercati (n-select multipli filtrabili) e il pulsante «Filtra», disattivato finché non c'è almeno un criterio; si attiva anche con Invio nel campo nome. Prima della ricerca la griglia mostra «Imposta un filtro e premi Filtra»; la ricerca locale lato client sparisce.
- FE `components/Recipes/RecipesList.vue`: input con debounce di 500 ms e minimo 3 caratteri (costanti nominate); sotto i 3 caratteri compare un suggerimento e la griglia si svuota.
- FE `views/FoodsView.vue`, `views/RecipesView.vue`: niente caricamento della griglia in `onMounted`. Le lookup si caricano ancora, servono ai filtri. Un alimento appena creato o clonato viene aggiunto alla griglia come oggi.
- `docs/endpoint-*.md`: se esistono le pagine di foods e recipes dashboard, si aggiornano i parametri.

## Perimetro negativo
Vista SQL `Foods_Dashboard`, schema DB, MCP `nutrizionino`, app Android, `DailySimulationDetail`, `RecipeComparisonView`, picker del builder ricette: non si toccano. Nessun rilascio Docker né tag (non richiesti).

## Fasi
### Fase 1: Backend: filtri su dashboard di alimenti e ricette, validatori
- **Dipende da**: —
- **Modello**: claude-opus-5-5
- **Stato**: [x]

### Fase 2: Frontend: API, composable, liste e viste
- **Dipende da**: Fase 1 (contratto dei parametri)
- **Modello**: claude-opus-5-5
- **Stato**: [x]

### Fase 3: Gate e commit su master
- `dotnet build -c Release` e `dotnet test`, `dotnet format Dr.NutrizioNino.sln --verify-no-changes`, `npm run lint`, `npm run type-check`, controllo fine riga, commit su master. Push solo se lo chiedi.
- **Stato**: [x]

## Criteri di verifica finale
- [x] `/foods` e `/recipes` all'apertura non chiamano `GET .../dashboard`
- [x] Alimenti: Filtra disattivato senza criteri; i filtri arrivano al backend come query string
- [x] Ricette: la chiamata parte solo con almeno 3 caratteri, 500 ms dopo l'ultima battuta
- [x] Builder ricette, simulazioni e confronto ricette funzionano come prima
- [x] Gate: exit 0 citati

## Esito
- Variazione: i record dei filtri stanno in `src/Dr.NutrizioNino.Api/Models/DashboardFilterModels.cs` (accanto a `DiaryDaysQuery`) e non in `Dr.NutrizioNino.Models/Dto`, perché sono query string dell'API e non DTO condivisi. I validatori sono in `Validators/DashboardFilterValidators.cs`.
- Verifica con curl sull'API in Release (porta 5199, DB locale): nome, marca (2 marche in OR: 1+1 → 2), categoria e supermercato (in AND: 14 e 1 → 0), nessuna corrispondenza → `200 []`, nome di 60 caratteri → `400`.
- Senza parametri gli endpoint restituiscono ancora tutto (1009 alimenti, 43 ricette): builder ricette, simulazioni e confronto ricette chiamano le API senza filtri e non cambiano.
- Gate: `dotnet build -c Release` 0 errori; `dotnet test -c Release` 324/324; `dotnet format Dr.NutrizioNino.sln --verify-no-changes` exit 0; `npm run lint` exit 0; `npm run type-check` exit 0.
