# Frontend Architecture Findings

> **Documento storico**: analisi dell'aprile 2026 con verifica al 2026-12-02 (e note puntuali successive). Non descrive lo stato attuale: vedi [architettura.md](architettura.md).

## Executive Summary

Il frontend segue un'architettura feature-oriented: `modules/*/api` + `modules/*/composables` per ogni dominio, con un layer `core/` per le utility condivise.

I problemi principali di async duplicato, re-fetch su navigazione e eventi morti sono stati risolti nelle prime sessioni (2026-03-02 / 2026-03-26).

Feature aggiunte (2026-04-03): dominio Categorie completo, gestione utenti admin (CRUD UI), miglioramenti ai Nutrienti (default grammi, campi visibili sia in create che in edit), confronto alimenti con modale griglia, aggiornamento App shell (menu admin condizionale, indicatore utente).

Feature aggiunte (2026-04-04): menu "Configurazione" raggruppato con dropdown, bottoni azioni uniformati nelle liste, peso totale piatto in footer griglia ingredienti, colonne dashboard piatti allineate, calorie rimosse dai DTO (mantenute nelle view via nutriente Energia).

Feature aggiunte (2026-04-06): reorder nutrienti con drag & drop (WCAG), clone alimento con feedback visivo (toast + scroll + highlight), refactoring completo pagina Simulazioni (griglia padre-figlio, nome modificabile, Aggiungi voce in cima), grafico nutrienti per simulazione. Nuove dipendenze: `vue-draggable-plus`, `chart.js`, `vue-chartjs`.

Rimangono aperti: watcher deep in FoodDetail, test frontend, convergenza naming interfacce.

---

## Mappa architettura corrente

| Layer | File/Cartella |
|-------|---------------|
| App shell + routing | `src/App.vue`, `src/router/index.ts` |
| HTTP core | `src/core/http/apiClient.ts`, `src/core/http/ApiError.ts`, `src/core/http/tokenStorage.ts` |
| Async state + utility | `src/core/composables/useAsyncState.ts`, `src/core/composables/useTableSearch.ts` |
| Utility condivise | `src/core/utils/sortNutrients.ts` |
| Auth | `src/modules/auth/api/`, `src/modules/auth/composables/useAuth.ts` |
| Domain — Foods | `src/modules/foods/api/`, `src/modules/foods/composables/` |
| Domain — Brands | `src/modules/brands/api/`, `src/modules/brands/composables/` |
| Domain — Nutrients | `src/modules/nutrients/api/`, `src/modules/nutrients/composables/` |
| Domain — Units | `src/modules/units/api/`, `src/modules/units/composables/` |
| Domain — Dishes | `src/modules/dishes/api/`, `src/modules/dishes/composables/`, `src/core/composables/useDishCalculator.ts` |
| Domain — Supermarkets | `src/modules/supermarkets/api/`, `src/modules/supermarkets/composables/` |
| Domain — Categories | `src/modules/categories/api/`, `src/modules/categories/composables/` |
| Domain — Admin | `src/modules/admin/api/admin.api.ts`, `src/modules/admin/composables/useAdminUsers.ts` |
| Domain — Daily Simulations | `src/modules/dailySimulations/api/`, `src/modules/dailySimulations/composables/` |
| UI layer | `src/views/`, `src/components/` (Admin, Brands, Categories, DailySimulations, Dishes, Foods, Nutrients, Supermarkets, Units) |

---

## Stato dei rischi

| ID | Area | Evidenza | Stato |
|----|------|----------|-------|
| FW-01 | Async state duplicato | `useAsyncState` condiviso in tutti i composable | ✅ Risolto |
| FW-02 | Error observability | `ApiError` tipizzato con `status`, `title`, `detail` | ✅ Risolto |
| FW-03 | Re-fetch su navigazione | Cache in-memory 60s con `load(force?)` per tutti i domini | ✅ Risolto |
| FW-04 | Reactive churn forms | Watcher deep su props in `FoodDetail.vue` e `FoodNutrientInput.vue` | ⚠️ Aperto |
| FW-07 | Scaffold starter | `HomeView.vue`, `TheWelcome.vue` ancora nel progetto | ⚠️ Parziale |
| FW-08 | Naming consistency | `Interfaces/foods/` (kebab) vs `Interfaces/Nutrients/` (PascalCase) | ⚠️ Aperto |
| FW-09 | Test coverage | Nessun test frontend presente | ⚠️ Aperto |

