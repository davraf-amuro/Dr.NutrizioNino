# Dr.NutrizioNino Android

Versione ridotta e offline-first di Dr.NutrizioNino per il telefono. Si sincronizza con il PC quando il telefono è nella Wi-Fi di casa e il PC è acceso.

- **Alimenti**: sola consultazione (ricerca per nome o marca, scheda con i nutrienti per 100 g/ml, data dell'ultimo aggiornamento dal PC).
- **Sezione del pasto**: proposta dall'orario di inizio di ogni sezione (scaricato dal PC, modificabile dalla pagina Sezioni dell'app web, riservata agli amministratori), con la stessa regola del server: vince la sezione con l'orario più alto non oltre l'ora del pasto; prima della prima sezione vale l'ultima (giro di mezzanotte); senza orari si propone la prima per ordine di visualizzazione. L'utente può sempre cambiarla.
- **Diario**: giornata, pasti raggruppati per sezione, totale kcal calcolato sul telefono; inserimento rapido con alimenti recenti, voce provvisoria a testo libero, correzione ed eliminazione (anche delle voci scaricate dal PC).
- **Ricette**: elenco di tutte le ricette, creazione dagli alimenti con anteprima dei nutrienti. "Modifica" salva sempre una **nuova** ricetta (copia) con un nome univoco: "<nome> (copia)", poi "(copia 2)" e così via, senza distinguere maiuscole e minuscole; il telefono non sovrascrive mai una ricetta del PC. Limiti come sul PC: al massimo 9999,99 g e 100 ingredienti; lo stesso alimento inserito due volte somma le quantità. Una ricetta creata sul telefono e mai arrivata al PC (da inviare o rifiutata) si elimina con **Elimina dal telefono**, solo in locale; se nel frattempo il PC l'ha ricevuta, l'app non la elimina e lo dice. Il peso cotto delle ricette si imposta dal web.
- **Impostazioni**: indirizzo del PC, token del dispositivo, prova connessione, sincronizzazione manuale.

## Build

Requisiti: JDK 21 (`JAVA_HOME`) e Android SDK con piattaforma `android-37.1` e build-tools `37.0.0`. Crea `local.properties` (non versionato) con `sdk.dir=<percorso SDK>`.

```powershell
$env:JAVA_HOME = 'C:\Program Files\Android\openjdk\jdk-21.0.8'
.\gradlew.bat assembleDebug testDebugUnitTest lint
```

Versione dell'app: 1.3.0 (`versionCode` 2, `app/build.gradle.kts`). I test unitari sono 50 (regole di dominio e di sincronizzazione). L'APK è in `app/build/outputs/apk/debug/app-debug.apk`. Scheda tecnica dell'app: [`docs/card-Dr.NutrizioNino.Android.md`](../../docs/card-Dr.NutrizioNino.Android.md). Versioni: AGP 9.5.3, Kotlin 2.4.21, KSP 2.3.14, Gradle 9.9.2 (wrapper), Compose BOM 2026.11.01, Room 2.8.5, WorkManager 2.12.0, OkHttp 5.5.1, Navigation Compose 2.10.2; minSdk 26, targetSdk 36; package `it.davraf.nutrizionino`. Lo schema Room è esportato in `app/schemas/` (versione 2: migrazione `MIGRATION_1_2` aggiunge `sections.startSeconds`).

## Installazione dell'APK

1. Copia `app-debug.apk` sul telefono (cavo, cartella condivisa) oppure `adb install -r app-debug.apk`.
2. Consenti l'installazione da origini sconosciute per l'app con cui apri il file.

## Configurazione

1. Nell'app web, pagina profilo, sezione "Dispositivi": genera un token (viene mostrato una sola volta).
2. Sul telefono, scheda **Impostazioni**: l'indirizzo del PC è già compilato (vedi sotto); incolla il token (campo password, con "Mostra token").
3. Tocca **Prova connessione**, poi **Sincronizza ora**.

