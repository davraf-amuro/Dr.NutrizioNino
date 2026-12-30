# Architettura di Dr.NutrizioNino

## 1. Introduzione

Dr.NutrizioNino è un diario alimentare per uso personale e familiare. Censisce alimenti con i loro nutrienti, li compone in ricette e in simulazioni di giornata confrontabili con il fabbisogno dell'utente, e tiene il diario di ciò che si mangia davvero. I dati entrano a mano, dalla foto di un'etichetta (estrazione con un provider LLM) o dal telefono (app Android Dr.NutrizioNino e app dr-photodrop).

Fuori dal perimetro: la pubblicazione su store e l'accesso da Internet. L'elenco completo è nella sezione 10.

Fonte delle decisioni: i piani in `.ai/plans/` (le sessioni warroom sono citate nei piani) e le istruzioni dei pacchetti `dr-*` elencate in `.ai/dr-guidelines-packages.json`.

## 2. Come sono fatti i componenti

```mermaid
flowchart LR
    browser["Browser"] --> proxy["nginx-proxy<br/>nutrizionino.spectre.local"]
    proxy --> fe["fe<br/>nginx + WebVue"]
    fe -->|"/api/ (JWT)"| api
    android["App Android<br/>Dr.NutrizioNino"] -->|"api/v1/sync (X-Device-Key)<br/>porta LAN 5076"| api
    photodrop["App dr-photodrop<br/>(repository separato)"] -->|"api/v1/service (X-Service-Key)"| api
    claude["Claude Code<br/>skill dr-inbox-alimenti"] -->|"/mcp (X-Api-Key)<br/>127.0.0.1:5070<br/>(risponde anche su 5076)"| api
    api["api<br/>Dr.NutrizioNino.Api"] --> models["Dr.NutrizioNino.Models<br/>(DTO condivisi)"]
    api --> sql[("SQL Server 2025<br/>DrNutrizioNino")]
    api -->|"estrazione da immagine"| llm["Provider LLM<br/>Ollama, Claude, Azure"]
    tests["IntegrationTest<br/>(xUnit)"] -.-> api
```

| Componente | Ruolo |
|---|---|
| `Dr.NutrizioNino.Api` (container `api`) | Backend Minimal API .NET 11: 22 gruppi di endpoint REST versionati (`api/v1`), server MCP su `/mcp`, autenticazione, logica di dominio, accesso al database |
| `Dr.NutrizioNino.Models` | Libreria di DTO condivisi tra API e frontend |
| `Dr.NutrizioNino.WebVue` (container `fe`) | Frontend Vue 3 con Naive UI, servito da nginx; inoltra `/api/` all'API ed espone `/healthz` |
| `Dr.NutrizioNino.Android` | App Kotlin/Compose offline-first (Room, WorkManager): alimenti in lettura, ricette e diario modificabili, sincronizzazione in LAN |
| `dr-photodrop` | App del telefono, in un repository separato: registra pasti e foto; usa gli endpoint `api/v1/service/*` |
| Claude Code con skill `dr-inbox-alimenti` | Legge le foto delle etichette e scrive gli alimenti passando dal server MCP `nutrizionino`; la skill non è nel repository |
| `nginx-proxy` | Proxy esterno al repository sulla rete Docker `spectre-net`: inoltra `nutrizionino.spectre.local` al container `fe` |
| SQL Server 2025 | Database `DrNutrizioNino` sull'host Windows; schema evoluto con script in `schema-migrations/` |
| Provider LLM | Ollama (locale), Claude, Azure OpenAI: estraggono i nutrienti da un'immagine, scelti dall'utente |
| `Dr.NutrizioNino.Api.IntegrationTest` | Test xUnit (356 casi da 200 metodi; le `Theory` contano un caso per riga di dati) con `WebApplicationFactory<Program>`; quelli con `Category=Unit` (15 file) girano senza database, anche in CI; gli altri richiedono un SQL Server raggiungibile |
| Browser | Client dell'utente: raggiunge il frontend tramite `nginx-proxy` |

Dentro l'API la struttura è a livelli: endpoint (`Endpoints/`) → servizi (`Services/`) → `DrRepository` (`Infrastructure/`, diviso in file parziali per dominio) → `DrNutrizioNinoContext`. Alcuni servizi (profilo, schede, obiettivo, avvio del database, conversioni di unità) usano direttamente `DrNutrizioNinoContext`. Il codice di autenticazione per chiave sta in `Mcp/`, `ServiceAuth/` e `DeviceAuth/`.

## 3. Decisioni

### Decisioni dell'utente (D)

