# Frontend Architecture — Piano interventi

> **Documento storico**: analisi dell'aprile 2026 con verifica al 2026-12-02 (e note puntuali successive). Non descrive lo stato attuale: vedi [architettura.md](architettura.md).

## Obiettivi

- Risolvere il watcher deep nei form Foods.
- Rimuovere i residui scaffold starter.
- Convergere il naming delle interfacce su PascalCase.
- Introdurre test su composable e componenti critici.

---

## Backlog

| ID | Intervento | Effort | Stato |
|----|------------|--------|-------|
| FW-01 | `useAsyncState` condiviso | S | ✅ Completato |
| FW-02 | `ApiError` tipizzato con interceptor | S | ✅ Completato |
| FW-03 | Cache in-memory 60s per dominio | M | ✅ Completato |
| FW-04 | Refactor reattività form Foods — watch mirati | M | ⚠️ Da fare |
| FW-05 | Evento `select` morto rimosso da `FoodsList` | S | ✅ Completato |
| FW-06 | Tutti i form usano Naive UI | S | ✅ Completato |
| FW-07 | Rimuovere scaffold starter (`HomeView`, `TheWelcome`) | S | ⚠️ Parziale |
| FW-08 | Naming `Interfaces/` uniformato su PascalCase | M | ⚠️ Da fare |
| FW-09 | Test frontend — composable + componenti | M | ⚠️ Da fare |
| FW-10 | Ricerca e sort tabelle (`useTableSearch`) | S | ✅ Completato |
| FW-11 | Quick-add Marca / UdM / Supermercato nel form Alimento | M | ✅ Completato |
| FW-12 | Dominio Piatti completo | M | ✅ Completato |
| FW-14 | Ordinamento nutrienti centralizzato (`sortNutrients`) | S | ✅ Completato |
| FW-15 | Dominio Supermercati completo | M | ✅ Completato |
| FW-17 | Dettaglio piatto read-only | S | ✅ Completato |
| FW-18 | Auth migrata a localStorage + header Bearer | S | ✅ Completato |
| FW-19 | Nutrienti — default grammi + campi allineati | M | ✅ Completato |
| FW-20 | Dashboard — colonne Kcal e Barcode rimosse | S | ✅ Completato |
| FW-21 | Dominio Categorie completo + quick-add nel form | M | ✅ Completato |
| FW-22 | Admin utenti (CRUD UI + guard rotta) | M | ✅ Completato |
| FW-23 | App shell — menu condizionale admin + username header | S | ✅ Completato |
| FW-24 | Confronto alimenti — selezione multipla + modale griglia | M | ✅ Completato |
| FW-25 | Dropdown filtrabili + ordine alfabetico | S | ✅ Completato |
| FW-26 | Menu "Configurazione" raggruppato — dropdown con 5 anagrafiche | S | ✅ Completato |
| FW-27 | Bottoni azioni uniformati (secondary/tertiary) in DishesList | S | ✅ Completato |
| FW-28 | Peso totale piatto in footer griglia ingredienti | S | ✅ Completato |
| FW-29 | Dashboard piatti — colonna Kcal rinominata, Qta aggiunta | S | ✅ Completato |
| FW-30 | Calorie rimossa da FoodDto/DishDetailDto; mantenuta in FoodDashboardDto | S | ✅ Completato |

---

## Prossime priorità

### Quick Wins

- **FW-07**: verificare se `HomeView.vue` e `TheWelcome.vue` sono raggiungibili dall'utente; rimuoverli se inutilizzati.

### Mid-term

- **FW-04**: refactor `FoodDetail.vue` — sostituire il watcher deep sull'object prop con watch mirati sui singoli campi o computed.
- **FW-08**: rinominare `Interfaces/foods/` → `Interfaces/Foods/` e aggiornare gli import.
- **FW-09**: aggiungere test per `useNutrients`, `useUnits`, `useBrands` — scenari: caricamento, cache, errori.

---

## KPI

| KPI | Target | Stato |
|-----|--------|-------|
| Blocchi async/error duplicati | 0 | ✅ |
| Refetch per revisit stessa sessione | 0 (cache 60s) | ✅ |
| Evento emesso senza consumer | 0 | ✅ |
| Ricerca e sort su tutte le tabelle | ✅ | ✅ |
| Watcher deep su object props | 0 | ⚠️ FW-04 aperto |
| Scaffold starter nel flusso utente | 0 | ⚠️ FW-07 parziale |
| Cartelle `Interfaces/` naming PascalCase | 100% | ⚠️ FW-08 aperto |
| Test composable | ≥ 8 | ⚠️ FW-09 aperto |

