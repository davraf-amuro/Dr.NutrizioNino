# Dr.NutrizioNino.WebVue

Frontend SPA di Dr.NutrizioNino: Vue 3 (Composition API), TypeScript ~5.9, Vite 8 e Naive UI. Parla con l'API `Dr.NutrizioNino.Api` via HTTP con token JWT.

Scheda di progetto: [`docs/card-Dr.NutrizioNino.WebVue.md`](../../docs/card-Dr.NutrizioNino.WebVue.md). Guida di ingresso: [`docs/onboarding.md`](../../docs/onboarding.md).

## Editor consigliato

[VS Code](https://code.visualstudio.com/) con l'estensione [Vue (Official)](https://marketplace.visualstudio.com/items?itemName=Vue.volar), già nota come Volar. Il type-check dei file `.vue` usa `vue-tsc`, non `tsc`.

## Installazione

```sh
npm install
```

## Configurazione

L'URL base dell'API si imposta con la variabile Vite `VITE_API_BASE_URL`.

| File | Valore | Uso |
|------|--------|-----|
| `.env.development` | `http://localhost:5083/api/v1` | Sviluppo locale con `dotnet run` |
| `.env.production` | `/api/v1` | Build per il container: nginx inoltra `/api/` all'API |
| `.env.example` | stesso valore di sviluppo | Modello da copiare |

Il dev server Vite inoltra inoltre `/api` a `https://localhost:7048` (`vite.config.ts`, certificato di sviluppo accettato).

## Comandi

| Comando | Effetto |
|---------|---------|
| `npm run dev` | Dev server Vite con hot reload |
| `npm run build` | Type-check e build di produzione |
| `npm run build-only` | Solo build, senza type-check (usato da Docker e CI) |
| `npm run type-check` | `vue-tsc --build --force` |
| `npm run lint` | ESLint con `--fix`: riscrive i file |
| `npm run format` | Prettier su `src/` |
| `npm run preview` | Anteprima della build |

La CI usa ESLint senza `--fix` (`npx eslint . --ext .vue,.js,.jsx,.cjs,.mjs,.ts,.tsx,.cts,.mts`), poi `type-check` e `build-only`.

## Pagine

Tutte le route richiedono il login, tranne `/login`. Le route sono in `src/router/index.ts`.

| Route | Pagina | Accesso |
|-------|--------|---------|
| `/login` | Accesso | Pubblica |
| `/` | Reindirizza a `/dashboard` | Utente autenticato |
| `/dashboard` | Dashboard: riepilogo di oggi, ultimi giorni, grafico delle kcal, pesata rapida | Utente autenticato |
| `/diary`, `/diary/analysis` | Diario (giornate e dettaglio con barre degli obiettivi), analisi e confronto delle giornate | Utente autenticato |
| `/foods`, `/recipes`, `/recipes/compare` | Alimenti, ricette, confronto ricette | Utente autenticato |
| `/daily-simulations` | Simulazioni di giornata | Utente autenticato |
| `/nutrients`, `/units`, `/brands`, `/supermarkets`, `/categories` | Cataloghi | Utente autenticato |
| `/profile` | Profilo in tre tab: Alimentazione (Misurazione → Scheda energetica → Obiettivo, con la scheda Sciaudone come confronto), Progressi (pesate e previsione) e Profilo e dispositivi (anche la data di nascita) | Utente autenticato |
| `/food-issues` | Problemi sugli alimenti | Solo `Admin` |
| `/section-configs` | Sezioni della simulazione | Solo `Admin` |
| `/admin/users` | Gestione utenti | Solo `Admin` |

I problemi sugli alimenti si vedono solo qui, mai sul telefono.

## Architettura

- `src/core/http/`: client Axios condiviso, interceptor JWT, `ApiError`, `tokenStorage`
- `src/core/composables/`, `src/core/utils/`: composable e helper trasversali
- `src/modules/<dominio>/api/`: chiamate HTTP del dominio
- `src/modules/<dominio>/composables/`: stato e orchestrazione del dominio
- `src/components/<Dominio>/`: componenti UI (tra gli altri `Diary` e `FoodIssues`)
- `src/Interfaces/<dominio>/`: tipi TypeScript allineati ai DTO del backend
- `src/views/`: una pagina per route

## Container

Il `Dockerfile` costruisce con `node:24-alpine` e serve i file statici con nginx (`nginx/default.conf.template`). nginx inoltra `/api/` al container `api` (variabile `NUTRIZIONINO_API_URL`) ed espone `/healthz`. L'orchestrazione è nel `docker-compose.yml` in radice.

---

*Revisione v1.3 — 2026-12-30 15:42 — claude-sonnet-5-6 — pagina iniziale /dashboard*