| # | Tema | Decisione |
|---|---|---|
| D1 | App Android: tecnologia | Kotlin nativo con Room, come dr-photodrop; sorgente nel repository (`src/Dr.NutrizioNino.Android`). Piano 2026-12-04-app-android |
| D2 | App Android: rete | Solo LAN di casa, HTTP senza HTTPS, niente VPN né mDNS; nessuna pubblicazione su store. Piano 2026-12-04-app-android |
| D3 | App Android: visibilità | Il telefono scarica tutti gli alimenti e tutte le ricette, anche privati di altri utenti, in sola lettura; del diario solo quello dell'utente del token. Piano 2026-12-04-app-android |
| D4 | App Android: ricette | "Modifica" sul telefono crea sempre una nuova copia: il telefono non sovrascrive mai una ricetta del PC, quindi non ci sono conflitti. Piano 2026-12-04-app-android |
| D5 | App Android: diario | Si aggiunge, si corregge e si elimina anche ciò che arriva dal web; alla sincronizzazione vince l'ultima modifica. Piano 2026-12-04-app-android |
| D6 | Token dei dispositivi | Un token per dispositivo, legato all'utente e revocabile, gestito dalla pagina profilo del web (genera, elenca, revoca). Non si riusa la `X-Service-Key`, che ha un solo proprietario fisso. Piano 2026-12-04-app-android |
| D7 | Indirizzo del PC nell'app | Preimpostato in `gradle.properties` e modificabile nelle Impostazioni; l'API è pubblicata in LAN sulla porta 5076. Piano 2026-12-05-android-indirizzo-predefinito |
| D8 | Orario delle sezioni | Un orario di inizio per sezione, salvato nel DB e modificabile dal web; una sola regola per server e app (sezione 4, "Come funziona la sincronizzazione"). Valori iniziali scelti dall'utente. Piano 2026-12-05-sezioni-orario |
| D9 | Correzioni dell'audit di sincronizzazione | Cursore keyset al posto di `page`, margine di 5 secondi sul `serverTime`, indice univoco sull'orario delle sezioni, log SQL sensibili solo in Development. Piano 2026-12-05-audit-fix-sync |
| D10 | Retry su guasti transitori di SQL Server | `EnableRetryOnFailure` sul `DbContext`; le transazioni manuali stanno dentro la execution strategy. Piano 2026-12-05-sql-retry-on-failure |
| D11 | Diario e foto: app | Nessuna seconda app per il diario: è un ambito di dr-photodrop. Piano 2026-12-01-alimenti-foto-e-diario |
| D12 | Diario: totali | **Sostituita da D27.** In origine nessuno snapshot: i totali si calcolavano dalla vista `vw_DiaryDailyTotals` sui valori correnti dell'alimento, quindi una correzione dell'alimento correggeva anche il diario. Piano 2026-12-01-alimenti-foto-e-diario |
| D13 | Diario: ora e idempotenza | `EatenAt` è il momento del tocco sul telefono; l'`Id` generato dal telefono è la chiave unica della voce, così i tentativi ripetuti non creano doppioni. Piano 2026-12-01-alimenti-foto-e-diario |
| D14 | Alimento non ancora nel DB | La voce di diario è provvisoria (`FoodId` nullo, nome a testo libero) e compare nel backoffice come "da riconciliare". Piano 2026-12-01-alimenti-foto-e-diario |
| D15 | Problemi sugli alimenti | Tabella `FoodIssues`, salvata dal server in `create_food` e `update_food` e dal tool `report_food_issue`; visibile solo nella pagina Problemi per gli amministratori, mai sul telefono. Piano 2026-12-01-alimenti-foto-e-diario |
| D16 | Sicurezza delle scritture | Le scritture dei cataloghi richiedono autenticazione; l'accesso di servizio usa una chiave dedicata con permessi minimi. Piano 2026-12-01-alimenti-foto-e-diario |
| D17 | Conferma degli alimenti nella skill | Conferma cumulativa per lotto, con un solo "ok", poi rilettura dal DB. Piano 2026-12-01-alimenti-foto-e-diario, decisione 1 |
| D18 | Server MCP: esposizione | Nessuna esposizione pubblica: porta `127.0.0.1:5070`, nessuna rotta in nginx-proxy. Il server MCP è una superficie dell'API, non un repository dedicato (deroga motivata nel piano). Piano 2026-11-26-mcp-alimenti-da-etichetta. **Oggi l'accesso solo locale non è rispettato sulla porta 5076** (vedi sezione 11) |
| D19 | Ricette: modifica e clonazione | Modifica completa sempre consentita al proprietario, con avviso sull'uso nelle simulazioni; pulsante Clona. Piano 2026-12-02-ricette-modifica-clona |
| D20 | Dish → Recipe | Rotta `api/v1/dishes` rinominata `api/v1/recipes` senza alias; schema rinominato con `sp_rename`. Piano 2026-08-15-dish-to-recipe-rename |
| D21 | Confronto ricette | Da 2 a 3 ricette, sola lettura, solo valori assoluti; il limite sta nel validatore. Piano 2026-08-16-confronto-ricette |
| D22 | Scheda Sciaudone | Tabella storicizzata `SciaudoneCards`, una riga per misurazione, formule applicate alla lettera. **Dalla `FormulaVersion` 3 (D28) si calcola sul peso ideale.** Piano 2026-08-16-scheda-sciaudone |
| D23 | Fabbisogno personale | Un valore per utente, **dalla D32 storicizzato per giorno**, indicatore neutro senza semaforo, nessuna percentuale se non impostato. Oggi si chiama anche *obiettivo giornaliero* e può essere collegato alla scheda (D29). Piano 2026-07-21-fabbisogno-personale |
| D24 | Cache dell'estrazione Vision | Pulizia all'avvio e ogni 24 ore delle righe di `NutrientExtractionCache` scadute (TTL 1439 minuti, cioè 23 ore e 59 minuti, chiave `Vision:Cache:TtlMinutes`). Piano 2026-06-20-cache-cleanup-service |
| D25 | Avvio senza database | Un database irraggiungibile non impedisce l'avvio dell'API: stato su `GET api/v1/status`, retry su `POST api/v1/status/retry-database`. Piano 2026-06-30-db-startup-resilience |
| D26 | Peso cotto delle ricette | Salvato in grammi in `Recipes.CookedWeightGrams`, non come percentuale di resa; `WeightGrams` resta il peso effettivo letto da tutti. Ricalcolo e clone lo conservano, i nutrienti totali non cambiano. Piano 2026-12-06-peso-cotto-ricette |
| D27 | Diario: ricette, misure e snapshot | Il diario accetta alimenti e ricette (entità separate, nessun "Item" unificato) con quantità in grammi o in misura casalinga per alimento/ricetta; i nutrienti sono fotografati alla registrazione in `DiaryEntryNutrients` e i totali sommano gli snapshot, per uno storico stabile. Il calcolo sta in un servizio C# (`ItemNutrientCalculator`), non in una vista. Le misure si chiamano "misura" per non confonderle con le unità di misura globali. Android e sincronizzazione delle misure: fase 2. Piano 2026-12-10-misure-ricette-diario |
| D28 | Scheda Sciaudone sul peso ideale | `FormulaVersion` 3: kcal, proteine, grassi e rapporti g/kg si calcolano sul **peso ideale**, non su quello attuale. Servono peso ideale e altezza: se mancano la scheda non viene generata (nessun errore). Il peso attuale è facoltativo e si copia solo se presente (`SciaudoneCards.WeightKg` nullable). Le schede storiche (versioni 1 e 2) non vengono ricalcolate e mantengono il loro peso di calcolo. Avviso non bloccante `KcalBelowMinimum` sotto 1200 kcal. I carboidrati dell'obiettivo sono a quota residua `(kcal − 4P − 9F) / 4`; la costante 990 resta in `CarbsG`. Piano 2026-12-29-sciaudone-peso-ideale |
| D29 | Obiettivo collegato alla scheda | `NutritionalTargets.Source` (`Manual` o `Card`) e `SourceCardId` dicono da dove viene l'obiettivo. `POST users/me/nutritional-target/from-card` copia l'ultima scheda; alla prima scheda dell'utente, se non ha un obiettivo, questo si crea da solo nella stessa `SaveChanges`. Un obiettivo esistente non viene mai riscritto in automatico. **Dalla D31 il primo obiettivo nasce dalla scheda energetica, non più da questa.** Piano 2026-12-29-obiettivi-macro-profilo |
| D30 | Diario: dashboard e analisi | Due endpoint di sola lettura (`diary/days`, `diary/analysis`) sommano gli snapshot delle voci; l'analisi confronta da 1 a 8 giorni e li scompone per pasto. Nel frontend la pagina Diario ha la stessa forma delle Simulazioni (griglia delle giornate + dettaglio con nutrienti) e usa barre di avanzamento verso l'obiettivo (`MacroProgress`). Piani 2026-12-15-diario-analisi, 2026-12-15-diario-come-simulazioni e 2026-12-29-obiettivi-macro-profilo |
| D31 | Scheda energetica predefinita | Tabella `EnergyCards`: Mifflin-St Jeor sul peso attuale × livello di attività (allenamenti compresi) − deficit scelto (10, 20 o 25%), con previsione a intervallo verso il peso ideale. Serve la data di nascita (18–100 anni). La scheda Sciaudone resta come confronto e il suo storico non cambia. La pesata rapida (`POST users/me/profile/weight`) non modifica l'obiettivo. Piano 2026-12-30-scheda-energetica-progressi |
| D32 | Obiettivo storicizzato, fibre e range | `NutritionalTargets.ValidFrom`: ogni giorno del diario si confronta con l'obiettivo valido allora. Le fibre entrano nell'obiettivo. Il backend calcola il range corretto di ogni voce (`TargetRangeCalculator`); le barre lo mostrano con tacche su una scala 0–150%, senza semaforo, nell'ordine Kcal, Carboidrati, Proteine, Fibre, Grassi. Piano 2026-12-30-scheda-energetica-progressi |

