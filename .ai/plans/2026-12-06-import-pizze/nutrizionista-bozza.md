# Import pizze - parere Coach (BOZZA in plan mode)

Stato: la sessione e in plan mode, quindi NON ho scritto
`E:\Davide\Progetti\Dr.NutrizioNino\.ai\plans\2026-12-05-import-pizze\nutrizionista.md`.
Questo file contiene metodo, ingredienti e composizioni; i totali per pizza vanno calcolati
con lo script in fondo (nessun numero finale inventato a mano).

Verdict: corretto con riserva. Valori ingredienti da memoria CREA/BDA IEO, NON verificati online
(la ricerca web ha confermato solo ordine di grandezza farina 00 ~340 kcal; mozzarella e altri non trovati).

## Scelte metodologiche
- Peso standard: palla di impasto 250 g (pizza tonda da pizzeria, 30-32 cm), mozzarella 100 g,
  passata 70 g, olio EVO 5 g. Margherita stimata ~850 kcal: tra cena_una_volta (700, pizza piccola)
  e giuseppe_healthy (890, pizza grande); piu vicina alla seconda perche 250 g di impasto e lo standard di pizzeria.
- Cottura: ingredienti CRUDI con grammi crudi (ricetta = lista alimento+grammi), poi
  riscalatura al peso cotto con l'endpoint esistente (nutrienti totali invariati).
  Coefficienti di resa: impasto 0,88; mozzarella 0,85; passata/pomodoro 0,75; verdure/funghi 0,70;
  salumi cotti 0,90; salame/salsiccia/pancetta 0,75; pesce/tonno 0,95; resto 1,0.
  Per 100 g pizza = totale / peso cotto. Alimento "Impasto pizza crudo" unico (non base cotta)
  cosi la ricetta resta coerente con la regola "peso = somma grammi".
- Fonti: CREA (Tabelle di composizione degli alimenti) e BDA IEO; valori marcati "incerto" dove ricordati
  a memoria. Le kcal social sono solo controllo di plausibilita.

## Ingredienti per 100 g (kcal, grassi, saturi, carb, zuccheri, fibre, proteine, sale) - tutti da verificare su CREA
Impasto pizza crudo (farina 00 58,5 g, acqua 37, sale 1,6, lievito 0,2, olio 2,4; calcolato): 223, 2.8, 0.4, 42.3, 1.0, 1.7, 6.4, 1.6
Passata di pomodoro: 21, 0.2, 0.0, 3.5, 3.4, 1.2, 1.1, 0.05 (incerto)
Mozzarella di vacca: 253, 19.5, 12.6, 0.7, 0.7, 0, 18.7, 0.5
Mozzarella di bufala: 288, 24.4, 16.0, 0.4, 0.4, 0, 16.7, 0.4
Olio extra vergine d'oliva (gia nel DB): 899, 99.9, 14.5, 0, 0, 0, 0, 0
Prosciutto cotto: 211, 14.7, 5.3, 0, 0, 0, 19.8, 2.2 (sale incerto)
Prosciutto crudo: 269, 18.4, 6.5, 0, 0, 0, 25.8, 5.0 (sale incerto)
Speck: 292, 20.0, 7.5, 0, 0, 0, 28.0, 5.0 (incerto)
Salame piccante: 400, 33.0, 12.0, 0.8, 0.8, 0, 25.0, 5.0 (incerto)
Salsiccia fresca di maiale: 298, 26.0, 9.5, 0.5, 0.5, 0, 16.0, 1.5 (incerto)
Wurstel: 270, 24.0, 9.0, 1.5, 1.0, 0, 12.0, 2.0 (incerto)
Pancetta: 452, 44.0, 15.0, 0, 0, 0, 14.0, 3.0 (incerto)
Bresaola: 150, 2.1, 0.8, 0.3, 0.3, 0, 32.0, 4.0 (incerto)
Tonno sott'olio sgocciolato: 192, 10.1, 1.8, 0, 0, 0, 25.2, 1.0
Acciughe sott'olio: 199, 11.0, 2.5, 0, 0, 0, 25.0, 8.0 (incerto)
Capperi: 24, 0.6, 0.1, 2.0, 0.5, 3.0, 2.4, 3.0 (incerto)
Frutti di mare misti cotti: 83, 1.5, 0.3, 2.5, 0, 0, 15.0, 1.0 (incerto)
Funghi champignon: 24, 0.3, 0.1, 1.0, 1.0, 2.5, 2.9, 0.02
Funghi porcini: 27, 0.4, 0.1, 0.8, 0.5, 2.5, 3.9, 0.02
Carciofini sott'olio: 100, 8.0, 1.2, 2.5, 1.0, 4.0, 2.5, 1.5 (incerto)
Olive nere: 125, 12.0, 1.7, 1.5, 0.5, 3.0, 1.0, 3.0 (incerto)
Cipolla: 26, 0.1, 0.0, 5.7, 5.7, 1.6, 1.0, 0.02
Pomodorini freschi: 18, 0.2, 0.0, 2.8, 2.8, 1.0, 1.0, 0.01
Rucola: 25, 0.7, 0.1, 2.1, 2.1, 1.5, 2.6, 0.1
Verdure grigliate miste: 60, 4.0, 0.6, 3.5, 3.0, 2.5, 1.2, 0.05 (incerto)
Melanzane fritte: 113, 10.0, 1.4, 3.0, 2.5, 3.0, 1.2, 0.05 (incerto)
Spinaci: 29, 0.7, 0.1, 1.2, 1.2, 1.9, 3.4, 0.2
Ricotta vaccina: 147, 10.9, 7.0, 3.5, 3.5, 0, 8.8, 0.3
Gorgonzola: 320, 27.0, 17.0, 1.0, 0.5, 0, 19.0, 1.8 (incerto)
Parmigiano Reggiano: 387, 28.1, 18.5, 0, 0, 0, 33.5, 1.7
Fontina: 347, 27.5, 16.0, 0, 0, 0, 25.0, 1.4 (incerto)
Panna da cucina: 336, 35.0, 22.0, 3.0, 3.0, 0, 2.2, 0.1
Uovo di gallina: 128, 8.7, 2.4, 0.7, 0.7, 0, 12.4, 0.33
Patatine fritte: 287, 15.0, 1.8, 33.0, 0.5, 3.0, 3.5, 0.5 (incerto)

