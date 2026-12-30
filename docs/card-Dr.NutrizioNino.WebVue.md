# Card: Dr.NutrizioNino.WebVue

## Identificazione
- **Progetto:** Dr.NutrizioNino.WebVue (`dr-nutrizionino-webvue`)
- **Solution:** Dr.NutrizioNino.sln (il progetto frontend non è incluso nella solution .NET)
- **Workspace:** —
- **Repository:** https://github.com/davraf-amuro/Dr.NutrizioNino
- **Tipo Applicazione:** Frontend SPA
- **Pattern Architetturale:** Vue 3 Composition API + moduli per dominio (`api/` + `composables/`)
- **Versione Corrente:** 0.0.0 (`package.json`); ultimo tag del repository `v1.6.0`
- **Owner/Team:**
- **Referente:** Davide Raffagli
- **Contatto Supporto:**

## Stack Tecnologico
- **Linguaggio Principale:** TypeScript ~6.0
- **Framework:** Vue 3.5
- **Build tool:** Vite 8
- **UI kit:** Naive UI 2.45
- **Node.js:** 22 in CI, 24 (`node:24-alpine`) nell'immagine Docker

## Dipendenze

### Progetti Interni
- `Dr.NutrizioNino.Api` — backend consumato via HTTP
- Le interfacce TypeScript in `src/Interfaces/` rispecchiano i DTO di `Dr.NutrizioNino.Models`

### Pacchetti Esterni
Intervalli dichiarati in `package.json`.

| Pacchetto | Versione | Scopo |
|-----------|----------|-------|
| vue | ^3.5.48 | Framework UI |
| vue-router | ^5.7.7 | Routing e navigation guard |
| axios | ^1.23.0 | Client HTTP con interceptor JWT |
| chart.js | ^4.6.4 | Grafici nutrienti |
| vue-chartjs | ^5.3.7 | Wrapper Vue per Chart.js |
| chartjs-plugin-annotation | ^3.1.0 | Soglie e annotazioni sui grafici |
| vue-draggable-plus | ^0.6.1 | Riordino drag & drop (nutrienti, sezioni) |
| naive-ui | ^2.45.3 | Componenti UI (dichiarato tra le `devDependencies`) |
| vite | ^8.4.6 | Dev server e build |
| @vitejs/plugin-vue | ^6.1.2 | Plugin Vue per Vite |
| typescript | ~6.0.3 | Tipizzazione statica; la 7 non è ancora supportata da `typescript-eslint` |
| vue-tsc | ^3.4.5 | Type-check dei componenti `.vue` |
| eslint | ^10.17.0 | Lint |
| prettier | ^3.10.3 | Formattazione |

## Struttura del codice

| Cartella | Contenuto |
|----------|-----------|
| `src/components/<Dominio>/` | Componenti UI per dominio: Admin, Brands, Categories, DailySimulations, Dashboard, Diary, DiaryAnalysis, FoodIssues, Foods, Measures, Nutrients, Recipes, Supermarkets, Units, UserProfile, layout, shared, icons |
| `src/modules/<feature>/api/` | Chiamate HTTP verso il backend, una cartella per feature (admin, auth, brands, categories, dailySimulations, deviceTokens, diary, foodIssues, foods, measures, nutrients, nutritionalTarget, recipes, sectionConfigs, supermarkets, units, userPreferences, userProfile) |
| `src/modules/<feature>/composables/` | Stato e logica riusabile della feature |
| `src/Interfaces/<dominio>/` | Tipi TypeScript allineati ai DTO del backend |
| `src/core/http/` | `apiClient` Axios, interceptor, `ApiError`, `tokenStorage` |
| `src/core/composables/` | Composable trasversali (`useAsyncState`, `useListDetail`, `useMediaQuery`, `useRecipeCalculator`, `useTableSearch`) |
| `src/core/theme/` | Tema di Naive UI e dei grafici, colori dei macronutrienti; i token di design stanno in `src/assets/styles/tokens.css` |
| `src/core/utils/` | Helper generici |
| `src/views/` | Pagine associate alle route |
| `src/router/` | Definizione route e navigation guard |
| `nginx/` | Template di configurazione nginx del container `fe` |

Il router ha 18 route, di cui tre riservate al ruolo `Admin`: `/food-issues` (pagina Problemi), `/section-configs` e `/admin/users`. L'elenco completo è nel [README del frontend](../src/Dr.NutrizioNino.WebVue/README.md).

**Dashboard e navigazione.** `/dashboard` è la pagina iniziale (`DashboardView.vue`, `components/Dashboard/`, `modules/dashboard/`). Il menu laterale è comprimibile e diventa a cassetto su smartphone (`components/layout/`); sugli schermi stretti le tabelle che usano `components/shared/ResponsiveTable.vue` diventano card.

**Griglie di alimenti e ricette.** Sono paginate nel backend, 15 righe per pagina, con filtri (`GET foods/dashboard/page`, `recipes/dashboard/page`).

