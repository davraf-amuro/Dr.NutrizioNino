# Push della versione .NET 11 e deploy in Docker (schema spectre)

Stato: COMPLETATO (2026-11-26) — resta all'utente la voce hosts (passo 9)
Branch: master
Data: 2026-11-26

## Context
L'utente vuole pushare la versione attuale (migrazione dr-guidelines + .NET 11) e pubblicarla in Docker.
Il push è bloccato: `dotnet format --verify-no-changes` esce 2 per AV0029/AV0030 di Asp.Versioning 10.2.
La correzione suggerita (pacchetto `Asp.Versioning.OpenApi` 10.2.3) è incompatibile con .NET 11:
richiede `Microsoft.OpenApi [2.7.5, 3.0.0)`, mentre `Microsoft.AspNetCore.OpenApi` 11.0.0 richiede `[3.11.0, 4.0.0)`.
Scelta utente: severità a `suggestion`. Per Docker si replica lo schema già in uso sul PC (dr-partsbin, dr-mailroom).

## Parte A — Push
- [x] 1. `.editorconfig`: `dotnet_diagnostic.AV0029.severity = suggestion`, idem AV0030, con commento
   (incompatibilità Microsoft.OpenApi 2 vs 3; togliere quando esce Asp.Versioning.OpenApi per .NET 11)
- [x] 2. Gate: `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes` exit 0,
   `npm run lint` exit 0, controllo fine riga (`git ls-files --eol`) pulito
- [x] 3. Commit su `master` + `git push origin master`

## Parte B — Docker
Vincoli trovati:
- Connection string locale con Integrated Security → non usabile da Linux; serve login SQL
- `appsettings.local.json` (segreti) non escluso da `.dockerignore` → finirebbe nell'immagine
- Dockerfile API: restore con il solo csproj API → mancano Models csproj, `Directory.Build.props`, `global.json`
- L'app esegue la SP `dbo.Full_Nutrients_For_Food` → servono permessi oltre a read/write (coperti da db_owner)
- Ollama ascolta solo su 127.0.0.1 → Vision con Ollama non disponibile nel container (scelta utente: lasciare così;
  Claude/Azure via chiavi nel `.env`)

Passi:
- [x] 1. `.dockerignore`: escludi `**/appsettings.local.json`, `**/.env` (resta `.env.example` fuori dal contesto: non serve)
- [x] 2. `src/Dr.NutrizioNino.Api/Dockerfile`: copia `global.json`, `Directory.Build.props`,
   `Dr.NutrizioNino.Models/Dr.NutrizioNino.Models.csproj` prima del restore
- [x] 3. `src/Dr.NutrizioNino.WebVue/Dockerfile` (node 24 alpine build → nginx alpine) e `nginx/default.conf.template`,
   modellati su `E:\Davide\Progetti\dr-partsbin\fe\`: `/healthz`, `/api/` → `http://dr-nutrizionino-api:8080`
   con resolver Docker, `client_max_body_size` per le immagini Vision base64, cache `/assets/`, fallback SPA
- [x] 4. `docker-compose.yml` in radice, modellato su dr-partsbin: `api` (`build` contesto `.` + Dockerfile API,
   `ASPNETCORE_ENVIRONMENT=Production`, `env_file: .env`, `extra_hosts host.docker.internal:host-gateway`,
   healthcheck bash `/dev/tcp` su `/api/v1/status`) e `fe` (nessuna porta pubblicata, `depends_on: api`), rete esterna `spectre-net`
- [x] 5. `.env.example` committato, soli segnaposto: `ConnectionStrings__DrNutrizioNinoSql`, `Jwt__Secret`, `Vision__Claude__*`, `Vision__Azure__*`
- [x] 6. Login SQL come gli altri progetti: `dr-nutrizionino-user`, default DB `DrNutrizioNino`, `CHECK_POLICY = OFF`,
   utente nel DB con `db_owner`; via `sqlcmd -E`. Password casuale generata in PowerShell, passata a sqlcmd e scritta
   **solo** nel `.env` (mai stampata)
- [x] 7. `.env` locale (già ignorato da git): connection string `Server=host.docker.internal,1433;Database=DrNutrizioNino;
   User Id=dr-nutrizionino-user;...;Encrypt=True;TrustServerCertificate=True`, `Jwt__Secret` nuovo (64 byte casuali:
   le sessioni esistenti decadono), chiavi Vision copiate da `appsettings.local.json` senza mostrarle
- [x] 8. `C:\docker\nginx-proxy\conf.d\spectre.conf`: backup `spectre.conf.bak-2026-11-26`, blocco `nutrizionino.spectre.local`
   → `dr-nutrizionino-fe:80` con lo stesso stile (variabile `$upstream`), `docker exec nginx-proxy nginx -t` e reload
- [ ] 9. **Utente (admin)**: `127.0.0.1  nutrizionino.spectre.local` nel file hosts
- [x] 10. `docker compose up -d --build`, verifica
- [x] 11. Commit dei file Docker su `master` (gate di push) e push

## Perimetro negativo
- Nessun segreto in file committati né in output
- Non si toccano altri container, configurazione SQL Server (oltre al login), Ollama, codice applicativo
- Niente Graylog (sink non presente tra i pacchetti), niente HTTPS, niente CI/registry
- I container in esecuzione degli altri progetti non vengono riavviati (solo reload di nginx-proxy)

## Verifica
- `dotnet format --verify-no-changes` exit 0; push riuscito (A e B)
- `docker compose ps`: `dr-nutrizionino-api` e `dr-nutrizionino-fe` healthy
- `curl http://nutrizionino.spectre.local/healthz` → 200; `.../api/v1/status` → 200
- Login dalla UI e lista alimenti caricata (prova dell'utente nel browser)
- `docker run --rm --entrypoint ls dr-nutrizionino-api:latest /app` senza `appsettings.local.json`
- `git ls-files` senza `.env`; altri siti spectre (`partsbin.spectre.local/healthz`) ancora 200 dopo il reload
