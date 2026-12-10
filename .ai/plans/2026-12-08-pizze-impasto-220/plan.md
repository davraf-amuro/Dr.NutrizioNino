# Piano: pizze con 220 g di impasto crudo
Data: 2026-12-08
Stato: COMPLETATO (approvato dall'utente il 2026-12-08)
Branch: plan/pizze-impasto-220, da `master` (scelta utente)
Collegato a: [.ai/plans/2026-12-06-import-pizze/plan.md](../2026-12-06-import-pizze/plan.md)

## Contesto
L'utente vuole le 34 pizze con 220 g di impasto crudo invece di 250 g, ricalcolate, e anche i 34 alimenti "Pizza …" allineati (scelta utente).

Stato letto oggi: 34 ricette tutte a 250 g, nessun'altra ricetta usa quell'impasto. Nessuna pizza è usata nel diario, nelle simulazioni o come ingrediente: i dati storici non cambiano.

## Regola
- Impasto: 250 → **220 g**. Gli altri ingredienti non cambiano.
- **Peso cotto: -26,4 g per ogni pizza** (30 g × resa in cottura dell'impasto 0,88, la stessa dell'import). Va aggiornato insieme ai grammi: il ricalcolo da solo conserva il peso cotto vecchio.
- Nutrienti della ricetta: somma di (valore per 100 g × grammi / 100), 2 decimali, come `RecipeService.RecalculateRecipeAsync`.
- Alimento "Pizza …": nutrienti della ricetta / peso cotto × 100, 2 decimali, come nell'import.

| Pizza Margherita | Oggi | Dopo |
|---|---|---|
| Crudo | 425 g | 395 g |
| Cotto | 362,5 g | 336,1 g |
| Energia totale | 839 kcal | circa 776 kcal |
| Energia per 100 g | 232 kcal | circa 231 kcal |

**Perché uno script SQL.** MCP non ha un tool per modificare le ricette e dal web sarebbero 34 modifiche a mano. Una transazione unica aggiorna tutto o niente. Provato in sola lettura: le due formule riproducono i 1530 + 1530 valori salvati oggi, con scarto massimo 0,005 (arrotondamento).

## Scope
### File da modificare
- [x] `.ai/plans/2026-12-08-pizze-impasto-220/plan.md` (nuovo): questo piano
- [x] `.ai/plans/2026-12-08-pizze-impasto-220/impasto-220.sql` (nuovo): aggiornamento dati, con istruzioni di ritorno a 250 g
- [x] Database `DrNutrizioNino`: righe delle 34 ricette e dei 34 alimenti (id da `import-log.json`)
- [x] `.ai/plans/2026-12-08-pizze-impasto-220/prima.json` (nuovo): valori prima della modifica
- [x] `.ai/plans/2026-12-08-pizze-impasto-220/riallinea-verdure.sql` (nuovo, aggiunto dopo la verifica): ricalcolo di Vegetariana e Contadina

### Perimetro negativo
- Non toccherò: codice, schema, container, altri alimenti e ricette, ingredienti, problemi in `FoodIssues`, documenti dell'import già chiuso.
- Nessun commit o push senza richiesta.

## Fasi

### Fase 1: Script
- **Stato**: [x] prova con `APPLY=0`: valori attesi, database invariato dopo l'annullamento
- **Dipende da**: —
- **Modello**: sessione
- **File**: `impasto-220.sql`
- **Operazione**: CREATE
- **Azione**: in una transazione: controlla 34 ricette attive con impasto a 250 g e 34 alimenti attivi, altrimenti annulla; aggiorna grammi, `CookedWeightGrams`, `WeightGrams`, nutrienti, `NutrientsCalculatedAt`; aggiorna i nutrienti degli alimenti; imposta `UpdatedAt` su ricette e alimenti per la sincronizzazione del telefono. Una seconda esecuzione si ferma senza togliere altri 26,4 g
- **Verifica passo**: prima esecuzione con `ROLLBACK` finale e stampa dei valori prima/dopo
- **Su divergenza**: STOP, nota in plan.md

### Fase 2: Esecuzione e controllo
- **Stato**: [x] eseguito con `APPLY=1`, exit 0; una seconda esecuzione si ferma con errore 50001 senza modifiche
- **Dipende da**: 1
- **Modello**: sessione
- **Operazione**: scrittura sul database con `sqlcmd`
- **Azione**: salva i valori attuali delle 34 pizze nella cartella del piano (`prima.json`), poi esegue lo script con `COMMIT`
- **Verifica passo**: rilettura via MCP (`get_recipe`, `get_food`) confrontata con un ricalcolo indipendente in Python
- **Su divergenza**: STOP, ripristino da `prima.json` solo con ok dell'utente

## Criteri di verifica finale
- [x] 34 ricette con 220 g di impasto, peso cotto = precedente - 26,4 g, nutrienti ricalcolati
- [x] 34 alimenti "Pizza …" = ricetta per 100 g
- [x] Nessun'altra ricetta o alimento modificato
- [x] Verifica isolata con `dr-verify-plan`

## Nota
Approvando autorizzi anche la scrittura sul database `DrNutrizioNino` descritta nella Fase 2.

## Verifica isolata
- Script corretto su 34 ricette e 34 alimenti. Arrotondamento: 8 valori su 1530 differiscono di 0,01 da quelli dell'app (dichiarato nello script).
- Dopo lo script, "Verdure grigliate miste" è stato salvato dal sito con Grassi Saturi da 0,67 a 0 (valore confermato dall'utente). Ricetta e alimento di Pizza Vegetariana e Pizza Contadina sono stati riallineati con `riallinea-verdure.sql`: cambiano solo i Grassi Saturi.
- Ricontrollo: tutti i criteri soddisfatti, 34 ricette e 34 alimenti su 34.
