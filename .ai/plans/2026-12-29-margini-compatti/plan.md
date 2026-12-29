# Piano: Margini più compatti in menu, pagine e schede
Data: 2026-12-29
Stato: COMPLETATO
Branch: restiling (scelta utente, seguito di 2026-12-29-restyling-frontend non ancora committato)

## Obiettivo
Ridurre lo spazio vuoto segnalato dall'utente: menu, bordo menu → contenuto, interno delle schede, distanza tra schede. Nessun cambio di funzioni, colori, testi o API.

## Valori
| Punto | Prima | Dopo |
|---|---|---|
| Menu esteso / compresso | 248 / 72 px | 208 / 60 px |
| Margine interno di logo, utente, "Comprimi" | 16 px | 12 px |
| Rientro delle voci di primo livello | 20 px | 12 px |
| Altezza voci, desktop e tablet (cassetto: 44 px) | 44 px | 38 px |
| Margine pagina desktop / tablet / smartphone | 32 / 24 / 16 px | 16 / 16 / 12 px |
| Distanza verticale tra blocchi | 24 px | 16 px |
| Margine laterale schede grandi / medie / piccole | 32 / 24 / 16 px | 16 / 14 / 12 px |
| Distanza tra schede affiancate | 16 px | 12 px |

## Scope
Percorsi relativi a `src/Dr.NutrizioNino.WebVue/src/`. Il branch contiene anche le modifiche del restyling, non oggetto di questo piano.
- [x] `core/theme/naiveOverrides.ts` — margini delle card, altezza voci di menu
- [x] `components/layout/AppLayout.vue`, `components/layout/AppNavigation.vue`
- [x] `assets/styles/main.css` — `.page`
- [x] `views/UserProfileView.vue`, `views/DashboardView.vue`
- [x] `components/Diary/DaySummaryCard.vue`, `components/Diary/DiaryDaysList.vue`, `components/Recipes/RecipeComparisonTable.vue`
- [x] `components/Recipes/RecipesList.vue`, `components/shared/StatCard.vue`, `components/shared/ResponsiveTable.vue` — aggiunti dopo la verifica
- [x] `views/LoginView.vue` — solo per conservare i margini originali della scheda
- [x] `docs/architecture-frontend-findings.md` — altezza delle voci di menu, footer

## Fuori perimetro
Colori, caratteri, testi, funzioni, API, backend, login, valori dei token. Commit e push.

## Criteri di verifica finale
- [x] Valori della tabella applicati
- [x] type-check, ESLint e build → exit 0
- [x] Nessun overflow orizzontale a 1440, 820 e 390 px, chiaro e scuro; nessun testo del menu tagliato
- [x] Focus da tastiera del menu ancora visibile

## Note di esecuzione
- Sottovoci di Configurazione: rientro 32 px rispetto alla voce madre, così il testo è allineato sotto la sua etichetta.
- Menu compresso: larghezza fissa di 52 px sul menu, altrimenti le icone non risultavano centrate.
- 38 px di altezza su desktop e tablet sta sotto i 44 px consigliati da `design-tokens` (Regola 5): scelta approvata dall'utente.
- Prove eseguite sul dev server dell'utente (porta 5173) con tutte le chiamate API intercettate: nessun dato reale letto o scritto.
- ⚠️ Divergenza (verifica isolata), corretta: la griglia delle ricette era rimasta a 16 px e la scheda di login aveva preso i nuovi margini. Schede senza `n-card` (ricette, statistiche, card su smartphone) portate a 12 px.