Decisioni degli altri piani in `.ai/plans/` (correzioni di Vision, aggiornamenti di pacchetti, struttura delle cartelle, migrazione alle linee guida): non ricostruite una per una, Da verificare.

### Decisioni tecniche da warroom (T)

| # | Tema | Decisione |
|---|---|---|
| T1 | Elaborazione del diario da telefono | Deterministica: l'API inoltra il dato strutturato senza LLM e senza lanciare skill. Warroom 2026-12-01 |
| T2 | Elenchi sul telefono | Elenchi serviti dall'API come proxy, con cache offline sul telefono e indicazione "aggiornato il...". Warroom 2026-12-01 |
| T3 | Integrità dei dati | Indice univoco su `Supermarkets(Name)` con collation `CI_AI`; indice univoco filtrato su `FoodIssues(FoodId, Code, NutrientId)` per i problemi aperti; CHECK su gravità e stato; nessun trigger. Warroom 2026-12-01 |
| T4 | Conferma imposta dal server (MCP) | `create_food` e `update_food` accettano solo il token di conferma ricavato dalla stessa bozza di `preview_food` (HMAC del payload normalizzato, senza stato). Warroom 2026-11-26 |
| T5 | Base dei nutrienti (MCP) | Base canonica per 100 g/ml con conversione lato server; controlli di coerenza restituiti come avvisi; alias dei nutrienti risolti nel server. Warroom 2026-11-26 |
| T6 | Conflitti di sincronizzazione | Il server è l'autorità: perimetro "tutti gli alimenti e le ricette, solo il proprio diario" applicato dall'identità del token, mai da un `userId` nel body. Warroom 2026-12-04 |
| T7 | Ricalcolo delle ricette | Ricalcolo sincrono nella stessa transazione, senza broker. Warroom 2026-12-01 (piano ricette-modifica-clona) |
| T8 | Sorgente della voce di diario | Due chiavi esterne `FoodId` / `RecipeId` con CHECK "non entrambi" (scelta di ARCH, BE e DBADMIN) invece di `SourceType` + `SourceId` senza integrità referenziale (proposta di UI/UX). Warroom 2026-12-10 (piano misure-ricette-diario) |
| T9 | Calcolo dei nutrienti della voce | Servizio C# `ItemNutrientCalculator` invece di una vista SQL (proposta di DBADMIN); decisione dell'utente 2026-12-10 |
| T10 | App Android e misure | Android in fase 2 (proposta: fase 1); in fase 1 il sync accetta i campi nuovi come opzionali e le app vecchie non perdono dati. Warroom 2026-12-10 |