**Indirizzo preimpostato.** Viene dalla proprietà `nutrizionino.defaultServerUrl` in `gradle.properties` (formato `http://<ip-del-pc>:5076`) ed entra nella build come `BuildConfig.DEFAULT_SERVER_URL`. Se cambia l'IP del PC, si corregge nelle Impostazioni dell'app (il valore salvato vince) oppure in `gradle.properties` prima della build; "Ripristina indirizzo predefinito" rimette quello della build. Conviene una prenotazione DHCP sul router per il PC.

**Lato PC.** L'API è raggiungibile dal telefono sulla porta `5076` (`docker-compose.yml`, `5076:8080`), con una regola del firewall di Windows in ingresso limitata al profilo di rete Privato:

```powershell
New-NetFirewallRule -DisplayName "Dr.NutrizioNino API 5076" -Direction Inbound -Protocol TCP -LocalPort 5076 -Profile Private -Action Allow
```

Il token resta solo sul telefono (cifrato con una chiave dell'Android Keystore) e non è mai scritto nel codice né nei log.

## Come funziona la sincronizzazione

Contratto: `api/v1/sync/*` con header `X-Device-Key` (vedi `src/Dr.NutrizioNino.Api/Models/SyncModels.cs` e [`docs/endpoint-sync.md`](../../docs/endpoint-sync.md)). I token dei dispositivi si gestiscono dalla pagina profilo ([`docs/endpoint-device-tokens.md`](../../docs/endpoint-device-tokens.md)).

Ordine di un giro: push diario, push ricette, pull lookups, pull alimenti, pull ricette, pull diario.

- **Modifiche locali**: ogni voce di diario o ricetta nuova/corretta/eliminata resta "da inviare" (outbox = flag `pending` su Room) finché il PC non risponde. Esiti `created/updated/deleted/unchanged` la tolgono dall'outbox; `rejected` la toglie ma mostra il motivo sulla voce. `unchanged` (il PC ha una versione più recente) fa rifare il pull completo del diario.
- **Pull incrementale**: pagine richieste con `?since=<ISO>&cursor=<opaco>` (prima pagina senza cursore, poi `nextCursor` finché `hasMore`); `since` = `serverTime` della prima pagina, salvato solo a giro finito. Una riga illeggibile viene registrata nel log (tipo e id) e fa fallire il giro. Limiti locali allineati al server: grammi del diario 0,1-5000; ricette fino a 9999,99 g e 100 ingredienti, nome univoco. Una ricetta rifiutata dal PC si può correggere e reinviare oppure eliminare (solo sul telefono); lo stesso vale per una ancora da inviare, e l'eliminazione aspetta la fine del giro di sincronizzazione in corso. Le righe `isDeleted` vengono rimosse in locale. Una voce con modifiche ancora in outbox non viene mai sovrascritta dal pull.
- **Quando**: WorkManager, rete non a consumo (Wi-Fi): un lavoro dopo ogni modifica e uno periodico ogni 30 minuti; più il pulsante manuale.
- **PC spento o irraggiungibile**: nessun errore invasivo, solo l'indicatore "N da inviare · Ultima sincronizzazione: ...". **401**: messaggio "Token non valido o revocato" nelle impostazioni, senza ritentare a raffica.

## Limiti

- Rete in chiaro (HTTP, LAN domestica): `network_security_config` permette il cleartext in generale, perché Android non consente di limitarlo a sottoreti private arbitrarie. L'app parla solo con l'indirizzo impostato.
- L'app non registra ricette nel diario (il PC sì). Le voci di ricetta registrate dal web compaiono come "voce provvisoria" e non entrano nel totale kcal (dedotto dal codice, non provato).
- Gli alimenti sono sola lettura; la scheda mostra i nutrienti nell'ordine del catalogo.
- Se l'orologio del telefono è sfasato, "l'ultima modifica vince" può dare un esito inatteso.
- Dipendenze deprecate segnalate dal compilatore (`ListItem`, `PasswordVisualTransformation`, `EncryptedSharedPreferences`): funzionano, da aggiornare in futuro.
