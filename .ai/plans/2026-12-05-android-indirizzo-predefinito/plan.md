# Piano: indirizzo del PC preimpostato nell'app Android e API raggiungibile in LAN
Data: 2026-12-05
Stato: COMPLETATO
Branch: plan/app-android (stesso lavoro dell'app, non ancora committato)
Collegato a: [.ai/plans/2026-12-04-app-android/plan.md](../2026-12-04-app-android/plan.md)

## Obiettivo
L'utente chiede di preimpostare IP e porta nell'app. Oggi però l'API in Docker è pubblicata solo su `127.0.0.1:5070` (server MCP): dal telefono non è raggiungibile. Serve una porta in LAN, come photodrop (`5075:8080`, regola firewall "dr-photodrop API 5075", profilo Privato).

## Valori
- IP del PC sulla Wi-Fi: `192.168.178.42` (rilevato il 2026-12-05). Consigliata una prenotazione DHCP sul router, altrimenti l'indirizzo può cambiare.
- Porta LAN dell'API: `5076` (accanto alla 5075 di photodrop).
- Indirizzo preimpostato nell'app: `http://192.168.178.42:5076`, modificabile nelle Impostazioni.

## Scope
- `docker-compose.yml` — aggiunta della porta `"5076:8080"` al servizio api, con commento; resta `127.0.0.1:5070:8080` per l'MCP
- `src/Dr.NutrizioNino.Android/gradle.properties` — proprietà `nutrizionino.defaultServerUrl` (valore centralizzato, niente IP nel codice Kotlin)
- `src/Dr.NutrizioNino.Android/app/build.gradle.kts` — `buildConfigField DEFAULT_SERVER_URL` dalla proprietà
- Impostazioni dell'app (`SettingsStore` e schermata) — indirizzo vuoto → valore preimpostato; pulsante "Ripristina predefinito"
- `README.md` dell'app — dove si cambia l'indirizzo preimpostato
- Regola firewall Windows (porta 5076 TCP in ingresso, solo profilo Privato): **comando fornito all'utente**, richiede privilegi di amministratore

### Perimetro negativo
Non tocco: `127.0.0.1:5070` (MCP), nginx-proxy, photodrop, codice dell'API. Nessun commit.

## Fasi
### Fase 1: Porta LAN in docker-compose
- **Stato**: [x]
- **Verifica**: `docker compose config` valido; dopo `docker compose up -d` (a cura dell'utente o su conferma) `curl http://192.168.178.42:5076/api/v1/status` → 200
- **Esito 2026-12-05**: `docker compose up -d --build api fe` eseguito (codice nuovo + porta 5076); container `0.0.0.0:5076->8080` e `127.0.0.1:5070->8080`; `/api/v1/status` su 192.168.178.42:5076 → 200 `databaseReady:true`; `/api/v1/sync/lookups` senza token → 401; DB del container = `DrNutrizioNino` su host.docker.internal (stesso delle migration). Nota: `/health` non esiste (404), il percorso di stato è `/api/v1/status`

### Fase 2: Indirizzo preimpostato nell'app
- **Stato**: [x]
- **Verifica**: `gradlew assembleDebug testDebugUnitTest` exit 0; test che l'impostazione vuota restituisca il predefinito

### Fase 3: Firewall
- **Stato**: [x] — regola creata dall'utente il 2026-12-05, verificata: Enabled, Inbound, Allow, Private, TCP 5076
- **Azione**: comando `New-NetFirewallRule -DisplayName "Dr.NutrizioNino API 5076" -Direction Inbound -Protocol TCP -LocalPort 5076 -Profile Private -Action Allow` da eseguire come amministratore
- **Verifica**: `Get-NetFirewallRule -DisplayName "Dr.NutrizioNino API 5076"` abilitata

## Criteri di verifica finale
- [x] App appena installata: indirizzo già compilato `http://192.168.178.42:5076`
- [x] "Prova connessione" dal telefono in Wi-Fi riuscita (prova dell'utente, 2026-12-05: sincronizzazione completa, alimenti scaricati)
- [x] Build e test Android exit 0; fine riga LF