---

## Funzionalità aggiunte

### Sessioni 2026-03-25 / 2026-03-26

| ID | Feature | Descrizione |
|----|---------|-------------|
| FW-10 | Ricerca e sort tabelle | `useTableSearch` composable. Ricerca per nome e sort per colonna su tutti i domini |
| FW-11 | Quick-add nel form Alimento | `BrandQuickAddModal`, `UnitQuickAddModal`, `SupermarketQuickAddModal` — modale inline con gestione 409 |
| FW-12 | Dominio Piatti | `DishesView`, `DishBuilder`, `DishIngredientList`, `DishNutritionPreview`. `useDishes` + `useDishCalculator` |
| FW-14 | Ordinamento nutrienti centralizzato | `sortNutrients.ts`: `positionOrder` ASC (0 in fondo) → alfabetico. Usato in FoodDetail, FoodCompareModal, useDishCalculator |
| FW-15 | Dominio Supermercati | `SupermarketsView`, CRUD completo. `FoodsList` con colonna tag supermercati |
| FW-17 | Dettaglio piatto read-only | `DishDetail.vue`: tabella ingredienti + preview nutrienti |

### Sessione 2026-04-06

| ID | Feature | Descrizione |
|----|---------|-------------|
| FW-31 | Reorder nutrienti drag & drop | `NutrientsReorderModal.vue` (nuovo): modal con lista riordinabile via `vue-draggable-plus` + pulsanti ↑/↓ come fallback accessibile (WCAG 2.1 AA). `NutrientsView.vue`: aggiunto pulsante "Ordina". `NutrientsList.vue`: colonna "Qty default" → "Unità di misura default" (abbreviazione da prop `unitsOfMeasures`). `nutrients.api.ts`: funzione `reorderNutrients` |
| FW-32 | Clone alimento con feedback | `FoodsList.vue`: bottone "Clona" + `row-props` con `data-food-id` + animazione `row-flash` CSS 2.5s su classe `row-highlight`. `useFoods.cloneFood`: clona → fetcha `getFoodDashboardRow(id)` → push in lista (no reload completo, cache aggiornata). `FoodsView.handleCloneFood`: scroll `scrollIntoView` alla riga clonata + toast con link "Modifica" opzionale (4s) |
| FW-33 | Simulazioni — nuova UI | `DailySimulationDetail.vue` riscritto: nome simulazione come `<n-input>` inline modificabile (salva su blur/enter), "Aggiungi voce" spostato in cima, griglia `<table>` custom padre-figlio con sezioni collassabili (▶/▼), colonne nutrienti dinamiche estratte dai dati, footer per sezione con somme, riga "Totale giornata". Bottone "Grafico" nell'header |
| FW-34 | Grafico nutrienti simulazione | `DailySimulationChart.vue` (nuovo): bar chart via `chart.js` + `vue-chartjs`. Asse X = sezioni in ordine enum (Colazione→Pranzo→Cena→…), asse Y = quantità nutriente. Ogni nutriente = una serie. Checkbox `n-tag` per mostrare/nascondere singoli nutrienti (tutti visibili di default). Si apre in `n-modal` |

### Sessione 2026-04-04

