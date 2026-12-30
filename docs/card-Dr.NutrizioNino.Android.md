# Card: Dr.NutrizioNino.Android

App Android nativa e offline-first di Dr.NutrizioNino: consulta gli alimenti, tiene il diario e crea ricette sul telefono, poi si sincronizza con il PC in LAN.

## Identificazione
- **Progetto:** Dr.NutrizioNino.Android (`it.davraf.nutrizionino`)
- **Solution:** — (progetto Gradle, non incluso in `Dr.NutrizioNino.sln`)
- **Workspace:** —
- **Repository:** https://github.com/davraf-amuro/Dr.NutrizioNino
- **Tipo Applicazione:** App Android nativa (Kotlin + Jetpack Compose)
- **Pattern Architetturale:** Offline-first: database locale Room, coda di invio (outbox con flag `pending`), sincronizzazione con WorkManager
- **Versione Corrente:** 1.3.0 (`versionName`, `versionCode` 2 in `app/build.gradle.kts`)
- **Owner/Team:**
- **Referente:** Davide Raffagli
- **Contatto Supporto:**

## Stack Tecnologico
- **Linguaggio Principale:** Kotlin 2.4.21
- **Framework:** Jetpack Compose (Material 3, BOM 2026.11.01), Navigation Compose
- **Build tool:** Gradle 9.9.2 (wrapper), Android Gradle Plugin 9.5.3, KSP 2.3.14
- **Livelli API:** `minSdk` 26, `targetSdk` 36, `compileSdk` 37.1
- **Java:** JDK 21 per la build, bytecode Java 17

## Dipendenze

### Progetti Interni
- `Dr.NutrizioNino.Api` — backend consumato via HTTP; il contratto di sincronizzazione è in `src/Dr.NutrizioNino.Api/Models/SyncModels.cs`

### Pacchetti Esterni
Versioni da `gradle/libs.versions.toml`.

