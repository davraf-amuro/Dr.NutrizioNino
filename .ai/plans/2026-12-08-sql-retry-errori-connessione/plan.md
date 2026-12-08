# Piano: ritentare anche la connessione rifiutata (errori 0 e 1225)
Data: 2026-12-08
Stato: COMPLETATO
Branch: plan/sql-retry-errori-connessione, da `master` (approvato dall'utente)
Collegato a: [../2026-12-05-sql-retry-on-failure/plan.md](../2026-12-05-sql-retry-on-failure/plan.md)

## Obiettivo
Il retry deve scattare anche con il servizio SQL fermo, senza bloccare avvio e `GET /status`.

## Scope
### File da modificare
- [x] `src/Dr.NutrizioNino.Api/Infrastructure/SqlResilience.cs` — errori aggiuntivi e timeout del probe
- [x] `src/Dr.NutrizioNino.Api/Program.cs` — `errorNumbersToAdd`
- [x] `src/Dr.NutrizioNino.Api/Services/DatabaseStartupService.cs` — limite di 15 s su avvio e probe

### Perimetro negativo
- Non toccherò: repository, `docker-compose.yml`, frontend, app Android, cartella principale, container in uso
- Niente push, niente PR

## Fasi
### Fase 1: modifiche
- **Stato**: [x]
### Fase 2: build, test, format, misura con porta chiusa
- **Stato**: [x]
### Fase 3: commit locale
- **Stato**: [x]

## Criteri di verifica finale
- [x] Porta chiusa: più tentativi, da Windows e da container Linux
- [x] API con SQL irraggiungibile: avvio e `GET /status` entro circa 15 s
- [x] Build, test, format puliti
- [x] Un commit locale, nessun push

## Esito verifiche
- Porta chiusa: 7 tentativi, circa 117 s (1225 da Windows, 0 da container Linux)
- API con SQL irraggiungibile: in ascolto dopo 15,7 s; `GET /status` risponde in 15-16 s
- Build 0 errori, test 238/238 (DB temporaneo poi eliminato), `dotnet format` exit 0
- Limite noto: il seed dei ruoli non riceve il token; se SQL cade tra `CanConnect` e il seed, avvio e `retry-database` aspettano tutti i tentativi
