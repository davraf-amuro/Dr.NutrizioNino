# Piano: Revisione del catalogo nutrienti
Data: 2026-11-26
Stato: COMPLETATO (2026-11-26)
Branch: master (scelta utente)

## Obiettivo
Allineare il catalogo nutrienti al Reg. UE 1169/2011 (all. XIII/XV) più gli extra per la palestra: unità corrette, duplicati uniti, ordine logico, voci mancanti, alias completi. Correggere in loco i valori salvati con l'unità sbagliata, senza reinserire gli alimenti.

## Contesto
- Origine: alias `Riboflavina` → Vitamina B12 (errato). Revisione del nutrizionista (skill `nutrizionista`, 2026-11-26).
- Decisioni dell'utente: unire i duplicati (Acido Pantoteico → B5, Acido Folico → B9), riordinare, aggiungere Polioli, Mono/Polinsaturi, Amido, Iodio, il resto dell'all. XIII (Cloruro, Fluoro, Cromo, Molibdeno) ed extra Caffeina, Creatina, Colesterolo, Alcol; correzione in loco (nessun reset degli alimenti).
- Viste `Foods_Dashboard`/`Recipes_Dashboard` usano solo `'Energia'` (invariato). Target, scheda Sciaudone e preferenze grafici usano solo i macro. FK verso `Nutrients`: Foods_Nutrients e Recipes_Nutrients (NO ACTION), NutrientAlias (CASCADE). `DailySimulationEntryNutrients` salva snapshot per nome: non si tocca (storico).

## Catalogo finale (ordine | nome | unità)
1 Energia kcal · 2 Grassi g · 3 Grassi Saturi g · 4 **Grassi Monoinsaturi** g · 5 **Grassi Polinsaturi** g · 6 **Colesterolo** mg · 7 Carboidrati g · 8 Zuccheri g · 9 **Polioli** g · 10 **Amido** g · 11 Fibre g · 12 Proteine g · 13 **Alcol** g · 14 Sale g
15 Vitamina A mcg · 16 Vitamina B1 **mg** · 17 Vitamina B2 **mg** · 18 Vitamina B3 mg · 19 Vitamina B5 mg · 20 Vitamina B6 **mg** · 21 Vitamina B9 (folati) mcg · 22 Vitamina B12 mcg · 23 Biotina mcg · 24 Vitamina C **mg** · 25 Vitamina D **mcg** · 26 Vitamina E **mg** · 27 Vitamina K **mcg** · 28 Colina mg
29 Calcio mg · 30 Fosforo mg · 31 Magnesio mg · 32 Sodio mg · 33 Potassio mg · 34 **Cloruro** mg · 35 Ferro mg · 36 Zinco mg · 37 Rame mg · 38 Manganese mg · 39 **Fluoro** mg · 40 Selenio mcg · 41 **Cromo** mcg · 42 **Molibdeno** mcg · 43 **Iodio** mcg
44 **Caffeina** mg · 45 **Creatina** g
(in grassetto: nuovi nutrienti o unità corrette)

## Correzioni dei dati salvati
- Ovomaltine (e ricetta "Ovomaltina Proteica"): B1, B2, B6, C, E salvati in g ma sono mg (100% VNR) → cambio unità, valore invariato.
- Bevanda vegetale di avena: B12 0,38 mg → 0,38 mcg (cambio unità).
- Poi ogni riga con unità diversa dal nuovo default viene **convertita** con `UnitConversions` (es. Insalata riccia C 0,001 g → 1 mg; B1 30 mcg → 0,03 mg).
- Unione: i valori di Acido Pantoteico/Acido Folico passano su B5/B9 (se il target è 0; collisione con entrambi ≠ 0 → errore e rollback), poi le righe sorgente e i due nutrienti vengono eliminati; i vecchi nomi diventano alias.
- Ricette con micronutrienti: `IsNutritionStale = 1` per il ricalcolo dalla UI.
- Da verificare alla fonte dall'utente (non modificati): Insalata riccia C, B3, B5.

## Scope
### File da modificare / creare
- [x] `schema-migrations/2026-11-26_nutrient-catalog-review.sql` — migration transazionale con backup `_bak_20261126`
- [x] Database `DrNutrizioNino` — esecuzione via sqlcmd (memoria: le migration si eseguono subito)
- [x] `src/Dr.NutrizioNino.Api/Services/FoodDraftCalculator.cs` — energia attesa: polioli 2,4 kcal/g (inclusi nei carboidrati in etichetta UE), alcol 7 kcal/g
- [x] `src/Testing/Dr.NutrizioNino.Api.Test/FoodDraftCalculatorTest.cs` — test polioli/alcol
- [x] `docs/endpoint-mcp.md` — avvisi di coerenza aggiornati

