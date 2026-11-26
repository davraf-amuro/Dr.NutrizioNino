# Aggiornamento BE a .NET 11 + NuGet, FE npm all'ultima

Stato: COMPLETATO
Branch: plan/migrazione-dr-guidelines (scelta utente: branch corrente)
Data: 2026-11-26

## Obiettivo
Due agenti in parallelo su file disgiunti:
- **Agente FE**: tutti i pacchetti npm di `src/Dr.NutrizioNino.WebVue` all'ultima versione, major compresi (TypeScript 7 incluso).
- **Agente BE**: tutti i progetti .NET a `net11.0`, SDK 11.0.100, tutti i NuGet all'ultima (major compresi).

## Scope FE (agente 1)
File: `src/Dr.NutrizioNino.WebVue/package.json`, `package-lock.json`; codice FE solo se un aggiornamento lo rompe.
- Aggiornare tutti i 18 pacchetti di `npm outdated` a `latest` (es. typescript 7.0.2, @types/node 26, npm-run-all2 9, vite 8.4, vue 3.5.46, vue-router 5.5)
- Se TypeScript 7 rompe `vue-tsc`/eslint/build senza fix ragionevole → ripiego su 5.9.x e segnalazione

## Scope BE (agente 2)
File: `global.json` (SDK 11.0.100), `Directory.Build.props` (net11.0, LangVersion adeguata), `src/Infrastructure/Dr.NutrizioNino.Provider.Sql/*.csproj` (net8.0 → net11.0), `src/Testing/.../*.IntegrationTest.csproj` (net10.0 → net11.0), `src/Dr.NutrizioNino.Api/*.csproj`, `src/Dr.NutrizioNino.Api/Dockerfile` (immagini 8.0 → 11.0), `.github/workflows/ci.yml` (dotnet-version 11.0.x); codice C# solo per breaking change.
- NuGet all'ultima: Microsoft.AspNetCore.* / EF Core 11.0.0, Serilog.AspNetCore 11, Asp.Versioning 10.2.x, Scalar.AspNetCore 3.3.0, Tinyhelpers 4.2.19, Mvc.Testing 11, Test.Sdk 18.12, xunit.runner 4.0.1, coverlet 10.1.1
- Se un major (Scalar 3, xunit.runner 4, coverlet 10) rompe senza fix ragionevole → ripiego e segnalazione

## Perimetro negativo
- Agente FE non tocca nulla fuori da `src/Dr.NutrizioNino.WebVue`; agente BE non tocca `src/Dr.NutrizioNino.WebVue`
- Nessuno tocca `tools/dr-mcp-dbschema`, `.claude/`, `.github/instructions|prompts`, file dr-*
- `ci.yml` job node (node-version) fuori scope
- Gli agenti NON committano: commit unico a fine verifica, dal contesto principale
- Nessun push

## Fasi
- [x] 1. Lancio agente FE e agente BE in parallelo (Dipende da: —)
- [x] 2. FE: aggiornamento + `npm run lint`, `npm run type-check`, `npm run build-only`
- [x] 3. BE: retarget + NuGet + `dotnet build`, `dotnet format --verify-no-changes`, test di integrazione
- [x] 3b. npm globale 11.21 → latest (12.x): `npm install -g npm@latest`, poi `npm ci` in WebVue e di nuovo lint / type-check / build-only (Dipende da: 2 — mai durante il lavoro dell'agente FE)
- [x] 4. Verifica finale nel contesto principale (Dipende da: 2, 3, 3b)
- [x] 5. Commit sul branch corrente

## Criteri di verifica
- [x] `npm outdated`: solo typescript 7.0.2 (ripiego motivato: vue-tsc 3.3.14 incompatibile con TS 7)
- [x] `npm run lint`, `npm run type-check`, `npm run build-only` exit 0
- [x] Nessun `net8.0`/`net10.0` nei csproj/props; `global.json` su 11.0.100
- [x] `dotnet list package --outdated` vuoto (o ripieghi motivati)
- [x] `dotnet build Dr.NutrizioNino.sln` 0 errori
- [x] `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes` exit 0
- [x] Test di integrazione: esito riportato (se richiedono DB non disponibile → dichiarato)