| ID | Feature | Descrizione |
|----|---------|-------------|
| FW-26 | Menu "Configurazione" raggruppato | Le 5 anagrafiche (Nutrienti, Marche, Unità, Supermercati, Categorie) sono raggruppate sotto un dropdown orizzontale "Configurazione". `activeKey` gestisce l'evidenziazione automatica dei sotto-item |
| FW-27 | Bottoni azioni uniformati | `DishesList.vue`: bottone Dettaglio → `secondary`, Elimina → `error tertiary`. Allineato al visual weight di `FoodsList`. Larghezza colonna 160→180 |
| FW-28 | Peso totale in footer griglia | `DishDetail.vue` e `DishIngredientList.vue`: riga "Totale" rimossa come label separata, spostata nel footer della `n-data-table` tramite prop `:summary` |
| FW-29 | Dashboard piatti — colonne allineate | `DishesList.vue`: colonna `Kcal/100g` → `Kcal`; aggiunta colonna `Qta` (`quantity + abbreviation`) |
| FW-30 | Calorie rimossa dai DTO | `FoodDto`, `DishDetailDto`, `useDishCalculator` non espongono più `calorie`. `FoodDashboardDto` mantiene `calorie: number` perché la view `Foods_Dashboard` la calcola dal nutriente "Energia" |

### Sessione 2026-04-03

| ID | Feature | Descrizione |
|----|---------|-------------|
| FW-18 | Autenticazione localStorage | Token JWT salvato in localStorage via `tokenStorage.ts`. Axios interceptor aggiunge `Authorization: Bearer`. `useAuth` valida la scadenza localmente prima di chiamare `/me` |
| FW-19 | Nutrienti — default grammi | `NutrientDetail.vue`: campi Unità, Ordine, Quantità visibili sia in create che in edit. Default unità = "g" (auto-selezionato quando disponibile). `CreateNutrientRequest` esteso con `defaultUnitOfMeasureId`, `positionOrder`, `defaultQuantity` |
| FW-20 | Dashboard — pulizia colonne | `FoodsList.vue`: colonna Kcal e colonna Barcode rimosse. Layout più compatto |
| FW-21 | Dominio Categorie | `CategoriesView`, `CategoriesList`, `CategoryDetail`, `CategoryQuickAddModal`. `useCategories` con cache 60s. Route `/categories`. `FoodDetail` con multi-select categorie e quick-add |
| FW-22 | Admin utenti | `AdminUsersView`, `UsersList`, `UserDetail`. `useAdminUsers` composable con create/edit/delete/changeRole. Route `/admin/users` con guard `requiresAdmin` |
| FW-23 | App shell aggiornata | Menu "Utenti" visibile solo agli Admin (condizionale su `isAdmin`). Username dell'utente corrente nell'header (da `useAuth().user`) |
| FW-24 | Confronto alimenti | `FoodsList`: colonna di selezione multipla + bottone "Confronta" (attivo con ≥2 selezioni). `FoodCompareModal`: tabella con colonne=alimenti, righe=nutrienti ordinati per `positionOrder`. ▲ verde per massimo, ▼ rosso per minimo per riga. Abbreviazione UdM accanto al nome nutriente |
| FW-25 | Dropdown migliorati | `FoodDetail`: tutti i select con `filterable` (ricerca inline). Opzioni ordinate alfabeticamente con `localeCompare('it')`. Campo nome con placeholder |

---

## Anti-pattern risolti

| Anti-pattern | Risolto con |
|--------------|-------------|
| Logica async/error duplicata | `useAsyncState` condiviso |
| Errori Axios non tipizzati | `ApiError` con `status`, `title`, `detail` |
| Refetch ad ogni navigazione | Cache in-memory 60s con TTL |
| Ordinamento nutrienti non deterministico | `sortNutrients` — `positionOrder` → alfabetico |
| Evento `select` senza consumer | Rimosso da `FoodsList.vue` |
| Nessuna ricerca/sort nelle tabelle | `useTableSearch` + `sorter` su tutte le colonne |
| Quick-add lookup assente nel form Alimento | Modal inline per Brand, UdM, Supermercato, Categoria |
| Token JWT via cookie cross-origin problematico | Migrazione a localStorage + Authorization header |
| Colonne ridondanti in dashboard | Barcode e Kcal rimossi da `FoodsList` |
| Menu admin visibile a tutti | Condizionale su `isAdmin` computed |