### Perimetro negativo
- Non toccherò: frontend, viste/SP, DailySimulationEntryNutrients, valori dell'Insalata riccia da verificare, altri alimenti
- Nessun reset o cancellazione di alimenti

## Fasi
### Fase 1: Migration SQL
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sessione
- **Precondizione**: piano approvato
- **File**: `schema-migrations/2026-11-26_nutrient-catalog-review.sql`
- **Operazione**: CREATE
- **Azione**: `SET XACT_ABORT ON; BEGIN TRAN`. Backup (SELECT INTO `*_bak_20261126` di Nutrients, Foods_Nutrients, Recipes_Nutrients, NutrientAlias); relabel delle righe sbagliate; unione dei duplicati con controllo collisioni; aggiornamento delle unità di default; conversione delle righe al default via UnitConversions; insert dei nuovi nutrienti; rinumerazione PositionOrder; alias (correzione Riboflavina + nuovi, `NOT EXISTS`); ricette stale; `COMMIT`. Idempotente dove possibile (guard su esistenza)
- **Tool ammessi**: sqlcmd read-only per la verifica
- **Verifica passo**: script rivisto
- **Su divergenza**: STOP

### Fase 2: Esecuzione e verifica sul DB
- **Stato**: [x]
- **Dipende da**: 1
- **Modello**: sessione
- **Precondizione**: fase 1 [x]
- **File**: DB DrNutrizioNino
- **Operazione**: comando
- **Azione**: esegui lo script con `sqlcmd -E -b`; query di verifica: 45 nutrienti nell'ordine atteso, nessuna riga Foods_Nutrients con unità ≠ default, valori di Ovomaltine/avena/riccia attesi, alias Riboflavina → B2
- **Tool ammessi**: sqlcmd
- **Verifica passo**: output delle query di verifica conforme
- **Su divergenza**: STOP (la transazione fa rollback da sola)

### Fase 3: Calcolatore e test
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sessione
- **Precondizione**: —
- **File**: `FoodDraftCalculator.cs`, `FoodDraftCalculatorTest.cs`
- **Operazione**: EDIT
- **Azione**: costanti `Polyols = "Polioli"`, `Alcohol = "Alcol"`; atteso = 4·P + 4·(C − polioli) + 2,4·polioli + 9·G + 2·fibre + 7·alcol; test dedicati
- **Tool ammessi**: dotnet
- **Verifica passo**: test verdi, format pulito
- **Su divergenza**: STOP

### Fase 4: Rideploy, doc, commit
- **Stato**: [x]
- **Dipende da**: 2, 3
- **Modello**: sessione
- **Precondizione**: fasi 2-3 [x]
- **File**: `docs/endpoint-mcp.md`, container api
- **Operazione**: EDIT + comando
- **Azione**: aggiorna la doc; `docker compose up -d --build api`; prova `get_catalogs` (45 nutrienti, alias) e `preview_food` con "Riboflavina"; commit su master
- **Tool ammessi**: docker, git
- **Verifica passo**: `get_catalogs` restituisce 45 nutrienti nell'ordine; "Riboflavina" risolve su B2
- **Su divergenza**: STOP

## Criteri di verifica finale
- [x] 45 nutrienti, unità e ordine come da tabella
- [x] Nessuna riga in Foods_Nutrients con unità ≠ default del nutriente
- [x] Ovomaltine B1/B2/B6/C/E in mg con valori invariati; avena B12 = 0,38 mcg; riccia C = 1 mg
- [x] Acido Pantoteico e Acido Folico non esistono più; i loro valori sono su B5/B9; i vecchi nomi sono alias
- [x] Alias Riboflavina → Vitamina B2
- [x] Backup `_bak_20261126` presenti
- [x] Test verdi, format pulito, container healthy

## Note di esecuzione
- Prima esecuzione fallita con rollback completo (`QUOTED_IDENTIFIER OFF` di default in sqlcmd, Msg 1934): aggiunti `SET QUOTED_IDENTIFIER ON` / `ANSI_NULLS ON`, seconda esecuzione riuscita.
- Verifica DB: 45 nutrienti con ordine e unità attesi, 0 righe Foods_Nutrients con unità ≠ default, Ovomaltine B1/B2/B6/C/E in mg con valori invariati, avena B12 0,38 mcg, riccia C 1 mg (B1 30 mcg → 0,03 mg), valori di Acido Pantoteico/Folico su B5/B9, 63 alias, ricette "Pane e Novi" e "Ovomaltina Proteica" da ricalcolare.
- MCP dopo il rideploy: `get_catalogs` = 45 voci; `preview_food` risolve Riboflavina → B2, "di cui polioli" → Polioli, "Acido folico" → B9, µg → mcg; nessun falso avviso kcal con polioli.
- Test 17/17, format pulito.
- Restano all'utente: verifica alla fonte dei valori della riccia (C, B3, B5); ricalcolo delle 2 ricette dalla UI.