---

## Verifica sul codice attuale (2026-12-02)

Il backlog sopra è storico (2026-04-04) e viene conservato com'è. Stato di ogni voce confrontato con `src/Dr.NutrizioNino.WebVue`. Legenda: **Risolto**, **Ancora aperto**, **Non più applicabile**, **Da verificare**. Dettagli ed evidenze: `architecture-frontend-findings.md`, sezione "Verifica sul codice attuale".

| ID | Intervento | Stato al 2026-12-02 | Nota |
|----|------------|---------------------|------|
| FW-01 | `useAsyncState` condiviso | Risolto | |
| FW-02 | `ApiError` tipizzato con interceptor | Risolto | |
| FW-03 | Cache in-memory 60 s per dominio | Parzialmente risolto | Presente in 7 composable (marche, categorie, alimenti, nutrienti, ricette, sezioni, supermercati); non in `useUnits`, `useDailySimulations`, `useDiary`, `useFoodIssues` |
| FW-04 | Refactor reattività form Foods | Risolto | Nessun watcher con `deep`; watch mirati |
| FW-05 | Evento `select` morto rimosso da `FoodsList` | Risolto | Eventi emessi: `compare`, `edit`, `clone`, `delete` |
| FW-06 | Tutti i form usano Naive UI | Da verificare | Non riverificato su tutti i form |
| FW-07 | Rimuovere scaffold starter | Parzialmente risolto | `HomeView` non è più instradata, ma i file starter esistono ancora |
| FW-08 | Naming `Interfaces/` su PascalCase | Ancora aperto | Cartelle miste |
| FW-09 | Test frontend | Ancora aperto | Nessun test e nessun test runner |
| FW-10 | Ricerca e sort tabelle | Risolto | |
| FW-11 | Quick-add nel form Alimento | Risolto | Marca, unità, supermercato, categoria, nutriente |
| FW-12 | Dominio Piatti | Risolto, rinominato | Oggi Ricette |
| FW-14 | `sortNutrients` | Risolto | |
| FW-15 | Dominio Supermercati | Risolto | |
| FW-17 | Dettaglio piatto read-only | Risolto, rinominato | Oggi `RecipeDetail` |
| FW-18 | Auth su localStorage + Bearer | Risolto | |
| FW-19 | Nutrienti, default grammi | Da verificare | |
| FW-20 | Colonne Kcal e Barcode rimosse | Risolto | |
| FW-21 | Dominio Categorie | Risolto | |
| FW-22 | Admin utenti con guard di rotta | Risolto | `requiresAdmin` |
| FW-23 | Menu admin e username in header | Risolto | |
| FW-24 | Confronto alimenti | Risolto | |
| FW-25 | Dropdown filtrabili e ordinati | Risolto in parte | `filterable` presente; ordine Da verificare |
| FW-26 | Menu "Configurazione" raggruppato | Risolto, ampliato | Sei voci invece di cinque |
| FW-27 | Bottoni azioni uniformati | Da verificare | Oggi `RecipesList` |
| FW-28 | Peso totale in footer griglia | Risolto | `summary` in `RecipeDetail` e `RecipeIngredientList` |
| FW-29 | Colonne dashboard piatti | Da verificare | Oggi `RecipesList` |
| FW-30 | Calorie fuori da `FoodDto`/`DishDetailDto` | Da verificare | Le liste dashboard conservano `Calorie` |

### KPI: stato

| KPI | Stato al 2026-12-02 |
|-----|---------------------|
| Blocchi async/error duplicati | Rispettato (`useAsyncState`) |
| Refetch per revisit nella stessa sessione = 0 | Non rispettato per i moduli senza cache (vedi FW-03) |
| Evento emesso senza consumer = 0 | Non riverificato su tutti i componenti (**Da verificare**) |
| Ricerca e sort su tutte le tabelle | Da verificare sulle tabelle nuove (diario, problemi) |
| Watcher deep su object props = 0 | Rispettato |
| Scaffold starter nel flusso utente = 0 | Rispettato (non instradato), file residui |
| Cartelle `Interfaces/` in PascalCase = 100% | Non rispettato |
| Test composable >= 8 | Non rispettato (0) |

### Priorità residue

1. **FW-09**: introdurre un test runner e i primi test sui composable.
2. **FW-08**: unificare il naming di `Interfaces/` e aggiornare gli import.
3. **FW-07**: eliminare i file starter inutilizzati.
4. **FW-03**: decidere se estendere la cache ai moduli che ne sono privi.

---
*Revisione v1.2 — 2026-12-30 15:42 — claude-sonnet-5-6 — avviso di documento storico*