### Convenzioni dei pacchetti `dr-*` (C)

Pacchetti installati: `dr-guidelines`, `dr-dotnet-backend`, `dr-minimalapi`, `dr-efdb`, `dr-fe`.

| # | Tema | Decisione |
|---|---|---|
| C1 | Stack | .NET 11 (`net11.0`), C# 15, `Nullable` e `ImplicitUsings` attivi (`dotnet-project-type`) |
| C2 | Endpoint | Solo Minimal API come extension method in `Endpoints/`, route `api/v{version:apiVersion}/...`, metadata OpenAPI completi (`minimal-api-architecture`) |
| C3 | Validazione | Ogni body è validato con un validatore esplicito `IValidator<T>` (`input-validation`) |
| C4 | Logging | Logging strutturato con placeholder, Serilog, mai dati sensibili (`logging`, `serilog-logging`) |
| C5 | Dati sensibili | Credenziali mai in file committati: `appsettings.local.json` e `.env` locali, segnaposto nei file committati (`sensitive-data`) |
| C6 | Valori letterali | Costanti e configurazione al posto di valori sparsi (`no-hardcoded-values`) |
| C7 | Avvio resiliente | L'API parte anche con il database irraggiungibile (`database-startup-resilience`) |
| C8 | Organizzazione del codice | Un tipo per file; frontend con moduli per dominio e token di design (`code-organization`, `frontend-organization`, `design-tokens`) |
| C9 | Documentazione e piani | Piano su disco prima di agire, footer di revisione nei documenti (`plan-tracking`, `doc-versioning`) |
| C10 | Fine riga | File di testo in LF, normalizzati con `scripts/normalize-eol.ps1` (`line-endings`) |

## 4. Come funziona la sincronizzazione con l'app Android

```mermaid
sequenceDiagram
    participant A as App Android (WorkManager)
    participant API as API (api/v1/sync)
    participant DB as SQL Server
    A->>API: POST sync/diary (batch fino a 200, X-Device-Key)
    API->>DB: verifica hash del token, upsert per Id, last-write-wins
    API-->>A: esito per voce: created, updated, deleted, unchanged, rejected
    A->>API: POST sync/recipes (ricette nuove con Id del telefono)
    API->>DB: ricalcola peso e nutrienti, controlla nome univoco
    API-->>A: esito per ricetta
    A->>API: GET sync/lookups
    loop foods, recipes, diary
        A->>API: GET sync/{tipo}?since=...&cursor=...
        API->>DB: righe con updatedAt > since, ordine (updatedAt, id), 500 per pagina
        API-->>A: items, hasMore, nextCursor, serverTime
    end
    Note over A: salva since = serverTime della prima pagina solo a giro finito
```

Regole che valgono:

- **Il server decide l'identità.** L'utente è quello del token (`X-Device-Key`, confronto per hash SHA-256 sul DB): un `userId` nel body non esiste. Così il telefono non può scrivere il diario di un altro.
- **Il push precede il pull.** Le modifiche locali partono per prime, così il pull non le sovrascrive; una voce ancora "da inviare" non viene mai sovrascritta dal pull.
- **Il push è idempotente.** Diario e ricette hanno l'`Id` generato dal telefono: un tentativo ripetuto dà `unchanged`. Una voce con `modifiedAt` più vecchio della versione del server resta `unchanged` e il telefono rifà il pull del diario.
- **Le app vecchie, compresa la 1.3.0 attuale, non perdono le ricette del diario.** Il pull espone la voce di ricetta con `foodName` giusto e `foodId` nullo (l'app vecchia la vede provvisoria); se la rimanda corretta senza `foodId` né `recipeId`, il server conserva il `RecipeId`. I campi nuovi (`recipeId`, `measureLabel`, `measureQuantity`, `kcal`, e in push `measureId`) sono opzionali e i nutrienti non si accettano mai dal telefono.
- **Le ricette del telefono sono sempre nuove.** Un `Id` già esistente non viene mai sovrascritto; peso e nutrienti li ricalcola il server; un nome già usato o un alimento inesistente danno `rejected`.
- **Il cursore keyset evita le pagine che scalano.** Con `Skip` una riga modificata fra due pagine spostava le altre; il cursore `(updatedAt, id)` dell'ultima riga resta valido. `page` è ignorato quando c'è `cursor`.
- **`serverTime` ha un margine di 5 secondi.** `UpdatedAt` è assegnato al `SaveChanges`, non al commit: senza margine una scrittura lenta potrebbe sfuggire al `since` successivo. La sovrapposizione è innocua perché i merge sono idempotenti.
- **Le cancellazioni sono logiche.** `IsDeleted` più `UpdatedAt`: il pull le consegna come tombstone. `SyncTimestampInterceptor` aggiorna `UpdatedAt` a ogni salvataggio, anche sul padre quando cambia una riga figlia. Un alimento usato in una ricetta non si elimina (409).
- **La sezione del pasto ha una regola sola.** Fra le sezioni attive con orario vince quella con l'orario più alto non oltre l'ora del pasto; prima della prima vale l'ultima (giro di mezzanotte). La regola è in `Services/SectionClock.cs` (server) e `domain/SectionPicker.kt` (app); un indice univoco filtrato impedisce due sezioni attive con lo stesso orario.
- **Il PC spento non è un errore.** L'app mostra solo "N da inviare" e riprova al giro successivo; un 401 si segnala come "Token non valido o revocato" senza ritentare.

## 5. Come funziona il caricamento di un alimento dalla foto con MCP

```mermaid
sequenceDiagram
    participant U as Utente
    participant C as Claude Code (skill dr-inbox-alimenti)
    participant M as Server MCP (/mcp)
    participant DB as SQL Server
    U->>C: foto di etichetta frontale e tabella nutrizionale
    C->>M: get_catalogs, find_similar_foods
    C->>M: preview_food (bozza)
    M-->>C: riepilogo, avvisi, confirmationToken
    C->>U: riepilogo compatto del lotto
    U->>C: ok
    C->>M: create_food (bozza + token)
    M->>DB: scrive alimento e nutrienti, salva gli avvisi come FoodIssues
    M-->>C: id e link alla scheda
    C->>M: get_food (rilettura e confronto con la foto)
```

Regole che valgono:

- **La scrittura richiede la conferma.** `create_food` ricalcola il token sulla bozza e rifiuta se è cambiata: nessun alimento nasce senza che l'utente abbia visto il riepilogo.
- **I valori incerti si segnalano, non si indovinano.** Gli avvisi di coerenza (macro oltre 100 per 100 g, kcal che non tornano con i coefficienti UE di proteine, carboidrati, grassi, fibre, polioli e alcol, sale e sodio) finiscono in `FoodIssues` e nella pagina Problemi del backoffice, mai sul telefono.
- **L'accesso è protetto da chiave.** `/mcp` usa lo schema `McpApiKey` (header `X-Api-Key`, almeno 32 caratteri) e il rate limit `mcp` è di 60 richieste al minuto. Claude Code usa `127.0.0.1:5070`, ma `/mcp` risponde anche sulla porta `5076` dalla rete di casa: `docker-compose.yml` pubblica su entrambe la stessa porta interna `8080` e `Program.cs` non filtra porta né host. Lì lo proteggono la chiave, che viaggia in HTTP, e la regola del firewall limitata al profilo Privato. Nessuna rotta in nginx-proxy (dedotto dalla configurazione, non provato a runtime).
- **Il proprietario viene dalla configurazione.** Alimenti, marche e ricette creati via MCP appartengono a `Mcp:OwnerId`.
- **Le ricette si compongono da alimenti già presenti.** `find_similar_recipes` evita i doppioni, `create_recipe` calcola peso e nutrienti con lo stesso `RecipeService` del REST (nessun token di conferma: nessun valore letto da un'etichetta) e accetta il peso cotto facoltativo; `get_recipe` rilegge il risultato.

## 6. Come funziona la registrazione di un pasto da dr-photodrop

```mermaid
sequenceDiagram
    participant P as dr-photodrop
    participant API as API (api/v1/service)
    participant DB as SQL Server
    P->>API: GET service/lookups/foods, supermarkets, sections (X-Service-Key)
    API-->>P: elenchi di scelta (cache offline sul telefono)
    P->>API: POST service/diary/entries (Id del telefono, EatenAt del tocco)
    API->>DB: inserisce la voce (source photodrop), deduce la sezione con SectionClock
    API-->>P: 201 se nuova, 200 se già registrata
```

Regole che valgono:

- **Il proprietario è fisso.** Le voci appartengono a `Service:OwnerId`; senza `Service:ApiKey` e `Service:OwnerId` gli endpoint rispondono 401.
- **La voce è idempotente.** L'`Id` generato dal telefono è la chiave: i tentativi ripetuti non creano doppioni.
- **L'ora è quella del pasto.** `EatenAt` è l'istante del tocco, non dell'invio: fuori casa la voce può restare in coda per ore.
- **Alimento sconosciuto = voce provvisoria.** Senza `FoodId` né `RecipeId` serve il nome a testo libero; la voce si riconcilia dal backoffice e **ottiene lo snapshot alla riconciliazione**. Una voce che perde la sorgente per cancellazione **conserva il suo snapshot** e lo scala in proporzione se cambiano i grammi.
- **I nutrienti si fotografano alla registrazione.** Una voce con alimento o ricetta salva i suoi nutrienti (snapshot) in `DiaryEntryNutrients`; i totali del giorno sommano gli snapshot. Modificare l'alimento o la ricetta non riscrive il passato (vedi `endpoint-diary.md`).
- **Alimenti, ricette e misure.** Il diario accetta alimenti e ricette, in grammi o in misura casalinga ("2 × cucchiaio (40 g)"); i grammi di una misura li calcola il server (`ItemNutrientCalculator`, vedi `endpoint-measures.md`).

## 7. Come funziona l'estrazione dei nutrienti da un'immagine

```mermaid
sequenceDiagram
    participant W as Frontend (JWT)
    participant API as API (foods/extract-nutrients)
    participant DB as SQL Server
    participant L as Provider LLM
    W->>API: POST extract-nutrients (immagine base64, ProviderKey)
    API->>DB: cerca nella cache (hash immagine + provider)
    alt trovata
        DB-->>API: risultato in cache
    else assente
        API->>L: immagine e richiesta di estrazione
        L-->>API: nutrienti letti
        API->>DB: salva in cache
    end
    API-->>W: nutrienti riconosciuti e JSON grezzo
```

Regole che valgono:

- **L'utente valida ogni valore.** L'AI pre-compila i campi ma il salvataggio è un'azione dell'utente nel form.
- **La cache evita chiamate ripetute.** La chiave è hash dell'immagine più provider; `CacheCleanupService` elimina le righe scadute all'avvio e ogni 24 ore.
- **Il rate limit protegge i provider.** Il limiter `vision` ammette 3 richieste al minuto.
- **I provider sono intercambiabili.** `IVisionProvider` ha tre implementazioni (Ollama, Claude, Azure) scelte dal frontend con `ProviderKey`.

## 8. Come funziona l'avvio con il database non raggiungibile

```mermaid
flowchart TD
    avvio["Avvio dell'API"] --> prova["DatabaseStartupService.TryInitializeAsync<br/>connessione e seed dei ruoli"]
    prova -->|riuscito| pronto["API pronta"]
    prova -->|errore| degradato["API avviata in stato degradato<br/>errore loggato"]
    degradato --> stato["GET api/v1/status<br/>riporta lo stato"]
    degradato --> richiesta["Richiesta che usa il DB<br/>503 ProblemDetails"]
    stato --> retry["POST api/v1/status/retry-database"]
    retry --> prova
    pronto --> guasto["Guasto breve di SQL Server<br/>a runtime"]
    guasto --> ripetizione["EnableRetryOnFailure<br/>6 tentativi, attesa massima 30 s"]
```

Regole che valgono:

- **Il database non impedisce l'avvio.** Il processo resta vivo e diagnosticabile; il container `api` ha un healthcheck su `GET /api/v1/status`, che controlla solo il codice HTTP 200: il container risulta sano anche a database giù.
- **Il 503 non indica solo un database irraggiungibile.** `DatabaseExceptionHandler` traduce in 503 ogni `SqlException`, anche un errore sui dati (dedotto dal codice, non provato).
- **Il retry vale anche a runtime.** Le transazioni manuali stanno dentro `Database.CreateExecutionStrategy().ExecuteAsync(...)`, altrimenti EF solleva un'eccezione.

## 9. Modello dati

| Tabella | Colonne chiave | Vincoli e indici |
|---|---|---|
| `Foods` | `Id`, `Name`, `Quantity`, `Barcode`, `BrandId`, `UnitOfMeasureId`, `OwnerId`, `UpdatedAt`, `IsDeleted` | filtro globale su `IsDeleted`; indice `IX_Foods_UpdatedAt` |
| `Foods_Nutrients` | `FoodId`, `NutrientId`, `Quantity` | nutrienti per 100 g/ml |
| `Recipes` | `Id`, `Name`, `WeightGrams` (peso effettivo), `CookedWeightGrams` (facoltativo), `UnitOfMeasureId`, `IsNutritionStale`, `NutrientsCalculatedAt`, `OwnerId`, `UpdatedAt`, `IsDeleted` | filtro globale su `IsDeleted`; indice `IX_Recipes_UpdatedAt` |
| `RecipeIngredients` | `RecipeId`, `FoodId`, `QuantityGrams` | un alimento in una ricetta non è eliminabile |
| `Recipes_Nutrients` | `RecipeId`, `NutrientId` | nutrienti ricalcolati dal server |
| `FoodDiaryEntries` | `Id` (dal client), `UserId`, `EatenAt`, `SectionId`, `FoodId` o `RecipeId` (entrambi nulli = provvisoria), `FoodName`, `Grams`, `MeasureId`, `MeasureQuantity`, `MeasureLabel`, `NutrientsSnapshotAt`, `Source`, `UpdatedAt`, `IsDeleted` | CHECK su `Source` (`photodrop`, `web`, `android`); CHECK "non entrambi" su `FoodId`/`RecipeId`; CHECK sulla misura (`MeasureQuantity` > 0); FK `RecipeId` con `ON DELETE SET NULL`; FK `MeasureId` senza `SET NULL` (la cancellazione della misura azzera prima `MeasureId`, etichetta e quantità restano); indice `(UserId, UpdatedAt)` |
| `DiaryEntryNutrients` | `EntryId`, `NutrientId`, `Quantity` `decimal(12,4)` | PK `(EntryId, NutrientId)`; cancellazione a cascata con la voce; snapshot dei nutrienti della voce ai grammi mangiati |
| `PortionMeasures` | `Id`, `FoodId` o `RecipeId`, `Name`, `Grams`, `DisplayOrder`, `UpdatedAt` | CHECK: uno solo fra `FoodId` e `RecipeId`; `Grams` > 0; nome unico per alimento e per ricetta (indici univoci filtrati); cancellazione a cascata con la sorgente |
| `DailySimulationSections` | `Id`, `Name`, `DisplayOrder`, `IsActive`, `StartTime` | indice univoco filtrato su `StartTime` (`StartTime IS NOT NULL AND IsActive = 1`); sezioni globali, non per utente |
| `DailySimulations`, `DailySimulationEntries`, `DailySimulationEntryNutrients` | `UserId`, `SimulationId`, `SectionId`, `SourceType`, `SourceId`, `QuantityGrams`, `SnapshotAt` | le simulazioni lavorano su una copia delle ricette |
| `DeviceTokens` | `Id`, `UserId`, `Name`, `TokenHash` (32 byte), `CreatedAt`, `LastUsedAt`, `RevokedAt` | `UQ_DeviceTokens_TokenHash`; indice su `UserId`; cancellazione a cascata con l'utente; al massimo 10 token attivi per utente |
| `FoodIssues` | `Id`, `FoodId`, `Code`, `NutrientId`, `Severity`, `Source`, `BatchId`, `ResolvedAt` | unico filtrato su `(FoodId, Code, NutrientId)` per i problemi aperti |
| `Supermarkets` | `Id`, `Name` | `UQ_Supermarkets_Name` con collation `CI_AI` |
| `NutritionalTargets` | `UserId`, `ValidFrom`, kcal, macro e fibre, `IdealWeightKg`, `Source` (`Manual`/`Card`/`Energy`), `SourceCardId`, `SourceEnergyCardId` | unico su `(UserId, ValidFrom)`; FK `SourceCardId` senza `SET NULL` (più percorsi di cascata verso `AspNetUsers`, errore 1785) |
| `UserProfileEntries`, `SciaudoneCards` | misurazioni dell'utente e scheda calcolata (`IdealWeightKg`, `WeightKg` facoltativo, `CarbsResidualG`, `FormulaVersion`) | `UQ_SciaudoneCards_ProfileEntryId` |
| `EnergyCards` | dati di partenza e risultati congelati della scheda energetica, `Pace`, `DeficitPct`, `FormulaVersion` | nessun unico su `ProfileEntryId`: un cambio di ritmo crea un'altra scheda sulla stessa misurazione |
| Cataloghi: `Brands`, `Categories`, `Nutrients`, `UnitsOfMeasures`, `UnitConversions`, `FoodCategory`, `FoodSupermarket` | chiavi e relazioni dei cataloghi | `UQ` su coppia di unità in `UnitConversions` |
| `NutrientExtractionCache` | hash immagine, provider, risultato, `CreatedAt` | pulita da `CacheCleanupService` |
| Viste | `vw_DiaryDailyTotals`, `Foods_Dashboard`, `Recipes_Dashboard` | `vw_DiaryDailyTotals` somma gli snapshot di `DiaryEntryNutrients` (voci non cancellate); le griglie sono calcolate al volo |

```mermaid
erDiagram
    ApplicationUser ||--o{ FoodDiaryEntry : "UserId"
    ApplicationUser ||--o{ DeviceToken : "UserId"
    ApplicationUser ||--o{ DailySimulation : "UserId"
    ApplicationUser ||--o{ NutritionalTarget : "UserId"
    Brand ||--o{ Food : "BrandId"
    UnitOfMeasure ||--o{ Food : "UnitOfMeasureId"
    Food ||--o{ FoodNutrient : "FoodId"
    Nutrient ||--o{ FoodNutrient : "NutrientId"
    Food ||--o{ RecipeIngredient : "FoodId"
    Recipe ||--o{ RecipeIngredient : "RecipeId"
    Recipe ||--o{ RecipeNutrient : "RecipeId"
    Food ||--o{ FoodIssue : "FoodId"
    Food |o--o{ FoodDiaryEntry : "FoodId nullo = ricetta o provvisoria"
    Recipe |o--o{ FoodDiaryEntry : "RecipeId"
    Food |o--o{ PortionMeasure : "FoodId"
    Recipe |o--o{ PortionMeasure : "RecipeId"
    PortionMeasure |o--o{ FoodDiaryEntry : "MeasureId"
    FoodDiaryEntry ||--o{ DiaryEntryNutrient : "EntryId (snapshot)"
    Nutrient ||--o{ DiaryEntryNutrient : "NutrientId"
    DailySimulationSection ||--o{ FoodDiaryEntry : "SectionId"
    DailySimulationSection ||--o{ DailySimulationEntry : "SectionId"
    DailySimulation ||--o{ DailySimulationEntry : "SimulationId"
```

Note su stati e cancellazione:

- **`FoodDiaryEntries.Source`:** `photodrop` (dall'app dr-photodrop), `web` (dal frontend), `android` (dall'app Android).
- **`FoodIssues.Severity`:** `info`, `warning`, `error`. **`FoodIssues.Source`:** `mcp`, `skill`, `manual`. Un problema è aperto finché `ResolvedAt` è nullo.
- **Cancellazione:** `Foods`, `Recipes` e `FoodDiaryEntries` sono logiche (`IsDeleted`); i figli di una ricetta seguono il filtro del padre. `DeviceTokens` si revoca (`RevokedAt`) e si cancella a cascata con l'utente. Le altre tabelle si cancellano fisicamente.
- **`UpdatedAt`:** valorizzato da `SyncTimestampInterceptor` sulle entità sincronizzate. `ExecuteUpdate` e `ExecuteDelete` non passano dall'interceptor: chi li usa su queste tabelle imposta `UpdatedAt` da sé.

## 10. Cosa il sistema non fa

- **Non è esposto su Internet.** L'accesso è nella rete locale (porta 5076 per il telefono, solo profilo di rete Privato) e sul PC (`127.0.0.1:5070` per MCP, che però risponde anche sulla 5076, vedi sezione 11).
- **Non usa HTTPS verso il telefono.** Scelta dichiarata del piano per la LAN domestica; HTTPS, mDNS e VPN sono fuori perimetro.
- **Non pubblica l'app Android su store.** L'APK si installa a mano.
- **Non permette di modificare gli alimenti dal telefono.** Gli alimenti sono in sola lettura; si caricano dalle foto (skill e MCP) o dal web.
- **Non annida le ricette.** Una ricetta si compone solo di alimenti; i semilavorati (ricette dentro ricette) sono previsti nella fase 2.
- **Non sincronizza le misure con il telefono.** Il server invia grammi, etichetta e quantità della misura, ma l'app Android 1.3.0 legge solo i grammi; il selettore con le misure sul telefono è fase 2.
- **Non mostra il diario di un altro utente.** Il telefono scarica solo il diario dell'utente del token.
- **Non mostra i problemi sugli alimenti sul telefono.** Stanno solo nella pagina Problemi del backoffice (`Admin`).
- **Non revoca un JWT già emesso né emette refresh token.** La sessione web scade dopo 8 ore (vedi [authentication.md](authentication.md)); i token dei dispositivi invece si revocano subito.
- **Non usa le migration di EF Core.** Lo schema evolve con script SQL in `schema-migrations/` applicati con `sqlcmd`.
- **Non fa girare i test di integrazione in CI.** Servirebbe un SQL Server raggiungibile (vedi sezione 11).

## 11. Limiti noti

| Limite | Effetto | Come si rimedia |
|---|---|---|
| Il PC deve essere acceso e raggiungibile in LAN | Senza PC l'app lavora offline e accumula "N da inviare" | Si sincronizza appena il PC torna raggiungibile; prenotazione DHCP sul router per tenere fisso l'indirizzo |
| Orologio del telefono sfasato | "Vince l'ultima modifica" può dare un esito inatteso | L'app usa il massimo fra l'ora del telefono e l'ultima versione nota della voce; resta il limite sul confronto con altri client |
| HTTP in chiaro in LAN | Il token del dispositivo viaggia senza cifratura nella rete domestica | Rischio accettato nel piano; revoca immediata del token dalla pagina profilo |
| JWT non revocabile e senza refresh | Un token rubato vale fino a 8 ore; poi serve un nuovo login | Da verificare: nessun rimedio previsto nel codice |
| `/mcp` risponde anche sulla porta 5076 dalla rete di casa | La chiave `X-Api-Key`, in HTTP, e il firewall sul profilo Privato sono le sole protezioni (dedotto dalla configurazione, non provato a runtime) | Da decidere: filtrare `/mcp` per porta o host, oppure pubblicare per il telefono una porta interna distinta |
| Sul telefono le voci di diario di una ricetta sono provvisorie | Una voce di ricetta registrata dal web compare come "voce provvisoria" e non entra nel totale kcal (dedotto dal codice, non provato) | Fase 2 (app Android) |
| Nessun rate limit su `sync/*` e su `/login` | Un client in LAN o un attaccante può fare molte richieste | Da verificare: non previsto |
| I test di integrazione non girano in CI | Una regressione che tocca il database non è intercettata dalla pipeline | Eseguire `dotnet test` in locale prima della push; per la CI servirebbe un SQL Server di servizio |
| Dopo `docker compose up --build` la porta 80 dell'host può arrivare al container sbagliato (Docker Desktop) | Il sito mostra un altro servizio | `docker restart nginx-proxy` |
| Il margine di 5 secondi fa rileggere righe già viste | Pull con qualche riga ripetuta | Innocuo: i merge sono idempotenti |
| Le istruzioni di `dr-minimalapi` prescrivono Provider e `Filter.ToExpression()`; il codice usa `DrRepository` | Divergenza fra regola e codice | Da decidere con il team prima di allineare: tocca tutti i gruppi di endpoint |
| Dal frontend la riconciliazione delle voci provvisorie propone solo alimenti | Una voce provvisoria che è in realtà una ricetta non si riconcilia dalla web app | Fase 2; per ora si registra la voce con la ricetta |
| Gli errori `400` del diario sono mostrati col testo generico | L'utente non vede il motivo preciso del rifiuto | Fase 2: mostrare il `detail` dell'errore |
| Le misure di una ricetta sono in grammi fissi anche se cambia il peso finale | Dopo una modifica del peso cotto "1 fetta = 120 g" può non corrispondere più | Aggiornare le misure a mano; avviso previsto in fase 2 |
| Il calcolo sul peso ideale non corregge le schede storiche | Le schede con `FormulaVersion` 1 e 2 restano calcolate sul peso attuale; solo le misurazioni nuove usano la versione 3 | Registrare una nuova misurazione per avere la scheda sul peso ideale |
| Senza misurazione completa o data di nascita la scheda energetica non si calcola | La pagina profilo elenca i dati mancanti | Completare la misurazione e la data di nascita |
| Le misure non sono sincronizzate su Android | L'app non mostra né usa le misure; vede le voci con i grammi risolti | Fase 2 (app Android) |
| Nessun tool MCP per aggiungere misure a una ricetta | Le misure di una ricetta si creano solo dalla web app | Aggiungerle dalla pagina della ricetta |
| Indirizzo LAN predefinito nell'app scritto in `gradle.properties` | Se cambia l'IP del PC l'app non si connette | Correggere l'indirizzo nelle Impostazioni dell'app o in `gradle.properties` prima della build |

---
*Revisione v1.8 — 2026-12-30 15:42 — claude-sonnet-5-6 — esposizione di /mcp, healthcheck e 503, TTL cache Vision, app Android e voci di ricetta, conteggio test*
