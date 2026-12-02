# Piano: Server MCP "nutrizionino" — creare alimenti dalle foto delle etichette
Data: 2026-11-26
Stato: COMPLETATO (2026-11-26) — resta da osservare il primo create_food reale (criterio 6)
Branch: master (scelta utente)

## Obiettivo
Esporre dall'API un server MCP locale (`/mcp`, solo 127.0.0.1) con cui Claude Code — anche pilotato dal telefono via chat remota — legge le foto delle etichette e crea l'alimento dopo conferma esplicita dell'utente.

## Contesto e decisioni
- Flusso: foto in chat → Claude legge l'etichetta (visione propria, nessun upload) → `preview_food` (nessuna scrittura) → riepilogo all'utente → "ok" → `create_food` con il token della preview.
- Esposizione (scelta utente): nessuna esposizione pubblica. Porta pubblicata `127.0.0.1:5070` → container `8080`; niente rotta in nginx-proxy.
- Auth: header `X-Api-Key` (confronto a tempo costante) su schema dedicato `McpApiKey`, applicato solo a `/mcp`; il JWT degli utenti resta invariato. Alimenti creati con `OwnerId` da configurazione (`Mcp:OwnerId` = utente dell'utente).
- Precedente: dr-partsbin (`ModelContextProtocol.AspNetCore`, `MapMcp` stateless, `McpGuard`). Deroga alla regola "MCP in repo dedicato": l'MCP è una superficie dell'API stessa, non un consumatore; un repo separato duplicherebbe il dominio.
- Warroom 2026-11-26: conferma imposta dal server (token HMAC del payload normalizzato, stateless); base canonica per 100 g/ml con `basis` esplicito e conversione lato server; controlli di coerenza (macro ≤ 100 per 100 g, kcal ≈ 4P+4C+9G, sale ≈ sodio×2,5) restituiti come avvisi; alias nutrienti risolti nel server con errore esplicito sui nomi non risolti; riepilogo nello stesso ordine della scheda Vue (`PositionOrder`).
- Barcode: `FoodService.InsertFullFoodAsync` oggi scrive sempre `Barcode = null` (l'update invece lo salva). Il fix di una riga è incluso: senza, il barcode letto dalla foto andrebbe perso.

## Tool MCP
| Tool | Tipo | Scopo |
|---|---|---|
| `get_catalogs` | lettura | In una chiamata: nutrienti (id, nome, unità di default, ordine, alias), unità di misura, marche, categorie, supermercati |
| `find_similar_foods` | lettura | Nomi simili esistenti (riusa `FindSimilarNamesAsync`) |
| `get_food` | lettura | Scheda completa di un alimento (per correzioni) |
| `preview_food` | lettura | Valida, risolve alias e unità, converte porzione → 100 g/ml, controlla coerenza e duplicati; restituisce riepilogo + `confirmationToken` |
| `create_food` | scrittura | Stessi argomenti della preview + token; ricalcola il token e rifiuta se il payload è cambiato; restituisce id e link alla scheda |
| `update_food` | scrittura | Correzione parziale di un alimento esistente (stesso schema preview/token) |
| `quick_add_brand` | scrittura | Crea una marca se non esiste (case-insensitive), altrimenti restituisce quella esistente |

Istruzioni del server MCP (`ServerInstructions`): descrivono il flusso obbligatorio preview → conferma utente → create e chiedono di segnalare i valori incerti invece di indovinarli.

## Scope
### File da modificare / creare
- [x] `src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj` — pacchetto `ModelContextProtocol.AspNetCore`
- [x] `src/Dr.NutrizioNino.Api/Mcp/McpOptions.cs` — opzioni `Mcp` (ApiKey, OwnerId, FrontendBaseUrl)
- [x] `src/Dr.NutrizioNino.Api/Mcp/McpApiKeyAuthenticationHandler.cs` — schema `McpApiKey`
- [x] `src/Dr.NutrizioNino.Api/Mcp/McpGuard.cs` — validazione/errori → `McpException`
- [x] `src/Dr.NutrizioNino.Api/Mcp/NutrizioNinoTools.cs` — i 7 tool
- [x] `src/Dr.NutrizioNino.Api/Services/FoodDraftService.cs` — normalizzazione, alias, coerenza, duplicati, token
- [x] `src/Dr.NutrizioNino.Api/Models/FoodDraft*.cs` — DTO di input/riepilogo della bozza
- [x] `src/Dr.NutrizioNino.Api/Validators/FoodDraftValidator.cs` — validatore esplicito degli argomenti
- [x] `src/Dr.NutrizioNino.Api/Program.cs` — registrazioni, schema auth, `MapMcp("/mcp")`
- [x] `src/Dr.NutrizioNino.Api/Services/FoodService.cs` — fix `Barcode` in `InsertFullFoodAsync`
- [x] `src/Testing/Dr.NutrizioNino.Api.Test/FoodDraftServiceTest.cs` — test di normalizzazione, coerenza, token
- [x] `docker-compose.yml` — `ports: 127.0.0.1:5070:8080`
- [x] `.env.example` — `Mcp__ApiKey`, `Mcp__OwnerId`, `Mcp__FrontendBaseUrl` (segnaposto)
- [x] `.env` (locale, non committato) — valori reali; chiave generata casuale, mai stampata
- [x] `docs/endpoint-mcp.md` — nuovo: tool, flusso, configurazione, registrazione
- [x] `docs/card-Dr.NutrizioNino.Api.md` — riallineamento (sezione MCP)
- [x] Configurazione utente Claude Code (`claude mcp add --scope user`) — fuori dal repo

### Perimetro negativo
- Non toccherò: frontend Vue, endpoint REST esistenti (salvo il fix Barcode nel Service), schema DB (nessuna migration, nessun vincolo UNIQUE), VisionExtraction, nginx-proxy, altri container
- Nessuna esposizione pubblica, nessun OAuth
- Nessun segreto in file committati né in output

## Fasi

### Fase 1: Branch
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sessione
- **Precondizione**: piano approvato, working tree pulito
- **File**: —
- **Operazione**: comando git
- **Azione**: crea il branch scelto dall'utente da `master`
- **Tool ammessi**: git
- **Verifica passo**: `git branch --show-current` = branch scelto
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 1: <cosa>` in plan.md, non procedere

### Fase 2: Pacchetto e configurazione MCP
- **Stato**: [x]
- **Dipende da**: 1
- **Modello**: sessione
- **Precondizione**: versione di `ModelContextProtocol.AspNetCore` compatibile con net11 verificata su NuGet
- **File**: `Dr.NutrizioNino.Api.csproj`, `Mcp/McpOptions.cs`, `Mcp/McpApiKeyAuthenticationHandler.cs`, `Mcp/McpGuard.cs`
- **Operazione**: EDIT / CREATE
- **Azione**: aggiungi il pacchetto; opzioni `Mcp` validate all'avvio (ApiKey ≥ 32 caratteri, OwnerId non vuoto) solo se la sezione è presente; handler `X-Api-Key` con `CryptographicOperations.FixedTimeEquals`; `McpGuard` sul modello di dr-partsbin
- **Tool ammessi**: dotnet, NuGet
- **Verifica passo**: `dotnet build` exit 0
- **Su divergenza**: STOP

### Fase 3: FoodDraftService + validatore
- **Stato**: [x]
- **Dipende da**: 2
- **Modello**: sessione
- **Precondizione**: fase 2 [x]
- **File**: `Services/FoodDraftService.cs`, `Models/FoodDraft*.cs`, `Validators/FoodDraftValidator.cs`
- **Operazione**: CREATE
- **Azione**: input = nome, marca (id o nome), barcode, unità di riferimento (g/ml), `basis` (`Per100` | `PerServing` + `servingSize`), nutrienti `{name|nutrientId, value, unit, uncertain?}`, categorie, supermercati. Risolvi i nutrienti (id → nome canonico → alias), converti l'unità con `UnitConversionService` verso l'unità di default del nutriente, porta i valori a 100, calcola gli avvisi di coerenza, cerca i simili; token = HMAC-SHA256 del payload normalizzato canonico (chiave derivata da `Mcp:ApiKey`). Nomi non risolti / unità non convertibili → errore con elenco
- **Tool ammessi**: dr-mcp-dbschema (read-only) per verificare nutrienti, alias, unità
- **Verifica passo**: build exit 0
- **Su divergenza**: STOP

### Fase 4: Tool MCP e Program.cs
- **Stato**: [x]
- **Dipende da**: 3
- **Modello**: sessione
- **Precondizione**: fase 3 [x]
- **File**: `Mcp/NutrizioNinoTools.cs`, `Program.cs`, `Services/FoodService.cs`
- **Operazione**: CREATE / EDIT
- **Azione**: 7 tool della tabella con `Description` in inglese; `create_food`/`update_food` ricalcolano il token e chiamano `FoodService` (controllo nome duplicato lato server, log con `Subject=FoodName=<nome>`); `AddMcpServer().WithHttpTransport(Stateless).WithToolsFromAssembly()` + `ServerInstructions`; `MapMcp("/mcp").RequireAuthorization(policy McpApiKey)`; rate limit dedicato; fix `Barcode = foodInfo.Barcode`
- **Tool ammessi**: dotnet
- **Verifica passo**: build exit 0, `dotnet format ... --verify-no-changes` exit 0
- **Su divergenza**: STOP

### Fase 5: Test
- **Stato**: [x]
- **Dipende da**: 4
- **Modello**: sessione
- **Precondizione**: fase 4 [x]
- **File**: `src/Testing/Dr.NutrizioNino.Api.Test/FoodDraftServiceTest.cs`
- **Operazione**: CREATE
- **Azione**: test su conversione porzione → 100 g, conversione unità (mg/g), avviso kcal incoerente, token stabile e diverso al cambio di un valore, nome non risolto → errore
- **Tool ammessi**: dotnet test
- **Verifica passo**: `dotnet test` dei nuovi test exit 0
- **Su divergenza**: STOP

### Fase 6: Docker e configurazione locale
- **Stato**: [x]
- **Dipende da**: 4
- **Modello**: sessione
- **Precondizione**: fase 4 [x]
- **File**: `docker-compose.yml`, `.env.example`, `.env`
- **Operazione**: EDIT
- **Azione**: porta `127.0.0.1:5070:8080`; segnaposto in `.env.example`; in `.env` chiave casuale (PowerShell, mai stampata), `Mcp__OwnerId` letto via sqlcmd dall'utente indicato dall'utente, `Mcp__FrontendBaseUrl=http://nutrizionino.spectre.local`; `docker compose up -d --build api`
- **Tool ammessi**: docker, sqlcmd (read-only), PowerShell
- **Verifica passo**: container healthy; `POST http://127.0.0.1:5070/mcp` senza chiave → 401, con chiave → `tools/list` con 7 tool
- **Su divergenza**: STOP

### Fase 7: Registrazione in Claude Code e prova reale
- **Stato**: [x]
- **Dipende da**: 6
- **Modello**: sessione
- **Precondizione**: fase 6 [x]
- **File**: config utente Claude Code (fuori repo)
- **Operazione**: comando
- **Azione**: `claude mcp add --transport http --scope user nutrizionino http://localhost:5070/mcp --header "X-Api-Key: <chiave>"` (chiave letta da `.env`, non mostrata); prova `get_catalogs` e `preview_food` su un'etichetta di esempio; `create_food` solo con conferma dell'utente
- **Tool ammessi**: claude CLI
- **Verifica passo**: tool `mcp__nutrizionino__*` disponibili in una nuova sessione
- **Su divergenza**: STOP

### Fase 8: Documentazione
- **Stato**: [x]
- **Dipende da**: 4
- **Modello**: sessione
- **Precondizione**: fase 4 [x]
- **File**: `docs/endpoint-mcp.md`, `docs/card-Dr.NutrizioNino.Api.md`
- **Operazione**: CREATE / EDIT
- **Azione**: doc del server MCP (tool, flusso, config, registrazione, limiti); riallinea la card al codice (doc-versioning)
- **Tool ammessi**: nessuno
- **Verifica passo**: doc coerenti con i tool registrati
- **Su divergenza**: STOP

### Fase 9: Verifica finale e commit
- **Stato**: [x]
- **Dipende da**: 5, 6, 7, 8
- **Modello**: sessione
- **Precondizione**: fasi precedenti [x]
- **File**: plan.md
- **Operazione**: EDIT + commit
- **Azione**: verifica i criteri, `Stato: COMPLETATO`, commit sul branch (nessuna push senza richiesta)
- **Tool ammessi**: git
- **Verifica passo**: tutti i criteri [x]
- **Su divergenza**: STOP

## Criteri di verifica finale
- [x] `dotnet build` e `dotnet format --verify-no-changes` exit 0
- [x] Nuovi test verdi (15/15)
- [x] `/mcp` raggiungibile solo da 127.0.0.1:5070 (IP LAN: nessuna risposta); 401 senza chiave e con chiave errata
- [x] `create_food` rifiuta token assente o payload modificato (provato con token falso)
- [x] Valori per 100 g/ml (preview di prova: porzione 30 g → 100 g); barcode passato a `InsertFullFoodAsync`
- [ ] Alimento creato visibile nella UI Vue con OwnerId configurato — da osservare al primo uso reale (nessun create di prova per non sporcare il DB)
- [x] Nessun segreto in file committati o in output

## Note di esecuzione
- Fase 1: niente branch, l'utente ha scelto `master`.
- Test: file `FoodDraftCalculatorTest.cs` invece di `FoodDraftServiceTest.cs`. I calcoli puri (unità, porzione, coerenza, token) stanno in `Services/FoodDraftCalculator.cs`; il servizio resta solo I/O. La conversione mg↔g passa da `UnitConversionService` (DB) ed è stata provata end-to-end (kJ→kcal).
- Niente `FrontendBaseUrl`/link: la UI non ha una route di dettaglio dell'alimento; `create_food` restituisce id e messaggio.
- Registrazione: `claude mcp add --scope user nutrizionino` → `Connected`.
- Da segnalare: l'alias `Riboflavina` punta a Vitamina B12 (la riboflavina è la B2). Dato DB, fuori scope.
