# Server MCP — alimenti dalle foto delle etichette e ricette

L'API espone un server MCP (Model Context Protocol) su `/mcp`. Serve a creare e correggere alimenti partendo dalle foto delle confezioni e a comporre ricette da alimenti già presenti.

Il flusso tipico parte dal telefono: l'app Android dr-photodrop deposita le foto degli alimenti nella cartella `inbox/alimenti`, la skill `dr-inbox-alimenti` le legge con la visione di Claude Code (che gira su questo PC) e chiama i tool MCP `nutrizionino` in locale, che a loro volta usano i servizi dell'API. Si può anche inviare le foto nella chat remota con Claude Code. Nessuna immagine passa dall'API. I problemi sui nutrienti si vedono solo nel backoffice (pagina Problemi), mai sul telefono.

## Flusso

1. Claude legge tutte le foto: fronte, tabella nutrizionale, barcode.
2. Chiama `get_catalogs` una volta e `find_similar_foods` con il nome del prodotto.
3. Il negozio si trova o si crea con `quick_add_supermarket`, la marca con `quick_add_brand` (solo se l'utente è d'accordo).
4. Chiama `preview_food` con i valori **così come sono stampati**, la base (`per100` oppure `perServing` + `servingSize`) e le unità dell'etichetta. I valori illeggibili vanno marcati `uncertain`, non indovinati.
5. Mostra il riepilogo all'utente (valori per 100, avvisi, alimenti simili) e chiede conferma. Con più foto nello stesso lotto: un solo elenco compatto numerato (nome · marca · negozio · kcal · n. avvisi) e una sola conferma cumulativa; le righe con avvisi o valori incerti restano escluse finché non le conferma.
6. Solo dopo il "sì" chiama `create_food` (o `update_food`) con la stessa bozza, il `confirmationToken` e lo stesso `batchId` per tutto il lotto.
7. Ciò che si vede solo sulla foto (valore illeggibile, foto ambigua, negozio mancante) va in `report_food_issue`.
8. Rilegge ogni alimento con `get_food`, confronta con l'etichetta, poi `list_food_issues` per il riepilogo.

Il token è un HMAC del contenuto normalizzato e non viene salvato da nessuna parte (stateless). Se la bozza cambia anche di un solo valore, il token non corrisponde più e il salvataggio viene rifiutato: serve una nuova preview. Così la conferma dell'utente è imposta dal server, non lasciata alla disciplina del modello.

## Tool

| Tool | Scrive | Descrizione |
|---|:---:|---|
| `get_catalogs` | — | Nutrienti (id, nome, unità di salvataggio, alias da etichetta) nell'ordine della scheda web, unità, marche, categorie, supermercati |
| `find_similar_foods` | — | Fino a 8 alimenti con nome simile (minimo 2 caratteri) |
| `get_food` | — | Dati attuali di un alimento, valori per 100. Mostra **sempre** i 7 nutrienti obbligatori UE, anche a 0, `openIssues` e le `measures` (misure casalinghe salvate, `origin` = `saved`) |
| `preview_food` | — | Valida la bozza, risolve nomi e alias, converte unità e porzione → 100, controlla coerenza e duplicati; elenca in `measures` le misure che verranno create; restituisce riepilogo e token |
| `create_food` | ✅ | Crea l'alimento e poi le sue misure; richiede il token della preview. Risposta con `measures` create e `measureWarnings`. Parametro facoltativo `batchId` |
| `update_food` | ✅ | Corregge un alimento: i campi null restano invariati, i nutrienti elencati sostituiscono il valore; aggiunge le misure della bozza; richiede il token. Parametro facoltativo `batchId` |
| `quick_add_brand` | ✅ | Restituisce la marca con quel nome (senza distinguere maiuscole) o la crea |
| `quick_add_supermarket` | ✅ | Restituisce il supermercato con quel nome (senza distinguere maiuscole e accenti) o lo crea. Risposta `{ id, name, created }`. Max 50 caratteri |
| `report_food_issue` | ✅ | Registra un problema visto solo sulla foto: `foodId`, `code`, `message`, `severity` (`info`/`warning`/`error`, default `warning`), `nutrient?`, `batchId?`. Idempotente: con lo stesso (alimento, codice, nutriente) già aperto restituisce quello. Risposta `{ id, created }` |
| `list_food_issues` | — | Problemi registrati (max 200, dal più recente): `foodId?`, `batchId?`, `status` = `open` (default), `resolved`, `all` |
| `find_similar_recipes` | — | Fino a 8 ricette con nome simile (minimo 2 caratteri): `id`, `name`, `weightGrams` |
| `get_recipe` | — | Dettaglio di una ricetta: `id`, nome, `usageCount` (simulazioni che la contengono), peso effettivo (`weightGrams`), peso cotto (`cookedWeightGrams`, `null` se non indicato), ingredienti (`foodId`, `foodName`, `quantityGrams`), nutrienti **totali** della ricetta e `measures` (misure casalinghe: `id`, `name`, `grams`, `displayOrder`) |
| `create_recipe` | ✅ | Crea una ricetta da alimenti esistenti: `name`, `ingredients` [`foodId`, `quantityGrams`], `cookedWeightGrams?`. Peso e nutrienti li calcola il server. Il risultato è quello di `get_recipe` (con `measures`, vuote alla creazione) |