## Anti-pattern ancora presenti

- Watcher deep su props object in `FoodDetail.vue` e `FoodNutrientInput.vue`.
- `HomeView.vue` e `TheWelcome.vue` residui del template Vue starter.
- `Interfaces/foods/` in kebab-case vs altri moduli in PascalCase.
- Nessun test frontend (composable o componenti).

---

## Verifica sul codice attuale (2026-12-02)

L'analisi sopra è storica (fino al 2026-04-06) e viene conservata com'è. Questa sezione confronta ogni rilievo con `src/Dr.NutrizioNino.WebVue` alla data indicata. Legenda: **Risolto**, **Ancora aperto**, **Non più applicabile**, **Da verificare** (non dimostrabile dal solo codice). Stack attuale: Vue 3, Naive UI, Vite, TypeScript, `vue-router`, `axios`, `chart.js` con `vue-chartjs`, `vue-draggable-plus`.

### Cambiamenti di contesto che rendono datati i riferimenti

- Il dominio **Piatti (Dishes)** è ora **Ricette (Recipes)**: `modules/recipes/`, `components/Recipes/` (`RecipeBuilder`, `RecipeDetail`, `RecipeIngredientList`, `RecipeNutritionPreview`, `RecipesList`, `RecipeComparisonTable`), `core/composables/useRecipeCalculator.ts`, viste `RecipesView` e `RecipeComparisonView`. I riferimenti a `dishes`, `DishDetail`, `useDishCalculator` vanno letti con questo nome.
- Nuovi moduli non presenti nell'analisi: `diary`, `foodIssues`, `nutritionalTarget`, `sectionConfigs`, `userPreferences`, `userProfile` (con `SciaudoneCardPanel`), e le relative viste (`DiaryView`, `FoodIssuesView`, `SectionConfigsView`, `UserProfileView`).
- Nuove utility in `core/`: `core/composables/useListDetail.ts`, `core/utils/dayKey.ts`, `core/utils/formatNutrient.ts`.
- Il menu "Configurazione" ora contiene sei voci (Nutrienti, Sezioni simulazione, Marche, Unità di misura, Supermercati, Categorie); le voci "Problemi" (con contatore dei problemi aperti) e "Utenti" sono riservate agli admin. Le rotte `/food-issues`, `/section-configs` e `/admin/users` hanno `meta.requiresAdmin`.
- La rotta `/` fa `redirect` a `/foods`.

### Stato dei rischi

| ID | Rilievo originale | Stato al 2026-12-02 | Evidenza nel codice |
|----|-------------------|---------------------|---------------------|
| FW-01 | Async state duplicato | Risolto | `core/composables/useAsyncState.ts` presente |
| FW-02 | Errori non tipizzati | Risolto | `core/http/ApiError.ts` e `apiClient.ts` (axios) presenti |
| FW-03 | Re-fetch su navigazione (cache 60 s) | Parzialmente risolto | `cacheTtlMs = 60_000` in `useBrands`, `useCategories`, `useFoods`, `useNutrients`, `useRecipes`, `useSectionConfigs`, `useSupermarkets`. `useUnits`, `useDailySimulations`, `useDiary`, `useFoodIssues`: nessuna cache trovata (il rilievo originale diceva "tutti i domini") |
| FW-04 | Watcher deep su props in `FoodDetail.vue` e `FoodNutrientInput.vue` | Risolto | Nessuna opzione `deep` in alcun `watch` del frontend (le sole occorrenze di `deep` sono selettori CSS `:deep`). I watcher sono mirati: `props.food`, `props.brands`, `localFood.name`, `unitOfMeasureId`, `quantity` |
| FW-07 | Scaffold starter (`HomeView`, `TheWelcome`) | Parzialmente risolto | `HomeView` non è più nelle rotte (`/` reindirizza a `/foods`), quindi non è raggiungibile; i file `HomeView.vue`, `AboutView.vue`, `TheWelcome.vue`, `HelloWorld.vue`, `WelcomeItem.vue` e `components/icons/Icon*.vue` esistono ancora come file inutilizzati |
| FW-08 | Naming `Interfaces/` incoerente | Ancora aperto | Cartelle miste: `Nutrients` in PascalCase; `foods`, `auth`, `dailySimulations`, `diary`, `foodIssues`, `nutritionalTarget`, `recipes`, `sectionConfigs`, `userProfile` in camelCase o minuscolo; file sciolti `Brand.ts`, `Category.ts`, `Supermarket.ts`, `UnitOfMeasureDto.ts` |
| FW-09 | Nessun test frontend | Ancora aperto | Nessun file `*.spec.ts` o `*.test.ts`, nessun test runner tra le dipendenze, nessuno script `test` in `package.json` (restano `dev`, `build`, `type-check`, `lint`, `format`). I test esistenti sono solo del backend in `test/` |

