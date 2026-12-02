# Server MCP — alimenti dalle foto delle etichette

L'API espone un server MCP (Model Context Protocol) su `/mcp`. Serve a creare e correggere alimenti partendo dalle foto delle confezioni.

Il flusso tipico parte dal telefono. Invii le foto nella chat remota con Claude Code, che gira su questo PC. Claude legge l'etichetta con la propria visione e chiama i tool in locale. Nessuna immagine passa dall'API.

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
| `get_food` | — | Dati attuali di un alimento, valori per 100. Mostra **sempre** i 7 nutrienti obbligatori UE, anche a 0, e `openIssues` |
| `preview_food` | — | Valida la bozza, risolve nomi e alias, converte unità e porzione → 100, controlla coerenza e duplicati; restituisce riepilogo e token |
| `create_food` | ✅ | Crea l'alimento; richiede il token della preview. Parametro facoltativo `batchId` |
| `update_food` | ✅ | Corregge un alimento: i campi null restano invariati, i nutrienti elencati sostituiscono il valore; richiede il token. Parametro facoltativo `batchId` |
| `quick_add_brand` | ✅ | Restituisce la marca con quel nome (senza distinguere maiuscole) o la crea |
| `quick_add_supermarket` | ✅ | Restituisce il supermercato con quel nome (senza distinguere maiuscole e accenti) o lo crea. Risposta `{ id, name, created }`. Max 50 caratteri |
| `report_food_issue` | ✅ | Registra un problema visto solo sulla foto: `foodId`, `code`, `message`, `severity` (`info`/`warning`/`error`, default `warning`), `nutrient?`, `batchId?`. Idempotente: con lo stesso (alimento, codice, nutriente) già aperto restituisce quello. Risposta `{ id, created }` |
| `list_food_issues` | — | Problemi registrati (max 200, dal più recente): `foodId?`, `batchId?`, `status` = `open` (default), `resolved`, `all` |

### Avvisi strutturati e problemi

`preview_food` restituisce i warning in due forme:

- `issues`: `[{ code, nutrient?, message }]`, con i codici stabili sotto;
- `warnings`: le stesse frasi come lista di stringhe, per compatibilità.

`create_food` e `update_food` salvano i warning come problemi (`FoodIssues`, source `mcp`, con il `batchId` dato) e li elencano nella risposta in `issues: [{ code, message }]`. Un problema aperto è unico per (alimento, codice, nutriente). `update_food` chiude da solo (`ResolvedBy = system`) i problemi `mcp` che non compaiono più fra i warning; quelli di altre sorgenti si chiudono solo dalla pagina Problemi. I problemi non bloccano nulla e non vanno mai mostrati sul telefono. Dettagli e REST: `endpoint-food-issues.md`.

| Codice | Regola |
|---|---|
| `SAT_GT_FAT` | saturi maggiori dei grassi |
| `SUGAR_GT_CARB` | zuccheri maggiori dei carboidrati |
| `MACRO_GT_100` | somma dei macro oltre 100 g su 100 g |
| `KCAL_MISMATCH` | energia lontana da quella calcolata |
| `SALT_SODIUM_MISMATCH` | sale diverso da sodio × 2,5 |
| `UNCERTAIN_VALUE` | valore marcato `uncertain` (con `nutrient`) |
| `SERVING_CONVERTED` | valori convertiti dalla porzione (severità `info`) |
| `DUPLICATE_NAME` | nome già presente: solo nella preview, non si salva |
| `UNREADABLE_VALUE`, `PHOTO_AMBIGUOUS`, `STORE_MISSING` | usati dalla skill con `report_food_issue` |

### Valori a zero

`Foods_Nutrients` contiene sempre tutti i 45 nutrienti: quelli non dichiarati valgono 0. `get_food` nasconde gli zeri dei nutrienti facoltativi ma mostra sempre Energia, Grassi, Grassi Saturi, Carboidrati, Zuccheri, Proteine e Sale, così la rilettura dopo il salvataggio li confronta con l'etichetta. Un nutriente assente da una lettura vale 0. Distinguere "dichiarato 0" da "non dichiarato" richiederebbe una modifica allo schema (fuori scope).

### Normalizzazione

- **Base:** i valori si salvano sempre per 100 g o 100 ml. Con `perServing` il server moltiplica per `100 / servingSize`.
- **Unità:** `g`, `mg`, `mcg`/`µg`, `kcal`, `kJ` vengono convertite nell'unità di catalogo del nutriente (tabella `UnitConversions`), poi arrotondate a 3 decimali.
- **Nomi:** id → nome di catalogo → alias (`NutrientAlias`) → stesso tentativo senza "di cui" iniziale e senza parentesi. Un nome non risolto blocca la preview con un errore esplicito.

### Avvisi di coerenza (non bloccanti)

- Energia dichiarata lontana da quella calcolata con i coefficienti del Reg. UE 1169/2011 all. XIV (oltre ±15% o ±20 kcal): 4·P + 4·(C − polioli) + 2,4·polioli + 9·G + 2·fibre + 7·alcol. In etichetta i polioli sono compresi nei carboidrati. Caso tipico: kJ scambiati per kcal.
- Sale lontano da sodio × 2,5.
- Saturi > grassi, zuccheri > carboidrati.
- Somma di grassi, carboidrati, proteine, fibre, sale e alcol oltre 100 g (solo per gli alimenti in grammi).
- Valori marcati `uncertain` e conversione da porzione.
- Ogni avviso ha un codice stabile (tabella sopra).

### Regole di salvataggio

- Nome unico, controllato lato server sia in creazione sia in modifica.
- Proprietario: gli alimenti e le marche create risultano di `Mcp:OwnerId`. I supermercati non hanno proprietario. `update_food` rifiuta gli alimenti di un altro utente.
- Un alimento esistente salvato su una quantità diversa da 100 non accetta nutrienti via MCP: va corretto nella UI web.

## Configurazione

| Chiave | Obbligatoria | Descrizione |
|---|:---:|---|
| `Mcp:ApiKey` (`Mcp__ApiKey` nel `.env`) | ✅ | Valore atteso nell'header `X-Api-Key`, almeno 32 caratteri. Senza chiave `/mcp` risponde 401 a tutto |
| `Mcp:OwnerId` (`Mcp__OwnerId`) | — | Id `AspNetUsers` del proprietario di ciò che si crea via MCP |

Rete: in Docker la porta è pubblicata come `127.0.0.1:5070:8080`, quindi è raggiungibile solo da questo PC. Non esiste una rotta in nginx-proxy. Rate limit `mcp`: 60 richieste al minuto.

## Registrazione in Claude Code

```powershell
claude mcp add --transport http --scope user nutrizionino http://localhost:5070/mcp --header "X-Api-Key: <Mcp__ApiKey>"
```

Verifica con `claude mcp list` (stato `Connected`). Se cambi la chiave nel `.env`, ricrea il container (`docker compose up -d api`) e ripeti la registrazione.

## Limiti noti

- Pensato per un solo utente locale: la chiave dà accesso in scrittura come `Mcp:OwnerId`.
- Il testo delle foto è un input non fidato: la conferma via token e la validazione impediscono salvataggi non visti dall'utente, non le letture sbagliate. Per quelle servono gli avvisi e il controllo dell'utente.

---
*Revisione v1.2 — 2026-12-01 — claude-sonnet-5-5 — quick_add_supermarket, report_food_issue, list_food_issues, batchId, avvisi strutturati, zeri obbligatori in get_food*
