# Piano: app Android di Dr.NutrizioNino con sincronizzazione in Wi-Fi di casa
Brief: [briefs/20261204-01.md](../../../briefs/20261204-01.md)
Data: 2026-12-04
Stato: COMPLETATO (approvato dall'utente il 2026-12-04; prova dal telefono confermata il 2026-12-10)
Branch: plan/app-android (da master, scelta utente)

## Obiettivo
App Android offline-first, versione ridotta di Dr.NutrizioNino: alimenti in consultazione, creazione di ricette dagli alimenti, diario alimentare (giornata + pasti). Sincronizzazione col PC quando il telefono è nella Wi-Fi di casa e il PC è acceso.

## Decisioni (warroom + utente, 2026-12-04)
- **Tecnologia**: Kotlin nativo + Room, come dr-photodrop (pattern di coda offline già collaudato; codice scritto per questo progetto, non copiato).
- **Sorgente**: nel repo, `src/Dr.NutrizioNino.Android`.
- **Rete**: solo LAN di casa, HTTP senza HTTPS. API comunque protette da un **header di autenticazione** con token per dispositivo, legato all'utente e revocabile (non la `X-Service-Key`, che ha un solo proprietario fisso). Sicurezza non approfondita oltre questo (richiesta utente).
- **Conflitti sulle ricette**: "modifica" sul telefono = **nuova copia** (stessa logica della clonazione esistente). Il telefono non sovrascrive mai una ricetta del PC → nessun conflitto.
- **Diario**: scritto solo dal proprietario; upsert idempotente sull'`Id` generato dal telefono (già così in `FoodDiaryEntry`).
- **Server autorità**: perimetro "tutti gli alimenti e le ricette, solo il proprio diario" applicato sul server dall'identità del token, mai da un `userId` nel body.
- **Rilascio in due tappe**: M1 = alimenti + diario; M2 = ricette.

## Decisioni sul perimetro (utente, 2026-12-04)
- **Visibilità**: il telefono scarica **tutti** gli alimenti e **tutte** le ricette, anche quelli privati di altri utenti (sola lettura). Il diario: solo quello dell'utente del token.
- **Diario**: dal telefono si aggiunge, corregge ed elimina, anche voci inserite dal web; alla sync vince l'ultima modifica.
- Il telefono scarica anche il proprio diario già presente sul PC.
- Token dispositivo gestiti dalla pagina profilo dell'app web (genera, elenca, revoca).

## Scope
### File da creare / modificare (principali)
- `schema-migrations/2026-12-04_android-sync.sql` — colonne `UpdatedAt`, `IsDeleted` su Foods, Recipes, FoodDiaryEntries; indici `(UpdatedAt)` e `(UserId, UpdatedAt)`; tabella `DeviceTokens` (hash del token, utente, nome dispositivo, creato, ultimo uso, revocato); valore `android` nel CHECK di `FoodDiaryEntries.Source`
- `src/Dr.NutrizioNino.Api/Infrastructure/Models/*` + `Configurations/*` — nuove proprietà, entità `DeviceToken`, filtro globale su `IsDeleted`
- `src/Dr.NutrizioNino.Api/Infrastructure/` — interceptor `SaveChanges` che aggiorna `UpdatedAt`; cancellazioni di Foods/Recipes/diario diventano logiche
- `src/Dr.NutrizioNino.Api/DeviceAuth/` — handler header `X-Device-Key` (hash + confronto a tempo costante come `ServiceApiKeyAuthenticationHandler`), claim `NameIdentifier` = utente del token
- `src/Dr.NutrizioNino.Api/Endpoints/SyncEndpoints.cs` + `Services/SyncService.cs` + `Validators/Sync*` — `api/v1/sync/*`
- `src/Dr.NutrizioNino.Api/Endpoints/DeviceTokenEndpoints.cs` — gestione token (JWT utente)
- `src/Dr.NutrizioNino.Models/Dto/Sync*.cs` — contratto di sincronizzazione
- frontend Vue: sezione "Dispositivi" nella pagina profilo
- `test/Dr.NutrizioNino.Api.IntegrationTest/` — test di sync e autorizzazione
- `src/Dr.NutrizioNino.Android/` — nuova app
- `docs/` — endpoint di sync, guida all'app, aggiornamento architettura

### Perimetro negativo
- Non toccherò: endpoint `diary/*` e `service/*` esistenti (photodrop continua a funzionare), server MCP, estrazione da foto, `.github/workflows/ci.yml` (piano `ci-net11-test`), sotto-modulo `tools/dr-mcp-dbschema`, progetto dr-photodrop.
- Nessun HTTPS, mDNS o VPN in questo piano. Nessuna pubblicazione dell'APK su store.

## Contratto di sincronizzazione (bozza, fissato in Fase 2)
- `GET sync/lookups` — sezioni pasto, unità, catalogo nutrienti, marche (piccoli, sempre completi)
- `GET sync/foods?since=<ts>&page=<n>` — alimenti visibili con nutrienti per 100 g/ml, inclusi i cancellati (`isDeleted`) dopo `since`; paginato
- `GET sync/recipes?since=&page=` — ricette visibili con ingredienti e nutrienti calcolati
- `GET sync/diary?since=&page=` — solo voci dell'utente del token
- `POST sync/diary` — batch di voci (upsert/elimina per `Id`), proprietario forzato dal token, `Source = android`
- `POST sync/recipes` — batch di ricette **nuove** (id dal telefono, idempotente); i nutrienti li ricalcola il server
- Risposte con `serverTime` da usare come prossimo `since`; limiti di dimensione per batch e pagina

## Fasi

### Fase 0: Branch
- **Stato**: [x]
- **Azione**: `git switch master` poi `git switch -c plan/app-android` (il branch `plan/skill-nutrition-coach` resta col suo commit; `ci.yml` modificato segue nel working tree, non toccato)
- **Verifica**: `git branch --show-current`

### Fase 1: Migration DB
- **Stato**: [x]
- **Dipende da**: 0
- **File**: `schema-migrations/2026-12-04_android-sync.sql`
- **Azione**: script idempotente (`IF COL_LENGTH ... IS NULL`); `UpdatedAt datetime2 NOT NULL DEFAULT sysutcdatetime()` valorizzato sui dati esistenti; `IsDeleted bit NOT NULL DEFAULT 0`; indici; `DeviceTokens`; CHECK `Source` esteso. Eseguito subito con `sqlcmd` sul DB di sviluppo; schema verificato con `db-schema`
- **Verifica**: colonne e tabella presenti; righe esistenti con `UpdatedAt` valorizzato

### Fase 2: Modello, interceptor, contratto DTO
- **Stato**: [x]
- **Dipende da**: 1
- **Azione**: proprietà sulle entità, `HasQueryFilter(!IsDeleted)`, delete → soft delete nei repository, interceptor `UpdatedAt`; DTO `Sync*` in `Dr.NutrizioNino.Models`
- **Verifica**: `dotnet build`; test esistenti verdi (le cancellazioni web continuano a sparire dalle liste)

### Fase 3: Autenticazione dispositivo + gestione token
- **Stato**: [x]
- **Dipende da**: 2
- **Azione**: handler `X-Device-Key`, policy `DeviceOnly`; endpoint JWT per generare (token mostrato una sola volta, salvato come hash), elencare, revocare; aggiornamento `LastUsedAt`; sezione "Dispositivi" nel profilo Vue
- **Verifica**: test integrazione: senza header 401, token revocato 401, token valido → identità dell'utente giusto

### Fase 4: Endpoint di sincronizzazione
- **Stato**: [x]
- **Dipende da**: 3
- **Azione**: `SyncEndpoints` + `SyncService` + validatori `IValidator<T>`; logging strutturato con `Subject` = `UserId=<id>`; paginazione; limiti batch
- **Verifica**: test integrazione: pull incrementale con `since`, cancellati come tombstone, diario di un altro utente mai restituito né modificabile, push ripetuto idempotente, ricetta nuova con nutrienti ricalcolati

### Fase 5 (M1): App Android — base, alimenti, diario
- **Stato**: [x]
- **Dipende da**: 4 (contratto); può partire in parallelo dalla Fase 2 sul contratto DTO
- **Modello**: agente dedicato (file disgiunti dal backend)
- **Azione**: progetto Gradle Kotlin in `src/Dr.NutrizioNino.Android` (Compose, Room, WorkManager, client HTTP); impostazioni (indirizzo PC, token dispositivo); DB locale alimenti/lookups/diario con outbox; schermate: Alimenti (ricerca, scheda nutrienti, data ultimo aggiornamento), Diario (giorno, pasti per sezione, inserimento rapido con recenti e preferiti, modifica ed eliminazione); sync automatica su Wi-Fi + pulsante manuale; indicatore discreto "da inviare" / "ultima sincronizzazione", nessun errore se il PC è spento; copy senza linguaggio colpevolizzante
- **Verifica**: build APK; prova da telefono: offline → inserimento pasti → rientro in Wi-Fi → voci visibili sul web

### Fase 6 (M2): App Android — ricette
- **Stato**: [x]
- **Dipende da**: 5
- **Azione**: download ricette; creazione ricetta da alimenti (ingredienti in grammi, nutrienti calcolati localmente per anteprima); "modifica" = nuova copia; push in outbox
- **Verifica**: ricetta creata offline compare sul web con nutrienti ricalcolati dal server; modifica di una ricetta del PC crea una copia, l'originale resta intatto

### Fase 7: Documentazione
- **Stato**: [x] uscita con la v1.3.0 (commit b7ac0ef): `docs/endpoint-sync.md`, `docs/endpoint-device-tokens.md`, `docs/card-Dr.NutrizioNino.Android.md`, onboarding, architettura
- **Dipende da**: 4, 6
- **Azione**: `/dr-professor` — endpoint di sync, guida all'app (installazione APK, token, sincronizzazione), architettura, onboarding (cartella Android)
- **Verifica**: documenti con footer di revisione

## Deviazioni registrate in esecuzione
- Contratto di sync in `src/Dr.NutrizioNino.Api/Models/SyncModels.cs` (come `DiaryModels.cs`), non in `Dr.NutrizioNino.Models/Dto`.
- Migration estesa: viste `Foods_Dashboard`, `Recipes_Dashboard`, `vw_DiaryDailyTotals` escludono `IsDeleted` (`CREATE OR ALTER`).
- Cancellazione alimento: logica; rifiutata con 409 se ingrediente di una ricetta (prima: errore FK mostrato come 503); voci di diario collegate tornano provvisorie (come ON DELETE SET NULL).
- Push del diario: `ModifiedAt` del telefono decide l'ultima modifica (versione server più recente → `unchanged`, riallineata dal pull).
- Backend (Fasi 3-4): tetto di 10 dispositivi attivi per utente (409 oltre); push ricetta con nome già usato → `rejected`; `FoodId` inesistente con `FoodName` → voce provvisoria. `Subject` aperto con `BeginScope` ma non visibile nei log finché l'`outputTemplate` Serilog non lo include (punto aperto).
- App Android (Fasi 5-6): package `it.davraf.nutrizionino`; OkHttp + kotlinx.serialization; token in EncryptedSharedPreferences; cleartext HTTP consentito in generale (Android non limita a sottoreti); push `unchanged` → pull completo del diario; sezione preselezionata dall'ora per parole chiave nel nome. Build, 24 test unitari e lint: exit 0. Non ancora provata su telefono.
- **Fuori perimetro M2**: ricette nel diario (`FoodDiaryEntry` ha solo `FoodId`; servirebbe `RecipeId` a schema). Sviluppo futuro.

## Esecuzione con più agenti
Fasi 1–4 (backend) in serie nella sessione. Fase 5 a un agente dedicato appena il contratto DTO della Fase 2 è fissato: file disgiunti (`src/Dr.NutrizioNino.Android/`). Su Copilot/Codex: tutto in serie.

## Criteri di verifica finale
- [x] Gate di push: `dotnet format` sul progetto API → exit 0; `npm run lint` frontend → exit 0; build Gradle dell'app → exit 0 — 2026-12-10 su a414269: `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes` → 0; `npm run lint` → 0; `gradlew assembleDebug testDebugUnitTest lint` → 0
- [x] Test di integrazione nuovi e esistenti verdi — `dotnet test test/Dr.NutrizioNino.Api.IntegrationTest` → 0 (238 superati)
- [x] Nessun endpoint di sync accessibile senza token valido; diario sempre filtrato dall'identità del token — gruppo `api/v1/sync` con `RequireAuthorization(DeviceKeyAuthenticationHandler.PolicyName)`, `SyncAuthorizationTest` verde
- [x] Endpoint `diary/*` e `service/*` di photodrop invariati e funzionanti — `ServiceAndDiaryAuthorizationTest` verde (54 test di autorizzazione)
- [x] Flusso M1 e M2 provati dal telefono (confermato dall'utente il 2026-12-10)
- [x] Nessuna credenziale committata (token solo come hash nel DB, indirizzo e token sul telefono nelle impostazioni) — `git grep` di chiavi letterali: nessun risultato
- [x] Fine riga LF sui file nuovi — controllo index: zero righe