### Funzionalità elencate (FW-10 - FW-34)

| ID | Stato | Nota |
|----|-------|------|
| FW-10 (`useTableSearch`) | Risolto | `core/composables/useTableSearch.ts` presente |
| FW-11 (quick-add nel form Alimento) | Risolto | `BrandQuickAddModal`, `UnitQuickAddModal`, `SupermarketQuickAddModal`, `CategoryQuickAddModal`, `NutrientQuickAddModal` in `components/Foods/` |
| FW-12, FW-17 (Piatti, dettaglio) | Risolto, rinominato | Oggi Ricette (vedi sopra) |
| FW-14 (`sortNutrients`) | Risolto | `core/utils/sortNutrients.ts` presente |
| FW-15 (Supermercati) | Risolto | `SupermarketsView`, `SupermarketsList`, `SupermarketDetail`; colonna "Supermercati" in `FoodsList` |
| FW-18 (auth localStorage) | Risolto | `core/http/tokenStorage.ts` usa `localStorage`; `useAuth` controlla la scadenza dal claim `exp` |
| FW-19 (nutrienti, default grammi) | Da verificare | `NutrientDetail.vue` esiste; il comportamento del default "g" non è stato rieseguito |
| FW-20 (colonne Kcal e Barcode rimosse da `FoodsList`) | Risolto | Nessuna colonna `calorie` o `barcode` in `FoodsList.vue` |
| FW-21 (Categorie) | Risolto | `CategoriesView`, `CategoriesList`, `CategoryDetail`, rotta `/categories` |
| FW-22 (Admin utenti) | Risolto | `AdminUsersView`, rotta `/admin/users` con `requiresAdmin` |
| FW-23 (menu admin e username) | Risolto | Voci riservate agli admin in `App.vue`; il nome utente è un link al profilo |
| FW-24 (confronto alimenti) | Risolto | `FoodCompareModal.vue`; `FoodsList` emette `compare` |
| FW-25 (dropdown filtrabili) | Risolto in parte | `filterable` presente in `FoodDetail.vue`; ordinamento alfabetico Da verificare |
| FW-26 (menu Configurazione) | Risolto, ampliato | Sei voci (vedi sopra) |
| FW-27, FW-28, FW-29 (liste e griglie Piatti) | Da verificare | Oggi `RecipesList`/`RecipeDetail`; il riepilogo "Totale" in `n-data-table` (`summary`) è presente in `RecipeDetail` e `RecipeIngredientList` |
| FW-30 (calorie nei DTO) | Da verificare | Il backend espone ancora `Calorie` nelle liste dashboard (calcolata dalle view) |
| FW-31 (riordino nutrienti) | Risolto | `NutrientsReorderModal.vue` e `reorderNutrients` (`PUT /nutrients/reorder`); ruolo Admin richiesto dal backend |
| FW-32 (clone con feedback) | Risolto in parte | `FoodsList` emette `clone` e applica la classe `row-highlight`; scroll e toast Da verificare |
| FW-33, FW-34 (Simulazioni, grafico) | Risolto | `DailySimulationDetail.vue`, `DailySimulationChart.vue`; presente anche `DailySimulationCompareModal.vue` |