## Composizioni (grammi crudi; impasto sempre 250; EVO 5 salvo dove indicato)
Marinara: passata 90, EVO 8
Margherita: passata 70, moz 100
Bufalina: passata 70, bufala 100
Bianca: moz 130, EVO 8
Siciliana: passata 70, moz 80, acciughe 20, olive 15, capperi 5, cipolla 20
Romana: passata 70, moz 100, acciughe 25, capperi 8
Carciofini: passata 70, moz 100, carciofini 60
Porcini: passata 70, moz 100, porcini 80
Vegetariana: passata 70, moz 100, verdure 120
Al tonno: passata 70, moz 100, tonno 70
Tonno e cipolla: passata 70, moz 100, tonno 60, cipolla 40
Wurstel: passata 70, moz 100, wurstel 80
Caprese: moz 120, pomodorini 100
Frutti di mare: passata 70, frutti di mare 120
Bresaola: passata 70, moz 100, bresaola 50, rucola 20, grana 15
Pugliese: passata 70, moz 100, cipolla 40, olive 20
Tirolese: passata 70, moz 100, speck 50, champignon 50
Parmigiana: passata 70, moz 100, melanzane 100, grana 15
Ricotta e spinaci: passata 50, moz 70, ricotta 70, spinaci 80
Diavola: passata 70, moz 100, salame 60
Deliziosa (versione scelta, ambigua): passata 70, moz 100, prosciutto cotto 50, champignon 50, carciofini 40
Contadina (ambigua): passata 70, moz 100, salsiccia 60, champignon 50, verdure 50
Capricciosa: passata 70, moz 100, prosciutto cotto 40, champignon 40, carciofini 40, olive 15
Salsiccia: passata 70, moz 100, salsiccia 100
Panna e crudo: moz 100, panna 40, crudo 50
Patatine: passata 70, moz 100, patatine 100
Quattro formaggi: moz 60, gorgonzola 40, grana 25, fontina 40
Carbonara: moz 100, uovo 50, pancetta 50, grana 15
Principessa (ambigua): passata 70, moz 100, prosciutto cotto 50, panna 30, champignon 40
Prosciutto e funghi: passata 70, moz 100, prosciutto cotto 60, champignon 60
Quattro stagioni: passata 70, moz 100, prosciutto cotto 30, champignon 30, carciofini 30, olive 15
Americana: passata 70, moz 100, wurstel 70, patatine 80
Crudaiola (ambigua): passata 70, moz 100, pomodorini 60, rucola 20, grana 20
Boscaiola: passata 50, moz 100, porcini 60, salsiccia 50
Ciccio: NOME NON IDENTIFICABILE; 620 kcal < Margherita suggerisce pizza povera. Consiglio: non importare
  senza conferma dell'utente (placeholder: passata 70, moz 70).

Totale pizze: 35 (26 giuseppe_healthy + 9 solo cena_una_volta).

## Da fare quando il plan mode e disattivato
1. Script Python che legge le tabelle sopra, calcola totale kcal/macro, peso cotto con i coefficienti, per 100 g,
   controllo kcal = 4C+4P+9G+2F (tolleranza 10%), sale/sodio, di-cui <= totale, confronto con le due fonti.
2. Scrivere `nutrizionista.md` con tabelle e blocco JSON `{ingredients, pizzas}` come richiesto.