**Diario.** `/diary` mostra la griglia delle giornate (`DiaryDaysList.vue`) e, scelto un giorno, il dettaglio con i nutrienti (`DiaryDayDetail.vue`), come la pagina Simulazioni. Le barre di avanzamento (`components/Diary/MacroProgress.vue`, `components/shared/ProgressBar.vue`) mostrano, nell'ordine, kcal, carboidrati, proteine, fibre e grassi, con le tacche del range corretto calcolato dal backend; «sotto» compare solo per i giorni conclusi. Il form di inserimento (`DiaryEntryForm.vue`, `ItemPicker.vue`) accetta alimenti e ricette, in grammi o in una misura casalinga. `/diary/analysis` (`DiaryAnalysisView.vue`, `components/DiaryAnalysis/`) confronta da 1 a 8 giorni e mostra l'analisi per pasto. Le misure di alimenti e ricette si gestiscono da `components/Measures/MeasuresEditor.vue` (modulo `modules/measures/`).

**Profilo.** `/profile` (`UserProfileView.vue`) ha tre tab. **Alimentazione** guida tre passi in ordine: Misurazione → Scheda energetica → Obiettivo giornaliero. La scheda (`EnergyCardPanel.vue`) usa peso attuale, altezza, sesso, età e livello di attività (`ActivityLevelPicker.vue`, allenamenti compresi) e applica il ritmo scelto (−10, −20 o −25%); l'obiettivo si prende dalla scheda o si inserisce a mano e vale da oggi in poi. La scheda Sciaudone (`SciaudoneCardPanel.vue`) sta nel riquadro richiudibile «Confronta con la scheda Sciaudone». **Progressi** (`WeightProgressPanel.vue`) mostra pesate, media a 7 giorni e previsione verso il peso ideale; la pesata rapida (`QuickWeightForm.vue`) è anche nella dashboard. **Profilo e dispositivi** contiene il nome utente, la data di nascita (`BirthdateForm.vue`), il tema dell'interfaccia e il pannello **Dispositivi** (`components/UserProfile/DeviceTokensPanel.vue`, modulo `modules/deviceTokens/`): genera, elenca e revoca i token `X-Device-Key` dell'app Android tramite `api/v1/device-tokens`. Il token in chiaro compare una sola volta, alla generazione. La pagina `/section-configs` (solo `Admin`) gestisce anche l'orario di inizio di ogni sezione del pasto, che l'API e l'app Android usano per proporre la sezione di un pasto. Nel builder delle ricette (`components/Recipes/RecipeBuilder.vue`) il campo facoltativo **Peso cotto (g)** (0,01-9999,99) si affianca al peso crudo; se gli ingredienti cambiano dopo averlo impostato compare un avviso. `RecipeDetail.vue` mostra il totale crudo e, se presente, la riga "Peso cotto"; la somma dei crudi e i decimali dei pesi stanno in `modules/recipes/recipeWeight.ts`. Il frontend non è un client dell'API `api/v1/sync/*`: la usa solo l'app Android ([card](card-Dr.NutrizioNino.Android.md)).

## Servizi Esterni
| Tipo | Nome/Endpoint | Protocollo | Autenticazione | Scopo/Descrizione |
|------|---------------|------------|----------------|-------------------|
| API interna | Dr.NutrizioNino.Api — `VITE_API_BASE_URL` | HTTP/HTTPS | JWT Bearer da localStorage | Tutte le operazioni di dominio |

## Comandi

| Comando | Effetto |
|---------|---------|
| `npm run dev` | Dev server Vite |
| `npm run build` | Type-check + build di produzione |
| `npm run build-only` | Solo build di produzione (usato da Docker e CI) |
| `npm run type-check` | Solo `vue-tsc --build --force` |
| `npm run lint` | ESLint con `--fix` — gate obbligatorio prima della push |
| `npm run format` | Prettier su `src/` |
| `npm run preview` | Anteprima della build |

## Configurazione e Hosting
- **Entrypoint:** `src/Dr.NutrizioNino.WebVue/src/main.ts`
- **Variabile di configurazione:** `VITE_API_BASE_URL` (`.env.development`: `http://localhost:5083/api/v1`; `.env.production`: `/api/v1`)
- **Container:** `src/Dr.NutrizioNino.WebVue/Dockerfile` (build Vite, poi `nginx:1.28-alpine`), servizio `fe` di `docker-compose.yml`; nginx inoltra `/api/` all'API (variabile `NUTRIZIONINO_API_URL`) ed espone `/healthz`; nessuna porta pubblicata
- **Ambiente Test:** non pubblicato
- **Ambiente Produzione:** container Docker sul PC di sviluppo (rete `spectre-net`), raggiunto dal browser tramite nginx-proxy; ambiente dedicato: Da verificare

---
*Revisione v1.7 — 2026-12-30 16:56 — claude-opus-5-6 — pacchetti aggiornati*
