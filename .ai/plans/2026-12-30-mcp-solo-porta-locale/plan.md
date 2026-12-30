# Piano: /mcp solo sulla porta locale
Data: 2026-12-30
Stato: COMPLETATO
Branch: plan/scheda-energetica-progressi (scelta utente con l'approvazione del piano, 2026-12-30)
Agenti paralleli: 1

## Obiettivo
`/mcp` risponde solo a questo PC (`127.0.0.1:5070`), non più sulla 5076 usata dall'app Android. Verificato il 2026-12-30: oggi risponde `401` su entrambe le porte.

## Decisioni
- **T1** L'API ascolta su due porte interne: `8080` (sito, app Android, dr-photodrop) e `8082` (MCP). Compose pubblica `127.0.0.1:5070:8082` e lascia `5076:8080`. L'indirizzo usato da Claude Code non cambia.
- **T2** Con `Mcp:Port` impostata, `/mcp` su un'altra porta dà `404`, prima dell'autenticazione. Si confronta la porta reale della connessione (`Connection.LocalPort`), non l'header `Host`, che il client può falsificare.
- **T3** Senza `Mcp:Port` (sviluppo, dove l'API ascolta su localhost) nessuna restrizione e un avviso nel log fuori da Development.
- **T4** HTTP resta: su `127.0.0.1` il traffico non esce dal PC, un certificato non aggiunge protezione.

## Scope
- [x] `src/Dr.NutrizioNino.Api/Mcp/McpPortMiddleware.cs` — nuovo
- [x] `src/Dr.NutrizioNino.Api/Mcp/McpOptions.cs` — `Port` (1-65535, facoltativa) e percorso `/mcp` come costante
- [x] `src/Dr.NutrizioNino.Api/Program.cs` — validazione, middleware prima dell'autenticazione, commento
- [x] `docker-compose.yml` — `ASPNETCORE_HTTP_PORTS=8080;8082`, `Mcp__Port=8082`, porta pubblicata, commenti
- [x] `src/Dr.NutrizioNino.Api/Dockerfile` — `EXPOSE 8082`
- [x] `test/Dr.NutrizioNino.Api.IntegrationTest/McpPortMiddlewareTest.cs` — nuovo, `Category=Unit`
- [x] Documenti (più `endpoint-status.md` e la voce healthcheck, smentita dalla prova): `architettura.md` (diagramma, D18, nuova decisione, limite noto rimosso), `authentication.md`, `endpoint-mcp.md`, `endpoint-brands.md`, `onboarding.md`, `card-Dr.NutrizioNino.Api.md`, `README.md` (conteggio dei test)

### Perimetro negativo
- Non toccherò: app Android, dr-photodrop, nginx-proxy, frontend, chiavi e `.env`, strumenti MCP, regole del firewall.
- Nessun rilascio di questa modifica: su richiesta dell'utente, prima di iniziare è stato rilasciato il commit `420a65e` (senza la chiusura di `/mcp`). La protezione vale dal prossimo rilascio.
- HTTPS in casa è un lavoro a parte: riguarda tutte le app dietro nginx-proxy e l'app Android.

## Fasi
### Fase 1: Codice e test
- **Stato**: [x]
- **Azione**: opzione, middleware, registrazione; test su porta giusta, porta sbagliata, porta non configurata, altri percorsi non toccati, header `Host` falsificato
### Fase 2: Compose e Dockerfile, prova in un container temporaneo
- **Stato**: [x]
- **Azione**: immagine con tag di prova e container separato su porte libere legate a `127.0.0.1`, con chiavi fittizie e senza database reale. Alla fine rimuovo container e immagine di prova
### Fase 3: Documenti
- **Stato**: [x]
### Fase 4: Verifica isolata, gate, un solo commit
- **Stato**: [x]
- **Modello**: opus per la verifica

## Criteri di verifica finale
- [x] Container di prova: `/mcp` sulla porta interna 8082 dà `401` senza chiave e `200` a `initialize` con la chiave; su 8080 dà `404` anche con la chiave giusta e con `Host` falsificato
- [x] `/api/v1/status` risponde su 8080
- [x] `docker compose config` valido; healthcheck invariato
- [x] Build, tutti i test, `dotnet format`, eslint e fine riga con exit code 0
- [x] Nessun documento descrive ancora `/mcp` come raggiungibile sulla 5076
- [x] Container attivi non modificati da questo piano; nessun push