| Pacchetto | Versione | Scopo |
|-----------|----------|-------|
| androidx.room (runtime, ktx, compiler) | 2.8.5 | Database locale SQLite |
| androidx.work (work-runtime-ktx) | 2.12.0 | Sincronizzazione in background |
| com.squareup.okhttp3:okhttp | 5.5.1 | Client HTTP |
| kotlinx-serialization-json | 1.13.0 | JSON dei DTO di sincronizzazione |
| kotlinx-coroutines-android | 1.11.0 | Concorrenza |
| androidx.security:security-crypto | 1.1.0 | Token del dispositivo cifrato (chiave nell'Android Keystore) |
| androidx.navigation:navigation-compose | 2.10.2 | Navigazione tra schermate |
| androidx.activity:activity-compose | 1.13.0 | Entry point Compose |
| androidx.lifecycle (viewmodel-compose, runtime-compose) | 2.11.1 | ViewModel e stato |
| junit, okhttp mockwebserver, kotlinx-coroutines-test | 4.13.2 / 5.5.1 / 1.11.0 | Test unitari |

## Database
| Connection String Key | Nome Database | Tipo | Server/Host | Username | Provider/ORM |
|-----------------------|---------------|------|-------------|----------|--------------|
| — | `nutrizionino.db` | SQLite sul telefono | locale all'app | — | Room, schema versione 2 (`MIGRATION_1_2` aggiunge `sections.startSeconds`; schemi esportati in `app/schemas/`) |

> La tabella `sync_state` conserva i `since` dei pull (`foods.since`, `recipes.since`, `diary.since`) e l'esito dell'ultimo giro.

## Servizi Esterni
| Tipo | Nome/Endpoint | Protocollo | Autenticazione | Scopo/Descrizione |
|------|---------------|------------|----------------|-------------------|
| API interna | Dr.NutrizioNino.Api — `api/v1/sync/*`, indirizzo impostato nell'app (preimpostato da `nutrizionino.defaultServerUrl` in `gradle.properties`) | HTTP in chiaro (LAN domestica) | header `X-Device-Key` con il token del dispositivo | Pull incrementale di sezioni, unità, nutrienti, marche, alimenti, ricette, diario; push di diario e ricette |

## Funzioni e regole

| Area | Regola |
|------|--------|
| Alimenti | Sola lettura: ricerca per nome o marca, scheda con i nutrienti per 100 g/ml |
| Ricette | Create dagli alimenti; "Modifica" salva sempre una nuova copia (nome univoco "(copia)", "(copia 2)", ...), i nutrienti li ricalcola il PC; limiti: peso totale al massimo 9999,99 g e al massimo 100 ingredienti; "Elimina dal telefono" per le ricette mai arrivate al PC (da inviare o rifiutate), eseguita fuori da un giro di sincronizzazione (`SyncEngine.exclusive`): se nel frattempo il PC l'ha ricevuta, non viene eliminata e l'app lo segnala; una ricetta rifiutata si può anche correggere e reinviare. Il peso cotto non è gestito dall'app |
| Diario | Aggiungi, correggi, elimina (anche le voci del web); grammi da 0,1 a 5000 (`GramsRules`, limiti da `Config`); last-write-wins; voce provvisoria a testo libero se manca l'alimento; l'app non registra ricette, e le voci di ricetta registrate dal web compaiono come provvisorie e non entrano nel totale kcal (dedotto dal codice, non provato) |
| Sezione del pasto | Dedotta dall'orario di inizio delle sezioni, con la stessa regola del server (`domain/SectionPicker.kt` e `Services/SectionClock.cs`) |
| Visibilità | Tutti gli alimenti e tutte le ricette, anche privati di altri utenti; del diario solo quello dell'utente del token |
| Sincronizzazione | Ordine: push diario, push ricette, pull lookups, alimenti, ricette, diario. Pull con `since` e cursore keyset `nextCursor`; `serverTime` della prima pagina diventa il `since` successivo a giro finito |
| Quando | WorkManager su rete non a consumo: un lavoro dopo ogni modifica e uno periodico ogni 30 minuti, più il pulsante manuale |

## Struttura del codice

| Cartella (`app/src/main/java/it/davraf/nutrizionino/`) | Contenuto |
|--------------------------------------------------------|-----------|
| `data/db/` | Database Room: entità, DAO, migrazione |
| `data/remote/` | `SyncApi` (OkHttp) e DTO del contratto |
| `data/sync/` | `SyncEngine`, `PagePuller` (cursore), `SyncRules` (esiti del push, regole del pull), `Timestamps` |
| `data/` | `AppRepository` (tra cui `deleteUnsyncedRecipe`), `SaveRecipeResult`, `SettingsStore` (indirizzo e token cifrato) |
| `domain/` | Regole pure: `SectionPicker`, `RecipeRules`, `GramsRules`, `NutrientMath`, `DiaryGrouping` |
| `ui/` | Schermate Compose: diario, alimenti, ricette, impostazioni, componenti comuni |
| `work/` | `SyncWorker` e `SyncScheduler` |

## Comandi

| Comando | Effetto |
|---------|---------|
| `.\gradlew.bat assembleDebug` | Compila l'APK in `app/build/outputs/apk/debug/app-debug.apk` |
| `.\gradlew.bat testDebugUnitTest` | Test unitari (50) |
| `.\gradlew.bat lint` | Lint Android (`abortOnError = true`) |

Requisiti e passi completi: [README dell'app](../src/Dr.NutrizioNino.Android/README.md).

## Configurazione e Hosting
- **Entrypoint:** `app/src/main/java/it/davraf/nutrizionino/MainActivity.kt`
- **Configurazione:** `local.properties` (non versionato, percorso dell'SDK); `gradle.properties` con `nutrizionino.defaultServerUrl`, che entra nella build come `BuildConfig.DEFAULT_SERVER_URL`; il token si incolla nelle Impostazioni dell'app e resta solo sul telefono
- **Rete:** HTTP in chiaro (`network_security_config` con `cleartextTrafficPermitted`): l'app parla solo con l'indirizzo impostato
- **Lato PC:** API sulla porta `5076` (`docker-compose.yml`, `5076:8080`) e regola del firewall di Windows in ingresso TCP 5076 solo per il profilo Privato
- **Ambiente Test:** non pubblicato
- **Ambiente Produzione:** non pubblicato — l'APK di debug si installa a mano sul telefono; nessuna pubblicazione su store

---
*Revisione v1.2 — 2026-12-30 15:42 — claude-sonnet-5-6 — voci di ricetta nel diario del telefono*
