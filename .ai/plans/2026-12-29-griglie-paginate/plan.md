# Piano: alimenti e ricette precaricati, paginati nel backend (15 per pagina)

Stato: COMPLETATO
Branch: master (come le due modifiche precedenti, 2a8cf48 e 6c8f682)
Data: 2026-12-29

## Obiettivo
Cambio di direzione rispetto a «griglia solo dopo un filtro»: `/foods` e `/recipes` caricano subito la prima pagina. La paginazione la fa il backend, 15 elementi per pagina, sempre ordinati per nome (scelta dell'utente: niente ordinamento per colonna). I filtri restano:
- **alimenti**: nome, marche, categorie, supermercati, «Filtra» e «Pulisci»;
- **ricette**: nome, con ricerca 500 ms dopo l'ultima battuta.

## Scope
**Backend**
- Nuovo `Models/PagedResult.cs`: `PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)`.
- `Models/DashboardFilterModels.cs`: `DashboardPage(int Page, int PageSize)`, con pagina 1-based e default 1/15.
- `Infrastructure/DrRepository.Food.cs` e `DrRepository.Recipe.cs`: la query filtrata si estrae in un metodo privato `IQueryable`. I metodi paginati fanno `CountAsync`, poi `OrderBy(Name).ThenBy(Id)` (ordine stabile), `Skip` e `Take`. I metodi attuali a lista intera restano.
- `FoodService.cs`, `RecipeService.cs`: metodi `...PageAsync`.
- `Endpoints/FoodEndpoints.cs`: `GET foods/dashboard/page?page&pageSize&name&brandIds&categoryIds&supermarketIds` → `PagedResult<FoodDashboardResponse>`. Il segmento letterale `page` vince sul template `dashboard/{id}`.
- `Endpoints/RecipeEndpoints.cs`: `GET recipes/dashboard/page?page&pageSize&name`.
- `Validators/DashboardFilterValidators.cs`: `page` ≥ 1 e `pageSize` da 1 a 100 (costanti in `DashboardFilterLimits`).
- `GET foods/dashboard` e `GET recipes/dashboard` restano invariati: li usano il builder delle ricette, le simulazioni e il confronto ricette.

**Frontend**
- `Interfaces/PagedResult.ts` e una costante `DASHBOARD_PAGE_SIZE = 15`.
- `foods.api.ts`, `recipes.api.ts`: `getFoodsDashboardPage(filter, page)` e `getRecipesDashboardPage(name, page)`.
- `useFoods.ts`: `page`, `totalCount`, `loadFoodsPage(page)`. `searchFoods` torna a pagina 1, e lo stesso fa `clearFoodsFilter`, che ricarica tutto. Dopo creazione, modifica, clonazione ed eliminazione si ricarica la pagina corrente, non si aggiunge più la riga in coda. `hasSearched` e il blocco «nessuna griglia senza filtro» spariscono.
- `useRecipes.ts`: `page`, `totalCount`, `loadRecipesPage(page)`. Un nome sotto i 3 caratteri vale come nessun filtro (tutte le ricette) e non svuota più la griglia. Il controllo delle risposte fuori ordine resta.
- `FoodsList.vue`: `n-data-table` con `remote` e `pagination` controllata (page, pageSize 15, itemCount); niente sorter sulle colonne; «Filtra» sempre attivo; «Pulisci» attivo solo con criteri impostati. La selezione per il confronto resta valida tra le pagine: le righe spuntate si tengono in una mappa id → riga.
- `RecipesList.vue`: tabella `remote` paginata, niente sorter. Il debounce di 500 ms resta; un testo sotto i 3 caratteri ricarica tutte le ricette.
- `FoodsView.vue`, `RecipesView.vue`: in `onMounted` caricano la pagina 1. Le lookup e gli alimenti per il builder restano come oggi.
- Le pagine `docs/endpoint-foods.md` e `docs/endpoint-recipes.md` documentano i nuovi endpoint `.../dashboard/page`.

## Perimetro negativo
Schema DB e viste, MCP, app Android, `DailySimulationDetail`, confronto ricette, picker del builder: non cambiano. Niente push senza una richiesta. Docker: rilascio chiesto dall'utente durante il lavoro («quando hai finito vai su docker»).

## Fasi
### Fase 1: backend (paginazione, endpoint, validatori), build e test
- **Stato**: [x]
### Fase 2: frontend (api, composable, liste, viste)
- **Dipende da**: Fase 1
- **Stato**: [x]
### Fase 3: doc, gate, verifica con curl, commit su master
- **Stato**: [x]

## Criteri di verifica finale
- [x] All'apertura `/foods` e `/recipes` chiamano `.../dashboard/page?page=1&pageSize=15`
- [x] `totalCount` corretto e pagine stabili (ordine per nome, poi id)
- [x] I filtri applicati tornano a pagina 1; Pulisci ricarica tutto
- [x] Il confronto mantiene le righe selezionate su pagine diverse
- [x] I vecchi `GET .../dashboard` sono invariati
- [x] Gate: build, test, format, lint, type-check con exit 0

## Esito
- Verifica con curl sull'API in Release (porta 5199): alimenti 1009 → 68 pagine (l'ultima ha 4 righe); scorrendo tutte le pagine da 100 si ottengono 1009 id, tutti diversi (ordine stabile); `totalCount` uguale al vecchio `GET dashboard`; `name=lat` → 110; ricette 43 → 3 pagine (l'ultima ha 13 righe); `pageSize=0`, `page=0` e `pageSize=101` → 400; `dashboard/{id}` ancora 200.
- Confronto tra pagine: le righe spuntate restano in una mappa id → riga (`FoodsList.vue`). L'ho verificato solo leggendo il codice, non nel browser.
- Dopo creazione, clonazione ed eliminazione si ricarica la pagina corrente; una pagina oltre la fine porta all'ultima.
- Gate: `dotnet build -c Release` 0 errori; `dotnet test` 324/324; `dotnet format Dr.NutrizioNino.sln --verify-no-changes` exit 0; `npm run lint` exit 0; `npm run type-check` exit 0.