### Anti-pattern: stato

| Voce originale | Stato |
|----------------|-------|
| Logica async duplicata, errori non tipizzati | Risolto |
| Refetch a ogni navigazione | Parzialmente risolto (vedi FW-03) |
| Evento `select` senza consumer in `FoodsList` | Risolto: gli eventi emessi sono `compare`, `edit`, `clone`, `delete` |
| Token via cookie cross-origin | Risolto (localStorage + header `Authorization`) |
| Watcher deep su props | Risolto (vedi FW-04) |
| Residui del template Vue starter | Parzialmente risolto (vedi FW-07) |
| `Interfaces/foods/` in kebab-case vs PascalCase | Ancora aperto (vedi FW-08) |
| Nessun test frontend | Ancora aperto (vedi FW-09) |

### Rilievi nuovi emersi dal confronto

- Il token JWT in `localStorage` è accessibile a qualsiasi script della pagina: scelta dichiarata (FW-18), da tenere presente nella valutazione dei rischi XSS.
- `naive-ui` è dichiarato tra le `devDependencies` pur essendo usato a runtime: funziona perché Vite lo include nel bundle, ma la collocazione è atipica (**Da verificare** se voluta).
- La cache a 60 secondi non è uniforme tra i moduli (vedi FW-03).

---

## Restyling "Dark Nutrition" (2026-12-29)

Nuova veste grafica: cambia la presentazione, non le API, le formule, i permessi o i dati. Dove le sezioni precedenti descrivono il menu orizzontale, il redirect a `/foods` o le colonne di `FoodsList`, vale quanto segue.

| Argomento | Stato attuale | File |
|-----------|---------------|------|
| Token di design | Unico file con valori di colore, tema chiaro e scuro, contrasti misurati in testa al file | `assets/styles/tokens.css`, `assets/styles/main.css` |
| Tema di Naive UI e grafici | Leggono i token risolti dal CSS; `useTheme` imposta `data-theme` su `<html>` e risolve la preferenza "sistema" | `core/theme/` |
| Colori dei macronutrienti | Un colore fisso per energia, carboidrati, proteine e grassi; i pasti usano una palette separata | `core/theme/macros.ts`, `core/theme/chartTheme.ts` |
| Navigazione | Barra laterale comprimibile; sotto 768 px menu a cassetto. Voci alte 38 px, 44 px nel cassetto da toccare col dito. Voci e visibilità admin in un solo elenco | `components/layout/` |
| Pagina iniziale | `/` reindirizza a `/dashboard`, che usa solo `GET /diary/days` (aggiornamento 2026-12-30: per il peso usa anche le API del profilo, `components/Dashboard/WeightCard.vue`) | `views/DashboardView.vue`, `modules/dashboard/` |
| Tabelle su smartphone | `ResponsiveTable` riusa colonne e azioni di `n-data-table` e sotto 768 px mostra una card per riga | `components/shared/ResponsiveTable.vue` |
| Componenti generici | Intestazioni, card statistiche, barre, stati vuoto, caricamento ed errore, icone SVG | `components/shared/` |
| `FoodsList` | Colonna Kcal di nuovo presente (supera FW-20); unità di misura accanto alla quantità | `components/Foods/FoodsList.vue` |
| Link diretto a una giornata | `/diary?day=YYYY-MM-DD` apre il dettaglio | `views/DiaryView.vue` |

Limiti noti: le liste di alimenti e ricette espongono solo kcal e quantità, quindi le card delle ricette non mostrano macro, porzioni o numero di ingredienti.

---
*Revisione v1.4 — 2026-12-30 15:42 — claude-sonnet-5-6 — avviso di documento storico, dashboard e API del profilo*
