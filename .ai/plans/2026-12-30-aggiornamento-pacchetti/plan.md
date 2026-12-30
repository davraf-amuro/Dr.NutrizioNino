# Piano: aggiornamento di tutti i pacchetti e documento OpenAPI per Scalar
Data: 2026-12-30
Stato: COMPLETATO
Branch: plan/aggiornamento-pacchetti (scelta utente con l'approvazione del piano, 2026-12-30)
Agenti paralleli: 1 (modifiche piccole, già provate su una copia)

## Obiettivo
Portare i pacchetti di API, test, frontend e app Android all'ultima versione compatibile, con Scalar funzionante.

## Esito delle prove su una copia (2026-12-30)
- **Scalar**: `/openapi/v1.json` dà `500` già con i pacchetti attuali, quindi `/scalar` si apre senza endpoint. Causa: cinque `PUT` (marche, categorie, nutrienti, supermercati, unità di misura) ricevono l'entità EF, le cui navigazioni superano i 64 livelli di `System.Text.Json`. Con i DTO al loro posto risponde `200`: 92 percorsi, documento identico tra pacchetti vecchi e nuovi, Scalar 3.6.0 senza errori nel browser.
- **.NET**: build 0 errori; test 364/365 con pacchetti vecchi e nuovi. Il fallito (`BrandsEndpointTests.Get_AllAsync`) legge il database reale, non configurato nella copia. Nessun pacchetto vulnerabile dopo l'aggiornamento.
- **MCP**: elenco dei 13 strumenti identico. **Log su file**: scritto correttamente con Serilog.Sinks.File 8.0.0.
- **Frontend**: lint, type-check e build a 0; `npm audit` 0.
- **Android**: build riuscita, 50 test su 50.

## Decisioni
- **T1** `Microsoft.Bcl.Cryptography` 11.0.1 come riferimento diretto: la 10.0.2, transitiva, ha una vulnerabilità alta (GHSA-jhxf-6qff-p2jg).
- **T2** TypeScript alla 6.0.3 e non alla 7.1.2: `typescript-eslint` accetta solo versioni `<6.1.0`. La 6 depreca `baseUrl`, qui superfluo: si toglie.
- **T3** I cinque `PUT` usano i DTO esistenti con gli stessi campi JSON: per i client non cambia nulla. Un test nuovo controlla che il documento OpenAPI si generi.
- **T4** Serilog.Sinks.File 8.0.0 è una major senza note di rilascio trovate: accettata sulla base della prova.

## Scope
- [x] `src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj` — JwtBearer, Identity, OpenApi, EF Core Design e SqlServer 11.0.1; ModelContextProtocol 2.5.0; Scalar 3.6.0; Serilog.AspNetCore 11.0.1, Sinks.Console 6.1.2, Sinks.File 8.0.0; Tinyhelpers 4.2.20; Microsoft.Bcl.Cryptography 11.0.1
- [x] `test/Dr.NutrizioNino.Api.IntegrationTest/Dr.NutrizioNino.Api.IntegrationTest.csproj` — Mvc.Testing 11.0.1, Test.Sdk 18.13.0, xunit.runner.visualstudio 4.0.2
- [x] `src/Dr.NutrizioNino.Api/Endpoints/{Brands,Categories,Nutrients,Supermarkets,UnitsOfMeasure}Endpoints.cs` — DTO nel corpo dei `PUT`
- [x] `test/Dr.NutrizioNino.Api.IntegrationTest/OpenApiDocumentTest.cs` — nuovo
- [x] `src/Dr.NutrizioNino.WebVue/package.json`, `package-lock.json`, `tsconfig.app.json`
- [x] `src/Dr.NutrizioNino.Android/gradle/libs.versions.toml` — Kotlin 2.5.0, KSP 2.3.16, Compose BOM 2026.12.00, Activity 1.13.1
- [x] `src/Dr.NutrizioNino.Android/gradle/wrapper/gradle-wrapper.properties` — Gradle 9.9.4
- [x] Documenti con versioni o conteggi dei test: `docs/onboarding.md`, `docs/architettura.md`, `docs/card-Dr.NutrizioNino.{Api,WebVue,Android}.md`, `README.md`, `src/Dr.NutrizioNino.WebVue/README.md`, `src/Dr.NutrizioNino.Android/README.md`
- [x] `docs/endpoint-{brands,categories,nutrients,supermarkets,units-of-measures}.md` — tipo del corpo dei `PUT` (aggiunti in corso d'opera: citavano le entità)

### Perimetro negativo
- Non toccherò: `tools/dr-mcp-dbschema` (repository separato), pacchetti dr-guidelines, immagini base Docker, GitHub Actions, dati e schema del database, versione dell'app Android.
- Nessun push, merge, rilascio su Docker o installazione dell'app sul telefono.

## Fasi
### Fase 1: API e test
- **Stato**: [x]
### Fase 2: Frontend
- **Stato**: [x]
### Fase 3: Android
- **Stato**: [x]
### Fase 4: Documenti
- **Stato**: [x]
### Fase 5: Verifica isolata, gate, un solo commit
- **Stato**: [x]

## Criteri di verifica finale
- [x] Build e test .NET tutti verdi, compreso il test OpenAPI; nessun pacchetto vulnerabile
- [x] `/openapi/v1.json` risponde `200` e `/scalar` mostra gli endpoint nel browser
- [x] eslint, vue-tsc e build del frontend a 0; `npm audit` 0
- [x] Build Android riuscita, 50 test su 50
- [x] `dotnet format Dr.NutrizioNino.sln --verify-no-changes`, eslint e controllo del fine riga con esito citato
- [x] Le versioni nei documenti coincidono con i file di progetto

⚠️ Divergenza (verifica finale): versioni vecchie in `onboarding.md`, card e README Android, tag `v1.5.0` in due documenti, `NutrientDto` assente in `endpoint-nutrients.md`, commento impreciso nel test OpenAPI. Corretti prima del commit.
