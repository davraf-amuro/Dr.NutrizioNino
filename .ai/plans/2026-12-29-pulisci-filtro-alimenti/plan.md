# Piano: pulsante «Pulisci» sui filtri degli alimenti

Stato: COMPLETATO
Branch: master (come per i filtri, commit 2a8cf48)
Data: 2026-12-29

## Obiettivo
Nella barra dei filtri di `/foods`, un pulsante «Pulisci» accanto a «Filtra». Azzera nome, marche, categorie e supermercati e svuota la griglia, che torna al messaggio «Imposta almeno un filtro e premi Filtra». È coerente con la regola «nessuna griglia senza filtro».

## Scope
- `src/Dr.NutrizioNino.WebVue/src/modules/foods/composables/useFoods.ts`: `clearFoodsFilter()` rimette `emptyFoodDashboardFilter()`, svuota `dashboard` e azzera `hasSearched`.
- `src/Dr.NutrizioNino.WebVue/src/components/Foods/FoodsList.vue`: pulsante «Pulisci» (secondario), disattivato quando non ci sono criteri né risultati. Emette `clear` e azzera la selezione per il confronto.
- `src/Dr.NutrizioNino.WebVue/src/views/FoodsView.vue`: `@clear="clearFoodsFilter"`.

## Perimetro negativo
Backend, ricette, documentazione degli endpoint: non cambiano.

## Fasi
### Fase 1: composable, lista, vista
- **Stato**: [x]
### Fase 2: gate (`npm run lint`, `npm run type-check`, fine riga) e commit su master
- **Stato**: [x]

## Criteri di verifica finale
- [x] «Pulisci» azzera i 4 filtri e svuota la griglia
- [x] Disattivato senza criteri e senza risultati
- [x] lint e type-check con exit 0

## Esito
`npm run lint` → exit 0; `npm run type-check` → exit 0. «Pulisci» disattivato quando `canSearch` è falso e la griglia è vuota.