### Avvisi strutturati e problemi

`preview_food` restituisce i warning in due forme:

- `issues`: `[{ code, nutrient?, message }]`, con i codici stabili sotto;
- `warnings`: le stesse frasi come lista di stringhe, per compatibilità.

`create_food` e `update_food` salvano i warning come problemi (`FoodIssues`, source `mcp`, con il `batchId` dato) e li elencano nella risposta in `issues: [{ code, message }]`. Un problema aperto è unico per (alimento, codice, nutriente). `update_food` chiude da solo (`ResolvedBy = system`) i problemi `mcp` che non compaiono più fra i warning; quelli di altre sorgenti si chiudono solo dalla pagina Problemi. I problemi non bloccano nulla e non vanno mai mostrati sul telefono. Dettagli e REST: `endpoint-food-issues.md`.

| Codice | Regola |
|---|---|
| `SAT_GT_FAT` | saturi maggiori dei grassi |
| `SUGAR_GT_CARB` | zuccheri maggiori dei carboidrati |
| `MACRO_GT_100` | somma dei macro oltre 101 g su 100 g (100 + 1 di tolleranza) |
| `KCAL_MISMATCH` | energia lontana da quella calcolata |
| `SALT_SODIUM_MISMATCH` | sale diverso da sodio × 2,5 |
| `UNCERTAIN_VALUE` | valore marcato `uncertain` (con `nutrient`) |
| `SERVING_CONVERTED` | valori convertiti dalla porzione (severità `info`) |
| `DUPLICATE_NAME` | nome già presente: solo nella preview, non si salva |
| `UNREADABLE_VALUE`, `PHOTO_AMBIGUOUS`, `STORE_MISSING` | usati dalla skill con `report_food_issue` |

### Misure casalinghe

Le misure ("1 misurino = 30 g", vedi `endpoint-measures.md`) appartengono all'alimento. La bozza (`FoodDraft`) ha un campo facoltativo `measures: [{ name, grams }]`:

- **Validazione** (`FoodDraftValidator`, stesse regole dell'API REST): al massimo 20 misure; `name` da 1 a 50 caratteri; `grams` maggiore di 0 e al massimo 5000; nessun nome ripetuto nella bozza.
- **Porzione dell'etichetta.** Con `basis` = `perServing` e `servingSize` valorizzato, la porzione stampata sull'etichetta è proposta come misura **"porzione (etichetta)"** con quei grammi (`origin` = `label`). La proposta è **saltata** se una misura della bozza o già salvata ha lo stesso peso (confronto a 2 decimali) o se esiste già una misura con quel nome. Non viene proposta nemmeno se `servingSize` supera 5000 g, il massimo di una misura.
- **`preview_food`** elenca in `measures` `[{ name, grams, origin, note? }]` le misure che verranno create: `origin` = `draft` (indicata nella bozza) o `label` (porzione dell'etichetta). Una misura il cui nome esiste già sull'alimento ha una `note` ("Already on this food...") e non verrà creata. **Le misure entrano nel token di conferma**: cambiarle richiede una nuova preview.
- **`create_food` e `update_food`** salvano prima l'alimento, poi creano le misure con il proprietario MCP. Il risultato riporta `measures` (quelle create) e `measureWarnings` (nome già presente, misura non creata, errore di scrittura). Un problema su una misura **non annulla** il salvataggio dell'alimento, già avvenuto. `update_food` aggiunge soltanto: le misure esistenti non si rimuovono né si modificano (si fa dall'interfaccia web o con `PUT/DELETE measures/{id}`).
- **`get_food`** mostra le misure salvate in `measures` (`origin` = `saved`); `get_recipe` e `create_recipe` le riportano in `measures`. Non esiste un tool per aggiungere misure a una ricetta: si fa dall'interfaccia web.

### Ricette

Flusso: `find_similar_recipes` per evitare doppioni, elenco degli ingredienti con i grammi mostrato all'utente, conferma esplicita, `create_recipe`, rilettura con `get_recipe`. Non c'è token di conferma: i valori non vengono letti da un'etichetta ma calcolati dal server dagli alimenti (valore per 100 × grammi / 100), con lo stesso `RecipeService` dell'endpoint REST.

`cookedWeightGrams` serve quando il peso finale è diverso dalla somma degli ingredienti (acqua persa in cottura): la ricetta si salva con quel peso, i nutrienti totali restano uguali e cambiano i valori per 100 g. È diverso da `PATCH api/v1/recipes/{id}/quantity`, che riduce anche i nutrienti in proporzione. Il peso cotto ha una colonna propria: ricalcolo e clone lo conservano, il PUT lo sostituisce o lo rimuove (regola completa in `endpoint-recipes.md`). `get_recipe` restituisce i totali: per 100 g si divide per `weightGrams` e si moltiplica per 100.

### Valori a zero

`Foods_Nutrients` contiene sempre tutti i nutrienti del catalogo: quelli non dichiarati valgono 0. `get_food` nasconde gli zeri dei nutrienti facoltativi ma mostra sempre Energia, Grassi, Grassi Saturi, Carboidrati, Zuccheri, Proteine e Sale, così la rilettura dopo il salvataggio li confronta con l'etichetta. Un nutriente assente da una lettura vale 0. Distinguere "dichiarato 0" da "non dichiarato" richiederebbe una modifica allo schema (fuori scope).

### Normalizzazione

- **Base:** i valori si salvano sempre per 100 g o 100 ml. Con `perServing` il server moltiplica per `100 / servingSize`.
- **Unità:** `g`, `mg`, `mcg`/`µg`, `kcal`, `kJ` vengono convertite nell'unità di catalogo del nutriente (tabella `UnitConversions`), poi arrotondate a 3 decimali.
- **Nomi:** id → nome di catalogo → alias (`NutrientAlias`) → stesso tentativo senza "di cui" iniziale e senza parentesi. Un nome non risolto blocca la preview con un errore esplicito.

### Avvisi di coerenza (non bloccanti)

- Energia dichiarata lontana da quella calcolata con i coefficienti del Reg. UE 1169/2011 all. XIV (la tolleranza è il maggiore fra 20 kcal e il 15% del dichiarato): 4·P + 4·(C − polioli) + 2,4·polioli + 9·G + 2·fibre + 7·alcol. In etichetta i polioli sono compresi nei carboidrati. Caso tipico: kJ scambiati per kcal.
- Sale lontano da sodio × 2,5 (la tolleranza è il maggiore fra 0,05 g e il 20% del sale dichiarato).
- Saturi > grassi, zuccheri > carboidrati.
- Somma di grassi, carboidrati, proteine, fibre, sale e alcol oltre 101 g, cioè 100 più 1 di tolleranza (solo per gli alimenti in grammi).
- Valori marcati `uncertain` e conversione da porzione.
- Ogni avviso ha un codice stabile (tabella sopra).

### Validazione e errori dei tool

I tool validano gli argomenti con un validatore esplicito prima di toccare i dati. Un errore diventa un `McpException` il cui messaggio arriva intatto al modello: `Invalid input: <errori>` per la validazione, il testo dell'errore di dominio negli altri casi (messaggi in inglese).

Bozza (`FoodDraftValidator`, per `preview_food`, `create_food`, `update_food`):

| Campo | Regola |
|-------|--------|
| `name` | se presente, 1-50 caratteri dopo il trim |
| `referenceUnit` | se presente, `g` o `ml` |
| `basis` | obbligatoria se ci sono nutrienti: `per100` o `perServing` |
| `servingSize` | con `perServing`, maggiore di 0 e al massimo 10000 |
| `nutrients` | al massimo 60; ognuno con nome e unità; valore tra 0 e 100000 |
| `barcode` | se presente, solo lettere e cifre, al massimo 50 caratteri |
| `categoryIds`, `supermarketIds` | nessun Guid vuoto |
| `batchId` (`create_food`, `update_food`) | se presente, non vuoto (tutti zeri rifiutato) |

Ricetta (`McpCreateRecipeRequestValidator`, per `create_recipe`): stesse regole di POST e PUT di una ricetta (`UpdateRecipeRequestValidator.GetErrors`) — nome 1-50 caratteri dopo il trim, da 1 a 100 ingredienti, `foodId` non vuoto e non ripetuto, grammi > 0 e ≤ 9999,99 anche come somma, `cookedWeightGrams`, se presente, da 0,01 a 9999,99.

Errori di dominio:

| Tool | Errore |
|------|--------|
| `create_food` | `A food named "<nome>" already exists: choose another name or use update_food.` |
| `update_food` | `This food belongs to another user and cannot be updated.`; `Another food named "<nome>" already exists.`; `Food <id> not found.` |
| `create_food`, `update_food` | `Confirmation token missing or not matching this data: ...` se il token manca o non corrisponde ai dati |
| `preview_food`, `create_food`, `update_food` | errori di costruzione della bozza, uniti in un solo messaggio che termina con `Check names and ids with get_catalogs.`: nome mancante per un nuovo alimento, `Unknown nutrient '<testo>'.`, nutriente indicato due volte, conversione di unità impossibile, valore per 100 oltre il massimo memorizzabile, marca/categoria/supermercato non trovati, alimento esistente salvato su una quantità diversa da 100 con nutrienti passati |
| `quick_add_brand`, `quick_add_supermarket` | nome vuoto o oltre 50 caratteri |
| `report_food_issue` | validazione descritta in `endpoint-food-issues.md`; alimento o nutriente inesistente |
| `list_food_issues` | `status` diverso da `open`, `resolved`, `all` |
| `create_recipe` | `A recipe named "<nome>" already exists: choose another name.`; `<n> alimento/i non trovato/i.` (dal service) |
| `get_recipe` | `Recipe <id> not found.` |
| `get_food`, `preview_food` | `Food <id> not found.` |
| `preview_food`, `create_food`, `update_food` | `MCP is not configured.` se `Mcp:ApiKey` manca (serve per firmare il token) |

### Regole di salvataggio

- Nome unico, controllato lato server sia in creazione sia in modifica.
- Proprietario: gli alimenti, le marche e le ricette create risultano di `Mcp:OwnerId`. I supermercati non hanno proprietario. `update_food` rifiuta gli alimenti di un altro utente.
- Un alimento esistente salvato su una quantità diversa da 100 non accetta nutrienti via MCP: va corretto nella UI web.

## Configurazione

| Chiave | Obbligatoria | Descrizione |
|---|:---:|---|
| `Mcp:ApiKey` (`Mcp__ApiKey` nel `.env`) | ✅ | Valore atteso nell'header `X-Api-Key`, almeno 32 caratteri. Senza chiave `/mcp` risponde 401 a tutto |
| `Mcp:OwnerId` (`Mcp__OwnerId`) | — | Id `AspNetUsers` del proprietario di ciò che si crea via MCP |
| `Mcp:Port` (`Mcp__Port` in `docker-compose.yml`) | — | Unica porta su cui risponde `/mcp`, 1-65535; sulle altre `404`. Senza valore risponde su tutte le porte: va bene in sviluppo, fuori da Development l'avvio lo segnala nel log |

Rete: in Docker `/mcp` risponde solo sulla porta interna 8082, pubblicata come `127.0.0.1:5070:8082`: è raggiungibile solo da questo PC. Sulla porta 5076, aperta in LAN per l'app Android, dà `404` anche con la chiave giusta (`Mcp/McpPortMiddleware.cs`). Non esiste una rotta in nginx-proxy. Rate limit `mcp`: 60 richieste al minuto (oltre: `429`). Trasporto HTTP in modalità stateless. Autenticazione: policy `McpApiKey` con header `X-Api-Key`; chiave mancante, errata o `Mcp:ApiKey` non configurata → `401`. La chiave di servizio di dr-photodrop (`X-Service-Key`) e il token JWT non sono accettati su `/mcp`.

## Registrazione in Claude Code

```powershell
claude mcp add --transport http --scope user nutrizionino http://localhost:5070/mcp --header "X-Api-Key: <Mcp__ApiKey>"
```

Verifica con `claude mcp list` (stato `Connected`). Se cambi la chiave nel `.env`, ricrea il container (`docker compose up -d api`) e ripeti la registrazione.

## Limiti noti

- Pensato per un solo utente locale: la chiave dà accesso in scrittura come `Mcp:OwnerId`.
- Il testo delle foto è un input non fidato: la conferma via token e la validazione impediscono salvataggi non visti dall'utente, non le letture sbagliate. Per quelle servono gli avvisi e il controllo dell'utente.

---
*Revisione v1.9 — 2026-12-30 15:59 — claude-opus-5-6 — `/mcp` solo sulla porta locale, `Mcp:Port`*
