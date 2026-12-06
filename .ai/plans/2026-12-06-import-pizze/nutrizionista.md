# Import pizze - parere Coach (dataset definitivo)

Verdict: **corretto con riserva.** 33 ingredienti su 34 tracciati a una fonte (CREA online o USDA/etichette tipiche IT); 1 (Melanzane fritte) e un calcolo con ipotesi di assorbimento d'olio. I saturi non sono dati da CREA per molte schede (spesso solo in % degli acidi grassi o assenti): sono derivati o stimati e marcati `uncertain`. Le kcal social (giuseppe_healthy, cena_una_volta) sono solo controllo di plausibilita: le due fonti divergono molto fra loro (Margherita 890 vs 700), lo scarto e calcolato sulla media delle fonti disponibili.

## Metodo
- Pizza tonda da pizzeria: impasto crudo 250 g, EVO 5 g (8 g su Marinara e Bianca), mozzarella 100 g, passata 70 g. Margherita = 839 kcal: tra 700 (pizza piccola) e 890 (pizza grande), vicina alla seconda.
- Ingredienti **crudi** in grammi crudi (ricetta = alimento + grammi); peso cotto = somma(grammi x coefficiente di resa); i nutrienti totali non cambiano con la cottura, il per 100 g si calcola sul peso cotto.
- Coefficienti di resa: impasto 0,88; mozzarella/bufala/fontina/gorgonzola 0,85; ricotta 0,90; parmigiano 0,95; passata 0,75; pomodorini 0,80; funghi/cipolla/spinaci 0,70; verdure grigliate 1,0; melanzane fritte 0,90; carciofini 0,90; prosciutto cotto 0,90; speck/salame/salsiccia/wurstel/pancetta 0,75; tonno/acciughe 0,95; frutti di mare 0,80; uovo 0,85; panna 0,80; patatine 0,90; **post-cottura 1,0**: prosciutto crudo, bresaola, rucola; olive, capperi, EVO 1,0.
- Fonte principale CREA "Tabelle di composizione degli alimenti" (alimentinutrizione.it, schede per alimento, dati dic. 2019), per 100 g di parte edibile. Sale = sodio (mg) x 2,5 / 1000 quando il sale non e dato. Saturi CREA in % degli acidi grassi: g = lipidi x % x 0,95 (fattore lipidi->acidi grassi).
- Controlli (script): kcal dichiarate vs 4C+4P+9G+2F entro +-10% (ingredienti sotto 60 kcal: tolleranza assoluta 8 kcal), "di cui" <= totale, somma macro <= 100 g/100 g: tutti superati per ingredienti e pizze. Zuccheri non riportati = 0.

## Correzioni rispetto alla bozza (valori "da memoria" -> fonti)
- Prosciutto cotto 211 -> **138 kcal** (CREA 110400); pancetta 452 -> **337** (tesa, 110310); panna 336 (35%) -> **233** (da cucina 23%); salame piccante 400 -> **378**; olive nere 125 -> 125 (etichette; CREA 243-277 scartato perche non in salamoia); speck 292 -> 299; bresaola 150 -> 152; salsiccia 298 -> 304; gorgonzola 320 -> 324; parmigiano 387 -> 397; fontina 347 -> 361; spinaci 29 -> 35; porcini 27 -> 31; carciofini 100 (invariato, solo etichette); acciughe 199 -> 206 (sale alzato a 9,0 g: il sodio CREA 480 mg non e plausibile per il prodotto commerciale).
- Impasto ricalcolato dalla ricetta con farina 00 CREA (323 kcal, carb 71,6): **210,7 kcal/100 g** (bozza 223). Nota: le etichette commerciali della 00 riportano ~340-350 kcal; CREA usa carboidrati disponibili, scarto ~5% (entro tolleranza).
- Pomodorini: la scheda CREA "ciliegino" (006650) e incoerente (zuccheri 9,0 > carboidrati 7,2): usata "pomodori da insalata" (006600).
- Patatine fritte (in olio, da pizzeria): sostituito CREA 'Patate, fritte' (192 kcal, non rappresentativo) con McCance & Widdowson CoFID 2021 'chips, fine cut, fast food outlets': **290 kcal**, grassi 14, saturi 2,5, carb 40, fibre 3,8, proteine 3,5, sale 0,48 (riscontro USDA fast-food french fried in vegetable oil ~312 kcal). Americana 1174 -> **1253 kcal**, Patatine 1031 -> **1129 kcal**.
- Saturi mozzarella/bufala/tonno/acciughe/salsiccia non dati da CREA: stime (incerte).

## Ingredienti (per 100 g)
| # | Ingrediente | kcal | grassi | saturi | carb | zuccheri | fibre | proteine | sale | verif. | incerti | fonte |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Impasto pizza crudo | 210.67 | 2.81 | 0.43 | 41.89 | 1 | 1.3 | 6.46 | 1.61 | si | sat | Calcolato: farina 00 58,5 g (CREA 000220), acqua 37,3 g, sale 1,6 g, lievito di birra 0,2 g (CREA 503100), olio EVO 2,4 g (CREA 009210) |
| 2 | Passata di pomodoro | 21 | 0.2 | 0 | 3 | 3 | 1.5 | 1.3 | 0.04 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/006670 (Pomodori, passata) |
| 3 | Mozzarella di vacca | 253 | 19.5 | 12 | 0.7 | 0.7 | 0 | 18.7 | 0.5 | si | sat | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/164820 (saturi non riportati: stima 10,1-12,3 g da schede/etichette) |
| 4 | Mozzarella di bufala | 288 | 24.4 | 15.5 | 0.4 | 0.4 | 0 | 16.7 | 0.4 | si | sat,salt | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/164810 (saturi e sodio non riportati: stime) |
| 5 | Olio extra vergine d'oliva | 899 | 99.9 | 14.5 | 0 | 0 | 0 | 0 | 0 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/009210 (899 kcal, 99,9 g; saturi 15,32% degli acidi grassi = 14,5 g); alimento gia nel DB |
| 6 | Prosciutto cotto | 138 | 7.6 | 2.9 | 1.7 | 0 | 0 | 15.7 | 2.1 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/110400 |
| 7 | Prosciutto crudo | 269 | 18.3 | 5.55 | 0.3 | 0 | 0 | 25.9 | 4.4 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/110510 (Parma DOP) |
| 8 | Speck | 299 | 19.1 | 5.99 | 1.2 | 0 | 0 | 30.7 | 4.1 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/110800 (Speck Alto Adige IGP) |
| 9 | Salame piccante | 378 | 29.7 | 9.65 | 0.2 | 0 | 0 | 27.4 | 4.1 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/110650 (Salame Napoli, proxy del piccante) |
| 10 | Salsiccia fresca di maiale | 304 | 26.7 | 9.39 | 0.6 | 0.6 | 0 | 15.4 | 2.75 | si | sat | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/110710 (saturi non riportati: 37% stimato come altri salumi suini) |
| 11 | Wurstel | 259 | 22.2 | 6.73 | 0.3 | 0 | 0 | 14.6 | 2.3 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/110906 (Wurstel di puro suino, cotto) |
| 12 | Pancetta | 337 | 28.1 | 9.71 | 0 | 0 | 0 | 20.9 | 2.54 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/110310 (Pancetta tesa) |
| 13 | Bresaola | 152 | 2 | 0.63 | 0.4 | 0 | 0 | 33.1 | 4 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/110020 (Bresaola della Valtellina IGP) |
| 14 | Tonno sott'olio sgocciolato | 192 | 10.1 | 1.9 | 0 | 0 | 0 | 25.2 | 0.79 | si | sat | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/123610 (saturi non riportati: stima 20% degli acidi grassi) |
| 15 | Acciughe sott'olio | 206 | 11.3 | 2.7 | 0.2 | 0.2 | 0 | 25.9 | 9 | si | sat,salt | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/120020 (kcal/macro). Sodio CREA 480 mg ritenuto troppo basso per il prodotto commerciale: sale 9,0 g da USDA 3668 mg Na / etichette IT 8-13 g; saturi stimati |
| 16 | Capperi | 23 | 0.9 | 0.2 | 1.7 | 0.4 | 3.2 | 2.4 | 5.9 | si | sat,sugar | USDA FDC 02054 Capers canned (via specchi: 23 kcal, 0,86 g, carb 4,89 - fibre 3,2, prot 2,36, Na 2348 mg); saturi/zuccheri stimati |
| 17 | Frutti di mare misti | 72.33 | 1.87 | 0.65 | 2.63 | 0.3 | 0 | 11.37 | 0.89 | si | sat | Media 1/3 cozza (CREA 127120), 1/3 vongola (127170), 1/3 calamaro (127100), crudi |
| 18 | Funghi champignon | 24 | 0.2 | 0 | 0.8 | 0.8 | 2.3 | 3.7 | 0.01 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/006000 (prataioli crudi) |
| 19 | Funghi porcini | 31 | 0.7 | 0.1 | 1 | 1 | 2.5 | 3.9 | 0.13 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/006030 (porcini crudi) |
| 20 | Carciofini sott'olio | 100 | 7.5 | 1.2 | 2.7 | 0.8 | 2.8 | 2.1 | 1.1 | si | kcal,fat,sat,salt | Etichette IT tipiche (La Nocellara 130 kcal; Esselunga 93; generico 88; Baresa 119; Bennet 71); non presenti in CREA |
| 21 | Olive nere in salamoia | 125 | 12.5 | 1.8 | 1 | 0.5 | 3 | 0.8 | 3 | si | sat,salt,kcal | Etichette IT tipiche (FatSecret 119-151 kcal, ~13 g grassi); USDA olive nere in scatola Na 735 mg; CREA 008810/008800 (243-277 kcal) esclusi: non in salamoia |
| 22 | Cipolla | 28 | 0.1 | 0 | 5.7 | 5.7 | 1 | 1 | 0.03 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/005300 (cipolle crude) |
| 23 | Pomodorini freschi | 19 | 0.2 | 0 | 2.8 | 2.8 | 1 | 1.2 | 0.01 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/006600 (pomodori da insalata). La scheda 006650 (ciliegino: 37 kcal, zuccheri 9,0 > carb 7,2) e incoerente: scartata |
| 24 | Rucola | 30 | 0.3 | 0 | 3.9 | 3.9 | 0.9 | 2.6 | 0.07 | si | salt | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/005460 (sodio non riportato: ~27 mg da USDA) |
| 25 | Verdure grigliate miste | 68.03 | 4.34 | 0.67 | 4.77 | 4.77 | 2.47 | 1.47 | 0 | si | sat,salt | Calcolato: 1,30 g crudi per g di grigliato (1/3 zucchine CREA 005730, 1/3 peperoni 005610, 1/3 melanzane 005500) + 4 g olio EVO per 100 g |
| 26 | Melanzane fritte | 110.6 | 10.35 | 1.54 | 2.34 | 2.34 | 2.34 | 0.9 | 0.01 | NO | kcal,fat,sat | Calcolato: 0,90 g melanzane crude (CREA 005500) + 10 g olio EVO assorbito per 100 g (ipotesi di assorbimento) |
| 27 | Spinaci | 35 | 0.7 | 0.1 | 2.9 | 0.4 | 1.9 | 3.4 | 0.25 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/005700 (spinaci crudi) |
| 28 | Ricotta vaccina | 146 | 10.9 | 7.04 | 3.5 | 3.5 | 0 | 8.8 | 0.2 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/166820 |
| 29 | Gorgonzola | 324 | 27.1 | 16.54 | 1 | 1 | 0 | 19.1 | 1.5 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/162400 |
| 30 | Parmigiano Reggiano | 397 | 29.7 | 18.62 | 0 | 0 | 0 | 32.4 | 1.5 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/166000 (carboidrati tracce) |
| 31 | Fontina | 361 | 28.9 | 17.69 | 0.8 | 0.8 | 0 | 24.5 | 1.72 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/162020 |
| 32 | Panna da cucina | 233 | 23 | 13.82 | 4 | 4 | 0 | 2.7 | 0.1 | si | salt | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/140400 (23% lipidi; sodio non riportato: stima) |
| 33 | Uovo di gallina | 128 | 8.7 | 3.76 | 0 | 0 | 0 | 12.4 | 0.34 | si | - | CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/181100 (carboidrati tracce) |
| 34 | Patatine fritte | 290 | 14 | 2.5 | 40 | 0.3 | 3.8 | 3.5 | 0.48 | si | salt | McCance & Widdowson CoFID 2021 (PHE): chips fine cut from fast food outlets, media di 5 campioni, fritte in olio (https://patient.info/nutrition/foods/potato-chips-fine-cut-from-fast-food-outlets); riscontro USDA fast foods french fried in vegetable oil ~312 kcal. CREA 006517 (192 kcal) scartata: non fritte in olio da pizzeria |

## Pizze (sintesi) - 34 pizze, nome alimento = nome ricetta (<= 50 car.)
kcal giuseppe/cena: n.d. = pizza assente nella fonte. Scarto % = kcal ricostruite vs media delle fonti disponibili.
| # | Alimento/ricetta | crudo g | cotto g | kcal intera | kcal/100 g | kcal giuseppe | kcal cena | scarto % vs media fonti | controlli |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Pizza Marinara | 348 | 295.5 | 618 | 209.0 | 760 | 500 | -2% | ok |
| 2 | Pizza Margherita | 425 | 362.5 | 839 | 231.5 | 890 | 700 | +6% | ok |
| 3 | Pizza Bufalina | 425 | 362.5 | 874 | 241.2 | 970 | 830 | -3% | ok |
| 4 | Pizza Bianca | 388 | 338.5 | 928 | 274.0 | n.d. | 760 | +22% | ok |
| 5 | Pizza Siciliana | 465 | 398.5 | 855 | 214.7 | 810 | n.d. | +6% | ok |
| 6 | Pizza Romana | 458 | 394.2 | 893 | 226.4 | 910 | n.d. | -2% | ok |
| 7 | Pizza Carciofini | 485 | 416.5 | 899 | 215.9 | 940 | n.d. | -4% | ok |
| 8 | Pizza Porcini | 505 | 418.5 | 864 | 206.5 | 955 | n.d. | -10% | ok |
| 9 | Pizza Vegetariana | 545 | 482.5 | 921 | 190.9 | 960 | 780 | +6% | ok |
| 10 | Pizza Al tonno | 495 | 429 | 974 | 227.0 | 982 | n.d. | -1% | ok |
| 11 | Pizza Tonno e cipolla | 525 | 447.5 | 966 | 215.8 | n.d. | 850 | +14% | ok |
| 12 | Pizza Wurstel | 505 | 422.5 | 1046 | 247.7 | 1006 | n.d. | +4% | ok |
| 13 | Pizza Caprese | 475 | 407 | 894 | 219.7 | 1030 | n.d. | -13% | ok |
| 14 | Pizza Frutti di mare | 445 | 373.5 | 673 | 180.2 | 1090 | n.d. | -38% | ok |
| 15 | Pizza Bresaola | 510 | 446.8 | 981 | 219.6 | 1090 | n.d. | -10% | ok |
| 16 | Pizza Pugliese | 485 | 410.5 | 876 | 213.3 | 1120 | n.d. | -22% | ok |
| 17 | Pizza Tirolese | 525 | 435 | 1001 | 230.1 | 1160 | n.d. | -14% | ok |
| 18 | Pizza Parmigiana | 540 | 466.8 | 1010 | 216.3 | 1170 | n.d. | -14% | ok |
| 19 | Pizza Ricotta e spinaci | 525 | 441 | 889 | 201.7 | 1180 | n.d. | -25% | ok |
| 20 | Pizza Diavola | 485 | 407.5 | 1066 | 261.6 | 1230 | 880 | +1% | ok |
| 21 | Pizza Deliziosa | 565 | 478.5 | 960 | 200.7 | 1237 | n.d. | -22% | ok |
| 22 | Pizza Contadina | 585 | 492.5 | 1068 | 216.8 | 1250 | n.d. | -15% | ok |
| 23 | Pizza Capricciosa | 560 | 477.5 | 963 | 201.7 | 1286 | 860 | -10% | ok |
| 24 | Pizza Salsiccia | 525 | 437.5 | 1143 | 261.3 | 1290 | n.d. | -11% | ok |
| 25 | Pizza Panna e crudo | 445 | 392 | 1052 | 268.4 | 1390 | n.d. | -24% | ok |
| 26 | Pizza Patatine | 525 | 452.5 | 1129 | 249.6 | 1392 | n.d. | -19% | ok |
| 27 | Pizza Quattro formaggi | 420 | 367.8 | 1097 | 298.2 | 1405 | 960 | -7% | ok |
| 28 | Pizza Carbonara | 470 | 404.2 | 1117 | 276.2 | 1560 | n.d. | -28% | ok |
| 29 | Pizza Principessa | 545 | 459.5 | 988 | 215.0 | n.d. | 890 | +11% | ok |
| 30 | Pizza Prosciutto e funghi | 545 | 458.5 | 936 | 204.3 | n.d. | 820 | +14% | ok |
| 31 | Pizza Quattro stagioni | 530 | 452.5 | 937 | 207.0 | n.d. | 840 | +12% | ok |
| 32 | Pizza Americana | 575 | 487 | 1253 | 257.2 | n.d. | 930 | +35% | ok |
| 33 | Pizza Crudaiola | 525 | 449.5 | 936 | 208.3 | n.d. | 780 | +20% | ok |
| 34 | Pizza Boscaiola | 515 | 427 | 1006 | 235.5 | n.d. | 890 | +13% | ok |

Fuori scala (scarto oltre +-25%): **Frutti di mare -38%** (ricostruita 673 vs social 1090: 120 g di molluschi crudi; la fonte social presumibilmente include piu olio/condimento), **Americana +35%** (1253 vs 930 cena: wurstel + 80 g di patatine fritte; la fonte cena e probabilmente una pizza piu piccola), Carbonara -28%, Ricotta e spinaci -25%, Panna e crudo -24%. Le due fonti social divergono di 15-40% fra loro, quindi lo scarto e indicativo. Nessuna pizza viola i controlli di coerenza. Le piu caloriche: Americana 1253, Salsiccia 1143, Patatine 1129, Carbonara 1117; le piu leggere Marinara 618 e Frutti di mare 673. Nessun giudizio di valore: sono scelte piu o meno coerenti con l'obiettivo.

## Dettaglio composizioni (grammi crudi; totali; per 100 g di cotto: kcal, grassi, saturi, carb, zuccheri, fibre, proteine, sale)
**Pizza Marinara** - Impasto pizza crudo 250 g, Passata di pomodoro 90 g, Olio extra vergine d'oliva 8 g
  Totali: 618 kcal, grassi 15.2 (saturi 2.2), carb 107.4 (zuccheri 5.2), fibre 4.6, proteine 17.3, sale 4.10 g. Per 100 g cotto: 209.0 kcal, 5.14 / 0.76 / 36.35 / 1.76 / 1.56 / 5.86 / 1.37

**Pizza Margherita** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Olio extra vergine d'oliva 5 g
  Totali: 839 kcal, grassi 31.7 (saturi 13.8), carb 107.5 (zuccheri 5.3), fibre 4.3, proteine 35.8, sale 4.60 g. Per 100 g cotto: 231.5 kcal, 8.73 / 3.81 / 29.66 / 1.46 / 1.19 / 9.86 / 1.26

**Pizza Bufalina** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di bufala 100 g, Olio extra vergine d'oliva 5 g
  Totali: 874 kcal, grassi 36.6 (saturi 17.3), carb 107.2 (zuccheri 5.0), fibre 4.3, proteine 33.8, sale 4.50 g. Per 100 g cotto: 241.2 kcal, 10.09 / 4.77 / 29.58 / 1.38 / 1.19 / 9.31 / 1.23

**Pizza Bianca** - Impasto pizza crudo 250 g, Mozzarella di vacca 130 g, Olio extra vergine d'oliva 8 g
  Totali: 928 kcal, grassi 40.4 (saturi 17.8), carb 105.6 (zuccheri 3.4), fibre 3.2, proteine 40.5, sale 4.70 g. Per 100 g cotto: 274.0 kcal, 11.93 / 5.27 / 31.21 / 1.01 / 0.96 / 11.95 / 1.38

**Pizza Siciliana** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 80 g, Acciughe sott'olio 20 g, Olive nere in salamoia 15 g, Capperi 5 g, Cipolla 20 g, Olio extra vergine d'oliva 5 g
  Totali: 855 kcal, grassi 32.0 (saturi 12.2), carb 108.8 (zuccheri 6.4), fibre 5.1, proteine 37.6, sale 7.00 g. Per 100 g cotto: 214.7 kcal, 8.02 / 3.07 / 27.30 / 1.61 / 1.28 / 9.45 / 1.76

**Pizza Romana** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Acciughe sott'olio 25 g, Capperi 8 g, Olio extra vergine d'oliva 5 g
  Totali: 893 kcal, grassi 34.6 (saturi 14.5), carb 107.7 (zuccheri 5.4), fibre 4.6, proteine 42.4, sale 7.30 g. Per 100 g cotto: 226.4 kcal, 8.77 / 3.68 / 27.32 / 1.37 / 1.16 / 10.76 / 1.85

**Pizza Carciofini** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Carciofini sott'olio 60 g, Olio extra vergine d'oliva 5 g
  Totali: 899 kcal, grassi 36.2 (saturi 14.5), carb 109.1 (zuccheri 5.8), fibre 6.0, proteine 37.0, sale 5.20 g. Per 100 g cotto: 215.9 kcal, 8.68 / 3.49 / 26.21 / 1.39 / 1.44 / 8.89 / 1.25

**Pizza Porcini** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Funghi porcini 80 g, Olio extra vergine d'oliva 5 g
  Totali: 864 kcal, grassi 32.2 (saturi 13.9), carb 108.3 (zuccheri 6.1), fibre 6.3, proteine 38.9, sale 4.70 g. Per 100 g cotto: 206.5 kcal, 7.70 / 3.32 / 25.88 / 1.46 / 1.51 / 9.29 / 1.11

**Pizza Vegetariana** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Verdure grigliate miste 120 g, Olio extra vergine d'oliva 5 g
  Totali: 921 kcal, grassi 36.9 (saturi 14.6), carb 113.2 (zuccheri 11.0), fibre 7.3, proteine 37.5, sale 4.60 g. Per 100 g cotto: 190.9 kcal, 7.64 / 3.03 / 23.47 / 2.28 / 1.51 / 7.78 / 0.94

**Pizza Al tonno** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Tonno sott'olio sgocciolato 70 g, Olio extra vergine d'oliva 5 g
  Totali: 974 kcal, grassi 38.7 (saturi 15.1), carb 107.5 (zuccheri 5.3), fibre 4.3, proteine 53.4, sale 5.10 g. Per 100 g cotto: 227.0 kcal, 9.03 / 3.53 / 25.06 / 1.24 / 1.00 / 12.45 / 1.19

**Pizza Tonno e cipolla** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Tonno sott'olio sgocciolato 60 g, Cipolla 40 g, Olio extra vergine d'oliva 5 g
  Totali: 966 kcal, grassi 37.8 (saturi 14.9), carb 109.8 (zuccheri 7.6), fibre 4.7, proteine 51.3, sale 5.00 g. Per 100 g cotto: 215.8 kcal, 8.44 / 3.34 / 24.54 / 1.69 / 1.05 / 11.46 / 1.13

**Pizza Wurstel** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Wurstel 80 g, Olio extra vergine d'oliva 5 g
  Totali: 1046 kcal, grassi 49.4 (saturi 19.2), carb 107.8 (zuccheri 5.3), fibre 4.3, proteine 47.4, sale 6.40 g. Per 100 g cotto: 247.7 kcal, 11.70 / 4.54 / 25.51 / 1.25 / 1.02 / 11.23 / 1.51

**Pizza Caprese** - Impasto pizza crudo 250 g, Mozzarella di vacca 120 g, Pomodorini freschi 100 g, Olio extra vergine d'oliva 5 g
  Totali: 894 kcal, grassi 35.6 (saturi 16.2), carb 108.4 (zuccheri 6.1), fibre 4.2, proteine 39.8, sale 4.60 g. Per 100 g cotto: 219.7 kcal, 8.75 / 3.98 / 26.63 / 1.51 / 1.04 / 9.78 / 1.14

**Pizza Frutti di mare** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Frutti di mare misti 120 g, Olio extra vergine d'oliva 5 g
  Totali: 673 kcal, grassi 14.4 (saturi 2.6), carb 110.0 (zuccheri 5.0), fibre 4.3, proteine 30.7, sale 5.10 g. Per 100 g cotto: 180.2 kcal, 3.86 / 0.69 / 29.45 / 1.33 / 1.15 / 8.22 / 1.37

**Pizza Bresaola** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Bresaola 50 g, Rucola 20 g, Parmigiano Reggiano 15 g, Olio extra vergine d'oliva 5 g
  Totali: 981 kcal, grassi 37.2 (saturi 16.9), carb 108.5 (zuccheri 6.1), fibre 4.5, proteine 57.7, sale 6.80 g. Per 100 g cotto: 219.6 kcal, 8.32 / 3.78 / 24.29 / 1.36 / 1.00 / 12.91 / 1.52

**Pizza Pugliese** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Cipolla 40 g, Olive nere in salamoia 20 g, Olio extra vergine d'oliva 5 g
  Totali: 876 kcal, grassi 34.2 (saturi 14.2), carb 110.0 (zuccheri 7.7), fibre 5.3, proteine 36.3, sale 5.20 g. Per 100 g cotto: 213.3 kcal, 8.33 / 3.45 / 26.80 / 1.87 / 1.29 / 8.85 / 1.26

**Pizza Tirolese** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Speck 50 g, Funghi champignon 50 g, Olio extra vergine d'oliva 5 g
  Totali: 1001 kcal, grassi 41.3 (saturi 16.8), carb 108.5 (zuccheri 5.7), fibre 5.5, proteine 53.0, sale 6.60 g. Per 100 g cotto: 230.1 kcal, 9.50 / 3.86 / 24.95 / 1.31 / 1.25 / 12.17 / 1.52

**Pizza Parmigiana** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Melanzane fritte 100 g, Parmigiano Reggiano 15 g, Olio extra vergine d'oliva 5 g
  Totali: 1010 kcal, grassi 46.5 (saturi 18.1), carb 109.9 (zuccheri 7.6), fibre 6.6, proteine 41.5, sale 4.80 g. Per 100 g cotto: 216.3 kcal, 9.96 / 3.88 / 23.54 / 1.64 / 1.42 / 8.90 / 1.03

**Pizza Ricotta e spinaci** - Impasto pizza crudo 250 g, Passata di pomodoro 50 g, Mozzarella di vacca 70 g, Ricotta vaccina 70 g, Spinaci 80 g, Olio extra vergine d'oliva 5 g
  Totali: 889 kcal, grassi 34.0 (saturi 15.2), carb 111.5 (zuccheri 7.3), fibre 5.5, proteine 38.8, sale 4.70 g. Per 100 g cotto: 201.7 kcal, 7.70 / 3.45 / 25.28 / 1.65 / 1.25 / 8.79 / 1.07

**Pizza Diavola** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Salame piccante 60 g, Olio extra vergine d'oliva 5 g
  Totali: 1066 kcal, grassi 49.5 (saturi 19.6), carb 107.6 (zuccheri 5.3), fibre 4.3, proteine 52.2, sale 7.00 g. Per 100 g cotto: 261.6 kcal, 12.14 / 4.81 / 26.42 / 1.30 / 1.06 / 12.81 / 1.72

**Pizza Deliziosa** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Prosciutto cotto 50 g, Funghi champignon 50 g, Carciofini sott'olio 40 g, Olio extra vergine d'oliva 5 g
  Totali: 960 kcal, grassi 38.6 (saturi 15.7), carb 109.9 (zuccheri 6.0), fibre 6.6, proteine 46.3, sale 6.00 g. Per 100 g cotto: 200.7 kcal, 8.06 / 3.29 / 22.96 / 1.26 / 1.37 / 9.68 / 1.26

**Pizza Contadina** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Salsiccia fresca di maiale 60 g, Funghi champignon 50 g, Verdure grigliate miste 50 g, Olio extra vergine d'oliva 5 g
  Totali: 1068 kcal, grassi 50.0 (saturi 19.8), carb 110.7 (zuccheri 8.4), fibre 6.7, proteine 47.6, sale 6.20 g. Per 100 g cotto: 216.8 kcal, 10.14 / 4.01 / 22.47 / 1.71 / 1.36 / 9.66 / 1.26

**Pizza Capricciosa** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Prosciutto cotto 40 g, Funghi champignon 40 g, Carciofini sott'olio 40 g, Olive nere in salamoia 15 g, Olio extra vergine d'oliva 5 g
  Totali: 963 kcal, grassi 39.7 (saturi 15.7), carb 109.8 (zuccheri 6.0), fibre 6.8, proteine 44.5, sale 6.30 g. Per 100 g cotto: 201.7 kcal, 8.30 / 3.29 / 22.99 / 1.26 / 1.42 / 9.32 / 1.32

**Pizza Salsiccia** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Salsiccia fresca di maiale 100 g, Olio extra vergine d'oliva 5 g
  Totali: 1143 kcal, grassi 58.4 (saturi 23.2), carb 108.1 (zuccheri 5.9), fibre 4.3, proteine 51.2, sale 7.30 g. Per 100 g cotto: 261.3 kcal, 13.34 / 5.30 / 24.71 / 1.35 / 0.98 / 11.69 / 1.67

**Pizza Panna e crudo** - Impasto pizza crudo 250 g, Mozzarella di vacca 100 g, Panna da cucina 40 g, Prosciutto crudo 50 g, Olio extra vergine d'oliva 5 g
  Totali: 1052 kcal, grassi 49.9 (saturi 22.1), carb 107.2 (zuccheri 4.8), fibre 3.2, proteine 48.9, sale 6.80 g. Per 100 g cotto: 268.4 kcal, 12.72 / 5.64 / 27.34 / 1.22 / 0.83 / 12.47 / 1.73

**Pizza Patatine** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Patatine fritte 100 g, Olio extra vergine d'oliva 5 g
  Totali: 1129 kcal, grassi 45.7 (saturi 16.3), carb 147.5 (zuccheri 5.6), fibre 8.1, proteine 39.3, sale 5.00 g. Per 100 g cotto: 249.6 kcal, 10.09 / 3.60 / 32.60 / 1.24 / 1.79 / 8.68 / 1.11

**Pizza Quattro formaggi** - Impasto pizza crudo 250 g, Mozzarella di vacca 60 g, Gorgonzola 40 g, Parmigiano Reggiano 25 g, Fontina 40 g, Olio extra vergine d'oliva 5 g
  Totali: 1097 kcal, grassi 53.5 (saturi 27.3), carb 105.9 (zuccheri 3.6), fibre 3.2, proteine 52.9, sale 6.00 g. Per 100 g cotto: 298.2 kcal, 14.56 / 7.44 / 28.79 / 0.99 / 0.88 / 14.39 / 1.63

**Pizza Carbonara** - Impasto pizza crudo 250 g, Mozzarella di vacca 100 g, Uovo di gallina 50 g, Pancetta 50 g, Parmigiano Reggiano 15 g, Olio extra vergine d'oliva 5 g
  Totali: 1117 kcal, grassi 54.4 (saturi 23.3), carb 105.4 (zuccheri 3.2), fibre 3.2, proteine 56.4, sale 6.20 g. Per 100 g cotto: 276.2 kcal, 13.45 / 5.77 / 26.08 / 0.79 / 0.80 / 13.94 / 1.53

**Pizza Principessa** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Prosciutto cotto 50 g, Panna da cucina 30 g, Funghi champignon 40 g, Olio extra vergine d'oliva 5 g
  Totali: 988 kcal, grassi 42.4 (saturi 19.4), carb 109.9 (zuccheri 6.8), fibre 5.2, proteine 45.9, sale 5.60 g. Per 100 g cotto: 215.0 kcal, 9.24 / 4.22 / 23.92 / 1.48 / 1.14 / 9.99 / 1.23

**Pizza Prosciutto e funghi** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Prosciutto cotto 60 g, Funghi champignon 60 g, Olio extra vergine d'oliva 5 g
  Totali: 936 kcal, grassi 36.3 (saturi 15.5), carb 109.0 (zuccheri 5.8), fibre 5.7, proteine 47.4, sale 5.80 g. Per 100 g cotto: 204.3 kcal, 7.93 / 3.39 / 23.78 / 1.26 / 1.24 / 10.34 / 1.27

**Pizza Quattro stagioni** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Prosciutto cotto 30 g, Funghi champignon 30 g, Carciofini sott'olio 30 g, Olive nere in salamoia 15 g, Olio extra vergine d'oliva 5 g
  Totali: 937 kcal, grassi 38.1 (saturi 15.3), carb 109.2 (zuccheri 5.9), fibre 6.3, proteine 42.3, sale 6.00 g. Per 100 g cotto: 207.0 kcal, 8.43 / 3.38 / 24.14 / 1.29 / 1.39 / 9.35 / 1.32

**Pizza Americana** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Wurstel 70 g, Patatine fritte 80 g, Olio extra vergine d'oliva 5 g
  Totali: 1253 kcal, grassi 58.4 (saturi 20.5), carb 139.7 (zuccheri 5.5), fibre 7.3, proteine 48.8, sale 6.50 g. Per 100 g cotto: 257.2 kcal, 11.99 / 4.21 / 28.69 / 1.14 / 1.51 / 10.02 / 1.34

**Pizza Crudaiola** - Impasto pizza crudo 250 g, Passata di pomodoro 70 g, Mozzarella di vacca 100 g, Pomodorini freschi 60 g, Rucola 20 g, Parmigiano Reggiano 20 g, Olio extra vergine d'oliva 5 g
  Totali: 936 kcal, grassi 37.8 (saturi 17.5), carb 110.0 (zuccheri 7.8), fibre 5.1, proteine 43.5, sale 4.90 g. Per 100 g cotto: 208.3 kcal, 8.40 / 3.90 / 24.47 / 1.73 / 1.13 / 9.67 / 1.08

**Pizza Boscaiola** - Impasto pizza crudo 250 g, Passata di pomodoro 50 g, Mozzarella di vacca 100 g, Funghi porcini 60 g, Salsiccia fresca di maiale 50 g, Olio extra vergine d'oliva 5 g
  Totali: 1006 kcal, grassi 45.4 (saturi 18.6), carb 107.8 (zuccheri 5.6), fibre 5.5, proteine 45.5, sale 6.00 g. Per 100 g cotto: 235.5 kcal, 10.63 / 4.35 / 25.25 / 1.31 / 1.29 / 10.67 / 1.40

## Dataset JSON
```json
{
 "ingredients": [
  {
   "name": "Impasto pizza crudo",
   "per100": {
    "kcal": 210.67,
    "fat": 2.81,
    "sat": 0.43,
    "carb": 41.89,
    "sugar": 1.0,
    "fiber": 1.3,
    "protein": 6.46,
    "salt": 1.61
   },
   "source": "Calcolato: farina 00 58,5 g (CREA 000220), acqua 37,3 g, sale 1,6 g, lievito di birra 0,2 g (CREA 503100), olio EVO 2,4 g (CREA 009210)",
   "verified": true,
   "uncertain": [
    "sat"
   ],
   "category": "Panificati",
   "existingFood": null
  },
  {
   "name": "Passata di pomodoro",
   "per100": {
    "kcal": 21,
    "fat": 0.2,
    "sat": 0.0,
    "carb": 3.0,
    "sugar": 3.0,
    "fiber": 1.5,
    "protein": 1.3,
    "salt": 0.04
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/006670 (Pomodori, passata)",
   "verified": true,
   "uncertain": [],
   "category": "Prodotti Vegetali",
   "existingFood": null
  },
  {
   "name": "Mozzarella di vacca",
   "per100": {
    "kcal": 253,
    "fat": 19.5,
    "sat": 12.0,
    "carb": 0.7,
    "sugar": 0.7,
    "fiber": 0,
    "protein": 18.7,
    "salt": 0.5
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/164820 (saturi non riportati: stima 10,1-12,3 g da schede/etichette)",
   "verified": true,
   "uncertain": [
    "sat"
   ],
   "category": "Latticini",
   "existingFood": null
  },
  {
   "name": "Mozzarella di bufala",
   "per100": {
    "kcal": 288,
    "fat": 24.4,
    "sat": 15.5,
    "carb": 0.4,
    "sugar": 0.4,
    "fiber": 0,
    "protein": 16.7,
    "salt": 0.4
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/164810 (saturi e sodio non riportati: stime)",
   "verified": true,
   "uncertain": [
    "sat",
    "salt"
   ],
   "category": "Latticini",
   "existingFood": null
  },
  {
   "name": "Olio extra vergine d'oliva",
   "per100": {
    "kcal": 899,
    "fat": 99.9,
    "sat": 14.5,
    "carb": 0,
    "sugar": 0,
    "fiber": 0,
    "protein": 0,
    "salt": 0.0
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/009210 (899 kcal, 99,9 g; saturi 15,32% degli acidi grassi = 14,5 g); alimento gia nel DB",
   "verified": true,
   "uncertain": [],
   "category": "Oli e grassi alimentari",
   "existingFood": "Olio extra vergine d'oliva"
  },
  {
   "name": "Prosciutto cotto",
   "per100": {
    "kcal": 138,
    "fat": 7.6,
    "sat": 2.9,
    "carb": 1.7,
    "sugar": 0,
    "fiber": 0,
    "protein": 15.7,
    "salt": 2.1
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/110400",
   "verified": true,
   "uncertain": [],
   "category": "Fonti Proteiche",
   "existingFood": null
  },
  {
   "name": "Prosciutto crudo",
   "per100": {
    "kcal": 269,
    "fat": 18.3,
    "sat": 5.55,
    "carb": 0.3,
    "sugar": 0,
    "fiber": 0,
    "protein": 25.9,
    "salt": 4.4
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/110510 (Parma DOP)",
   "verified": true,
   "uncertain": [],
   "category": "Fonti Proteiche",
   "existingFood": null
  },
  {
   "name": "Speck",
   "per100": {
    "kcal": 299,
    "fat": 19.1,
    "sat": 5.99,
    "carb": 1.2,
    "sugar": 0,
    "fiber": 0,
    "protein": 30.7,
    "salt": 4.1
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/110800 (Speck Alto Adige IGP)",
   "verified": true,
   "uncertain": [],
   "category": "Fonti Proteiche",
   "existingFood": null
  },
  {
   "name": "Salame piccante",
   "per100": {
    "kcal": 378,
    "fat": 29.7,
    "sat": 9.65,
    "carb": 0.2,
    "sugar": 0,
    "fiber": 0,
    "protein": 27.4,
    "salt": 4.1
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/110650 (Salame Napoli, proxy del piccante)",
   "verified": true,
   "uncertain": [],
   "category": "Fonti Proteiche",
   "existingFood": null
  },
  {
   "name": "Salsiccia fresca di maiale",
   "per100": {
    "kcal": 304,
    "fat": 26.7,
    "sat": 9.39,
    "carb": 0.6,
    "sugar": 0.6,
    "fiber": 0,
    "protein": 15.4,
    "salt": 2.75
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/110710 (saturi non riportati: 37% stimato come altri salumi suini)",
   "verified": true,
   "uncertain": [
    "sat"
   ],
   "category": "Fonti Proteiche",
   "existingFood": null
  },
  {
   "name": "Wurstel",
   "per100": {
    "kcal": 259,
    "fat": 22.2,
    "sat": 6.73,
    "carb": 0.3,
    "sugar": 0,
    "fiber": 0,
    "protein": 14.6,
    "salt": 2.3
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/110906 (Wurstel di puro suino, cotto)",
   "verified": true,
   "uncertain": [],
   "category": "Fonti Proteiche",
   "existingFood": null
  },
  {
   "name": "Pancetta",
   "per100": {
    "kcal": 337,
    "fat": 28.1,
    "sat": 9.71,
    "carb": 0,
    "sugar": 0,
    "fiber": 0,
    "protein": 20.9,
    "salt": 2.54
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/110310 (Pancetta tesa)",
   "verified": true,
   "uncertain": [],
   "category": "Fonti Proteiche",
   "existingFood": null
  },
  {
   "name": "Bresaola",
   "per100": {
    "kcal": 152,
    "fat": 2.0,
    "sat": 0.63,
    "carb": 0.4,
    "sugar": 0,
    "fiber": 0,
    "protein": 33.1,
    "salt": 4.0
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/110020 (Bresaola della Valtellina IGP)",
   "verified": true,
   "uncertain": [],
   "category": "Fonti Proteiche",
   "existingFood": null
  },
  {
   "name": "Tonno sott'olio sgocciolato",
   "per100": {
    "kcal": 192,
    "fat": 10.1,
    "sat": 1.9,
    "carb": 0,
    "sugar": 0,
    "fiber": 0,
    "protein": 25.2,
    "salt": 0.79
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/123610 (saturi non riportati: stima 20% degli acidi grassi)",
   "verified": true,
   "uncertain": [
    "sat"
   ],
   "category": "Fonti Proteiche",
   "existingFood": null
  },
  {
   "name": "Acciughe sott'olio",
   "per100": {
    "kcal": 206,
    "fat": 11.3,
    "sat": 2.7,
    "carb": 0.2,
    "sugar": 0.2,
    "fiber": 0,
    "protein": 25.9,
    "salt": 9.0
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/120020 (kcal/macro). Sodio CREA 480 mg ritenuto troppo basso per il prodotto commerciale: sale 9,0 g da USDA 3668 mg Na / etichette IT 8-13 g; saturi stimati",
   "verified": true,
   "uncertain": [
    "sat",
    "salt"
   ],
   "category": "Fonti Proteiche",
   "existingFood": null
  },
  {
   "name": "Capperi",
   "per100": {
    "kcal": 23,
    "fat": 0.9,
    "sat": 0.2,
    "carb": 1.7,
    "sugar": 0.4,
    "fiber": 3.2,
    "protein": 2.4,
    "salt": 5.9
   },
   "source": "USDA FDC 02054 Capers canned (via specchi: 23 kcal, 0,86 g, carb 4,89 - fibre 3,2, prot 2,36, Na 2348 mg); saturi/zuccheri stimati",
   "verified": true,
   "uncertain": [
    "sat",
    "sugar"
   ],
   "category": "Condimenti",
   "existingFood": null
  },
  {
   "name": "Frutti di mare misti",
   "per100": {
    "kcal": 72.33,
    "fat": 1.87,
    "sat": 0.65,
    "carb": 2.63,
    "sugar": 0.3,
    "fiber": 0.0,
    "protein": 11.37,
    "salt": 0.89
   },
   "source": "Media 1/3 cozza (CREA 127120), 1/3 vongola (127170), 1/3 calamaro (127100), crudi",
   "verified": true,
   "uncertain": [
    "sat"
   ],
   "category": "Fonti Proteiche",
   "existingFood": null
  },
  {
   "name": "Funghi champignon",
   "per100": {
    "kcal": 24,
    "fat": 0.2,
    "sat": 0.0,
    "carb": 0.8,
    "sugar": 0.8,
    "fiber": 2.3,
    "protein": 3.7,
    "salt": 0.01
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/006000 (prataioli crudi)",
   "verified": true,
   "uncertain": [],
   "category": "Prodotti Vegetali",
   "existingFood": null
  },
  {
   "name": "Funghi porcini",
   "per100": {
    "kcal": 31,
    "fat": 0.7,
    "sat": 0.1,
    "carb": 1.0,
    "sugar": 1.0,
    "fiber": 2.5,
    "protein": 3.9,
    "salt": 0.13
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/006030 (porcini crudi)",
   "verified": true,
   "uncertain": [],
   "category": "Prodotti Vegetali",
   "existingFood": null
  },
  {
   "name": "Carciofini sott'olio",
   "per100": {
    "kcal": 100,
    "fat": 7.5,
    "sat": 1.2,
    "carb": 2.7,
    "sugar": 0.8,
    "fiber": 2.8,
    "protein": 2.1,
    "salt": 1.1
   },
   "source": "Etichette IT tipiche (La Nocellara 130 kcal; Esselunga 93; generico 88; Baresa 119; Bennet 71); non presenti in CREA",
   "verified": true,
   "uncertain": [
    "kcal",
    "fat",
    "sat",
    "salt"
   ],
   "category": "Prodotti Vegetali",
   "existingFood": null
  },
  {
   "name": "Olive nere in salamoia",
   "per100": {
    "kcal": 125,
    "fat": 12.5,
    "sat": 1.8,
    "carb": 1.0,
    "sugar": 0.5,
    "fiber": 3.0,
    "protein": 0.8,
    "salt": 3.0
   },
   "source": "Etichette IT tipiche (FatSecret 119-151 kcal, ~13 g grassi); USDA olive nere in scatola Na 735 mg; CREA 008810/008800 (243-277 kcal) esclusi: non in salamoia",
   "verified": true,
   "uncertain": [
    "sat",
    "salt",
    "kcal"
   ],
   "category": "Condimenti",
   "existingFood": null
  },
  {
   "name": "Cipolla",
   "per100": {
    "kcal": 28,
    "fat": 0.1,
    "sat": 0.0,
    "carb": 5.7,
    "sugar": 5.7,
    "fiber": 1.0,
    "protein": 1.0,
    "salt": 0.03
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/005300 (cipolle crude)",
   "verified": true,
   "uncertain": [],
   "category": "Prodotti Vegetali",
   "existingFood": null
  },
  {
   "name": "Pomodorini freschi",
   "per100": {
    "kcal": 19,
    "fat": 0.2,
    "sat": 0.0,
    "carb": 2.8,
    "sugar": 2.8,
    "fiber": 1.0,
    "protein": 1.2,
    "salt": 0.01
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/006600 (pomodori da insalata). La scheda 006650 (ciliegino: 37 kcal, zuccheri 9,0 > carb 7,2) e incoerente: scartata",
   "verified": true,
   "uncertain": [],
   "category": "Prodotti Vegetali",
   "existingFood": null
  },
  {
   "name": "Rucola",
   "per100": {
    "kcal": 30,
    "fat": 0.3,
    "sat": 0.0,
    "carb": 3.9,
    "sugar": 3.9,
    "fiber": 0.9,
    "protein": 2.6,
    "salt": 0.07
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/005460 (sodio non riportato: ~27 mg da USDA)",
   "verified": true,
   "uncertain": [
    "salt"
   ],
   "category": "Prodotti Vegetali",
   "existingFood": null
  },
  {
   "name": "Verdure grigliate miste",
   "per100": {
    "kcal": 68.03,
    "fat": 4.34,
    "sat": 0.67,
    "carb": 4.77,
    "sugar": 4.77,
    "fiber": 2.47,
    "protein": 1.47,
    "salt": 0.0
   },
   "source": "Calcolato: 1,30 g crudi per g di grigliato (1/3 zucchine CREA 005730, 1/3 peperoni 005610, 1/3 melanzane 005500) + 4 g olio EVO per 100 g",
   "verified": true,
   "uncertain": [
    "sat",
    "salt"
   ],
   "category": "Prodotti Vegetali",
   "existingFood": null
  },
  {
   "name": "Melanzane fritte",
   "per100": {
    "kcal": 110.6,
    "fat": 10.35,
    "sat": 1.54,
    "carb": 2.34,
    "sugar": 2.34,
    "fiber": 2.34,
    "protein": 0.9,
    "salt": 0.01
   },
   "source": "Calcolato: 0,90 g melanzane crude (CREA 005500) + 10 g olio EVO assorbito per 100 g (ipotesi di assorbimento)",
   "verified": false,
   "uncertain": [
    "kcal",
    "fat",
    "sat"
   ],
   "category": "Prodotti Vegetali",
   "existingFood": null
  },
  {
   "name": "Spinaci",
   "per100": {
    "kcal": 35,
    "fat": 0.7,
    "sat": 0.1,
    "carb": 2.9,
    "sugar": 0.4,
    "fiber": 1.9,
    "protein": 3.4,
    "salt": 0.25
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/005700 (spinaci crudi)",
   "verified": true,
   "uncertain": [],
   "category": "Prodotti Vegetali",
   "existingFood": null
  },
  {
   "name": "Ricotta vaccina",
   "per100": {
    "kcal": 146,
    "fat": 10.9,
    "sat": 7.04,
    "carb": 3.5,
    "sugar": 3.5,
    "fiber": 0,
    "protein": 8.8,
    "salt": 0.2
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/166820",
   "verified": true,
   "uncertain": [],
   "category": "Latticini",
   "existingFood": null
  },
  {
   "name": "Gorgonzola",
   "per100": {
    "kcal": 324,
    "fat": 27.1,
    "sat": 16.54,
    "carb": 1.0,
    "sugar": 1.0,
    "fiber": 0,
    "protein": 19.1,
    "salt": 1.5
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/162400",
   "verified": true,
   "uncertain": [],
   "category": "Latticini",
   "existingFood": null
  },
  {
   "name": "Parmigiano Reggiano",
   "per100": {
    "kcal": 397,
    "fat": 29.7,
    "sat": 18.62,
    "carb": 0,
    "sugar": 0,
    "fiber": 0,
    "protein": 32.4,
    "salt": 1.5
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/166000 (carboidrati tracce)",
   "verified": true,
   "uncertain": [],
   "category": "Latticini",
   "existingFood": null
  },
  {
   "name": "Fontina",
   "per100": {
    "kcal": 361,
    "fat": 28.9,
    "sat": 17.69,
    "carb": 0.8,
    "sugar": 0.8,
    "fiber": 0,
    "protein": 24.5,
    "salt": 1.72
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/162020",
   "verified": true,
   "uncertain": [],
   "category": "Latticini",
   "existingFood": null
  },
  {
   "name": "Panna da cucina",
   "per100": {
    "kcal": 233,
    "fat": 23.0,
    "sat": 13.82,
    "carb": 4.0,
    "sugar": 4.0,
    "fiber": 0,
    "protein": 2.7,
    "salt": 0.1
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/140400 (23% lipidi; sodio non riportato: stima)",
   "verified": true,
   "uncertain": [
    "salt"
   ],
   "category": "Latticini",
   "existingFood": null
  },
  {
   "name": "Uovo di gallina",
   "per100": {
    "kcal": 128,
    "fat": 8.7,
    "sat": 3.76,
    "carb": 0,
    "sugar": 0,
    "fiber": 0,
    "protein": 12.4,
    "salt": 0.34
   },
   "source": "CREA https://www.alimentinutrizione.it/tabelle-nutrizionali/181100 (carboidrati tracce)",
   "verified": true,
   "uncertain": [],
   "category": "Fonti Proteiche",
   "existingFood": null
  },
  {
   "name": "Patatine fritte",
   "per100": {
    "kcal": 290,
    "fat": 14.0,
    "sat": 2.5,
    "carb": 40.0,
    "sugar": 0.3,
    "fiber": 3.8,
    "protein": 3.5,
    "salt": 0.48
   },
   "source": "McCance & Widdowson CoFID 2021 (PHE): chips fine cut from fast food outlets, media di 5 campioni, fritte in olio (https://patient.info/nutrition/foods/potato-chips-fine-cut-from-fast-food-outlets); riscontro USDA fast foods french fried in vegetable oil ~312 kcal. CREA 006517 (192 kcal) scartata: non fritte in olio da pizzeria",
   "verified": true,
   "uncertain": [
    "salt"
   ],
   "category": "Prodotti Vegetali",
   "existingFood": null
  }
 ],
 "pizzas": [
  {
   "name": "Pizza Marinara",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 90.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 8.0
    }
   ],
   "rawWeight": 348.0,
   "cookedWeight": 295.5,
   "totals": {
    "kcal": 617.5,
    "fat": 15.2,
    "sat": 2.2,
    "carb": 107.4,
    "sugar": 5.2,
    "fiber": 4.6,
    "protein": 17.3,
    "salt": 4.1
   },
   "per100": {
    "kcal": 208.97,
    "fat": 5.14,
    "sat": 0.76,
    "carb": 36.35,
    "sugar": 1.76,
    "fiber": 1.56,
    "protein": 5.86,
    "salt": 1.37
   },
   "kcalSocial": {
    "giuseppe": 760,
    "cena": 500
   }
  },
  {
   "name": "Pizza Margherita",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 425.0,
   "cookedWeight": 362.5,
   "totals": {
    "kcal": 839.3,
    "fat": 31.7,
    "sat": 13.8,
    "carb": 107.5,
    "sugar": 5.3,
    "fiber": 4.3,
    "protein": 35.8,
    "salt": 4.6
   },
   "per100": {
    "kcal": 231.54,
    "fat": 8.73,
    "sat": 3.81,
    "carb": 29.66,
    "sugar": 1.46,
    "fiber": 1.19,
    "protein": 9.86,
    "salt": 1.26
   },
   "kcalSocial": {
    "giuseppe": 890,
    "cena": 700
   }
  },
  {
   "name": "Pizza Bufalina",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di bufala",
     "grams": 100.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 425.0,
   "cookedWeight": 362.5,
   "totals": {
    "kcal": 874.3,
    "fat": 36.6,
    "sat": 17.3,
    "carb": 107.2,
    "sugar": 5.0,
    "fiber": 4.3,
    "protein": 33.8,
    "salt": 4.5
   },
   "per100": {
    "kcal": 241.19,
    "fat": 10.09,
    "sat": 4.77,
    "carb": 29.58,
    "sugar": 1.38,
    "fiber": 1.19,
    "protein": 9.31,
    "salt": 1.23
   },
   "kcalSocial": {
    "giuseppe": 970,
    "cena": 830
   }
  },
  {
   "name": "Pizza Bianca",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 130.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 8.0
    }
   ],
   "rawWeight": 388.0,
   "cookedWeight": 338.5,
   "totals": {
    "kcal": 927.5,
    "fat": 40.4,
    "sat": 17.8,
    "carb": 105.6,
    "sugar": 3.4,
    "fiber": 3.2,
    "protein": 40.5,
    "salt": 4.7
   },
   "per100": {
    "kcal": 274.0,
    "fat": 11.93,
    "sat": 5.27,
    "carb": 31.21,
    "sugar": 1.01,
    "fiber": 0.96,
    "protein": 11.95,
    "salt": 1.38
   },
   "kcalSocial": {
    "giuseppe": null,
    "cena": 760
   }
  },
  {
   "name": "Pizza Siciliana",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 80.0
    },
    {
     "name": "Acciughe sott'olio",
     "grams": 20.0
    },
    {
     "name": "Olive nere in salamoia",
     "grams": 15.0
    },
    {
     "name": "Capperi",
     "grams": 5.0
    },
    {
     "name": "Cipolla",
     "grams": 20.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 465.0,
   "cookedWeight": 398.5,
   "totals": {
    "kcal": 855.4,
    "fat": 32.0,
    "sat": 12.2,
    "carb": 108.8,
    "sugar": 6.4,
    "fiber": 5.1,
    "protein": 37.6,
    "salt": 7.0
   },
   "per100": {
    "kcal": 214.66,
    "fat": 8.02,
    "sat": 3.07,
    "carb": 27.3,
    "sugar": 1.61,
    "fiber": 1.28,
    "protein": 9.45,
    "salt": 1.76
   },
   "kcalSocial": {
    "giuseppe": 810,
    "cena": null
   }
  },
  {
   "name": "Pizza Romana",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Acciughe sott'olio",
     "grams": 25.0
    },
    {
     "name": "Capperi",
     "grams": 8.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 458.0,
   "cookedWeight": 394.2,
   "totals": {
    "kcal": 892.7,
    "fat": 34.6,
    "sat": 14.5,
    "carb": 107.7,
    "sugar": 5.4,
    "fiber": 4.6,
    "protein": 42.4,
    "salt": 7.3
   },
   "per100": {
    "kcal": 226.42,
    "fat": 8.77,
    "sat": 3.68,
    "carb": 27.32,
    "sugar": 1.37,
    "fiber": 1.16,
    "protein": 10.76,
    "salt": 1.85
   },
   "kcalSocial": {
    "giuseppe": 910,
    "cena": null
   }
  },
  {
   "name": "Pizza Carciofini",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Carciofini sott'olio",
     "grams": 60.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 485.0,
   "cookedWeight": 416.5,
   "totals": {
    "kcal": 899.3,
    "fat": 36.2,
    "sat": 14.5,
    "carb": 109.1,
    "sugar": 5.8,
    "fiber": 6.0,
    "protein": 37.0,
    "salt": 5.2
   },
   "per100": {
    "kcal": 215.92,
    "fat": 8.68,
    "sat": 3.49,
    "carb": 26.21,
    "sugar": 1.39,
    "fiber": 1.44,
    "protein": 8.89,
    "salt": 1.25
   },
   "kcalSocial": {
    "giuseppe": 940,
    "cena": null
   }
  },
  {
   "name": "Pizza Porcini",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Funghi porcini",
     "grams": 80.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 505.0,
   "cookedWeight": 418.5,
   "totals": {
    "kcal": 864.1,
    "fat": 32.2,
    "sat": 13.9,
    "carb": 108.3,
    "sugar": 6.1,
    "fiber": 6.3,
    "protein": 38.9,
    "salt": 4.7
   },
   "per100": {
    "kcal": 206.48,
    "fat": 7.7,
    "sat": 3.32,
    "carb": 25.88,
    "sugar": 1.46,
    "fiber": 1.51,
    "protein": 9.29,
    "salt": 1.11
   },
   "kcalSocial": {
    "giuseppe": 955,
    "cena": null
   }
  },
  {
   "name": "Pizza Vegetariana",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Verdure grigliate miste",
     "grams": 120.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 545.0,
   "cookedWeight": 482.5,
   "totals": {
    "kcal": 921.0,
    "fat": 36.9,
    "sat": 14.6,
    "carb": 113.2,
    "sugar": 11.0,
    "fiber": 7.3,
    "protein": 37.5,
    "salt": 4.6
   },
   "per100": {
    "kcal": 190.87,
    "fat": 7.64,
    "sat": 3.03,
    "carb": 23.47,
    "sugar": 2.28,
    "fiber": 1.51,
    "protein": 7.78,
    "salt": 0.94
   },
   "kcalSocial": {
    "giuseppe": 960,
    "cena": 780
   }
  },
  {
   "name": "Pizza Al tonno",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Tonno sott'olio sgocciolato",
     "grams": 70.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 495.0,
   "cookedWeight": 429.0,
   "totals": {
    "kcal": 973.7,
    "fat": 38.7,
    "sat": 15.1,
    "carb": 107.5,
    "sugar": 5.3,
    "fiber": 4.3,
    "protein": 53.4,
    "salt": 5.1
   },
   "per100": {
    "kcal": 226.98,
    "fat": 9.03,
    "sat": 3.53,
    "carb": 25.06,
    "sugar": 1.24,
    "fiber": 1.0,
    "protein": 12.45,
    "salt": 1.19
   },
   "kcalSocial": {
    "giuseppe": 982,
    "cena": null
   }
  },
  {
   "name": "Pizza Tonno e cipolla",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Tonno sott'olio sgocciolato",
     "grams": 60.0
    },
    {
     "name": "Cipolla",
     "grams": 40.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 525.0,
   "cookedWeight": 447.5,
   "totals": {
    "kcal": 965.7,
    "fat": 37.8,
    "sat": 14.9,
    "carb": 109.8,
    "sugar": 7.6,
    "fiber": 4.7,
    "protein": 51.3,
    "salt": 5.0
   },
   "per100": {
    "kcal": 215.8,
    "fat": 8.44,
    "sat": 3.34,
    "carb": 24.54,
    "sugar": 1.69,
    "fiber": 1.05,
    "protein": 11.46,
    "salt": 1.13
   },
   "kcalSocial": {
    "giuseppe": null,
    "cena": 850
   }
  },
  {
   "name": "Pizza Wurstel",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Wurstel",
     "grams": 80.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 505.0,
   "cookedWeight": 422.5,
   "totals": {
    "kcal": 1046.5,
    "fat": 49.4,
    "sat": 19.2,
    "carb": 107.8,
    "sugar": 5.3,
    "fiber": 4.3,
    "protein": 47.4,
    "salt": 6.4
   },
   "per100": {
    "kcal": 247.7,
    "fat": 11.7,
    "sat": 4.54,
    "carb": 25.51,
    "sugar": 1.25,
    "fiber": 1.02,
    "protein": 11.23,
    "salt": 1.51
   },
   "kcalSocial": {
    "giuseppe": 1006,
    "cena": null
   }
  },
  {
   "name": "Pizza Caprese",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 120.0
    },
    {
     "name": "Pomodorini freschi",
     "grams": 100.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 475.0,
   "cookedWeight": 407.0,
   "totals": {
    "kcal": 894.2,
    "fat": 35.6,
    "sat": 16.2,
    "carb": 108.4,
    "sugar": 6.1,
    "fiber": 4.2,
    "protein": 39.8,
    "salt": 4.6
   },
   "per100": {
    "kcal": 219.71,
    "fat": 8.75,
    "sat": 3.98,
    "carb": 26.63,
    "sugar": 1.51,
    "fiber": 1.04,
    "protein": 9.78,
    "salt": 1.14
   },
   "kcalSocial": {
    "giuseppe": 1030,
    "cena": null
   }
  },
  {
   "name": "Pizza Frutti di mare",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Frutti di mare misti",
     "grams": 120.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 445.0,
   "cookedWeight": 373.5,
   "totals": {
    "kcal": 673.1,
    "fat": 14.4,
    "sat": 2.6,
    "carb": 110.0,
    "sugar": 5.0,
    "fiber": 4.3,
    "protein": 30.7,
    "salt": 5.1
   },
   "per100": {
    "kcal": 180.22,
    "fat": 3.86,
    "sat": 0.69,
    "carb": 29.45,
    "sugar": 1.33,
    "fiber": 1.15,
    "protein": 8.22,
    "salt": 1.37
   },
   "kcalSocial": {
    "giuseppe": 1090,
    "cena": null
   }
  },
  {
   "name": "Pizza Bresaola",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Bresaola",
     "grams": 50.0
    },
    {
     "name": "Rucola",
     "grams": 20.0
    },
    {
     "name": "Parmigiano Reggiano",
     "grams": 15.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 510.0,
   "cookedWeight": 446.8,
   "totals": {
    "kcal": 980.9,
    "fat": 37.2,
    "sat": 16.9,
    "carb": 108.5,
    "sugar": 6.1,
    "fiber": 4.5,
    "protein": 57.7,
    "salt": 6.8
   },
   "per100": {
    "kcal": 219.56,
    "fat": 8.32,
    "sat": 3.78,
    "carb": 24.29,
    "sugar": 1.36,
    "fiber": 1.0,
    "protein": 12.91,
    "salt": 1.52
   },
   "kcalSocial": {
    "giuseppe": 1090,
    "cena": null
   }
  },
  {
   "name": "Pizza Pugliese",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Cipolla",
     "grams": 40.0
    },
    {
     "name": "Olive nere in salamoia",
     "grams": 20.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 485.0,
   "cookedWeight": 410.5,
   "totals": {
    "kcal": 875.5,
    "fat": 34.2,
    "sat": 14.2,
    "carb": 110.0,
    "sugar": 7.7,
    "fiber": 5.3,
    "protein": 36.3,
    "salt": 5.2
   },
   "per100": {
    "kcal": 213.28,
    "fat": 8.33,
    "sat": 3.45,
    "carb": 26.8,
    "sugar": 1.87,
    "fiber": 1.29,
    "protein": 8.85,
    "salt": 1.26
   },
   "kcalSocial": {
    "giuseppe": 1120,
    "cena": null
   }
  },
  {
   "name": "Pizza Tirolese",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Speck",
     "grams": 50.0
    },
    {
     "name": "Funghi champignon",
     "grams": 50.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 525.0,
   "cookedWeight": 435.0,
   "totals": {
    "kcal": 1000.8,
    "fat": 41.3,
    "sat": 16.8,
    "carb": 108.5,
    "sugar": 5.7,
    "fiber": 5.5,
    "protein": 53.0,
    "salt": 6.6
   },
   "per100": {
    "kcal": 230.07,
    "fat": 9.5,
    "sat": 3.86,
    "carb": 24.95,
    "sugar": 1.31,
    "fiber": 1.25,
    "protein": 12.17,
    "salt": 1.52
   },
   "kcalSocial": {
    "giuseppe": 1160,
    "cena": null
   }
  },
  {
   "name": "Pizza Parmigiana",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Melanzane fritte",
     "grams": 100.0
    },
    {
     "name": "Parmigiano Reggiano",
     "grams": 15.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 540.0,
   "cookedWeight": 466.8,
   "totals": {
    "kcal": 1009.5,
    "fat": 46.5,
    "sat": 18.1,
    "carb": 109.9,
    "sugar": 7.6,
    "fiber": 6.6,
    "protein": 41.5,
    "salt": 4.8
   },
   "per100": {
    "kcal": 216.28,
    "fat": 9.96,
    "sat": 3.88,
    "carb": 23.54,
    "sugar": 1.64,
    "fiber": 1.42,
    "protein": 8.9,
    "salt": 1.03
   },
   "kcalSocial": {
    "giuseppe": 1170,
    "cena": null
   }
  },
  {
   "name": "Pizza Ricotta e spinaci",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 50.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 70.0
    },
    {
     "name": "Ricotta vaccina",
     "grams": 70.0
    },
    {
     "name": "Spinaci",
     "grams": 80.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 525.0,
   "cookedWeight": 441.0,
   "totals": {
    "kcal": 889.4,
    "fat": 34.0,
    "sat": 15.2,
    "carb": 111.5,
    "sugar": 7.3,
    "fiber": 5.5,
    "protein": 38.8,
    "salt": 4.7
   },
   "per100": {
    "kcal": 201.68,
    "fat": 7.7,
    "sat": 3.45,
    "carb": 25.28,
    "sugar": 1.65,
    "fiber": 1.25,
    "protein": 8.79,
    "salt": 1.07
   },
   "kcalSocial": {
    "giuseppe": 1180,
    "cena": null
   }
  },
  {
   "name": "Pizza Diavola",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Salame piccante",
     "grams": 60.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 485.0,
   "cookedWeight": 407.5,
   "totals": {
    "kcal": 1066.1,
    "fat": 49.5,
    "sat": 19.6,
    "carb": 107.6,
    "sugar": 5.3,
    "fiber": 4.3,
    "protein": 52.2,
    "salt": 7.0
   },
   "per100": {
    "kcal": 261.63,
    "fat": 12.14,
    "sat": 4.81,
    "carb": 26.42,
    "sugar": 1.3,
    "fiber": 1.06,
    "protein": 12.81,
    "salt": 1.72
   },
   "kcalSocial": {
    "giuseppe": 1230,
    "cena": 880
   }
  },
  {
   "name": "Pizza Deliziosa",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Prosciutto cotto",
     "grams": 50.0
    },
    {
     "name": "Funghi champignon",
     "grams": 50.0
    },
    {
     "name": "Carciofini sott'olio",
     "grams": 40.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 565.0,
   "cookedWeight": 478.5,
   "totals": {
    "kcal": 960.3,
    "fat": 38.6,
    "sat": 15.7,
    "carb": 109.9,
    "sugar": 6.0,
    "fiber": 6.6,
    "protein": 46.3,
    "salt": 6.0
   },
   "per100": {
    "kcal": 200.69,
    "fat": 8.06,
    "sat": 3.29,
    "carb": 22.96,
    "sugar": 1.26,
    "fiber": 1.37,
    "protein": 9.68,
    "salt": 1.26
   },
   "kcalSocial": {
    "giuseppe": 1237,
    "cena": null
   }
  },
  {
   "name": "Pizza Contadina",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Salsiccia fresca di maiale",
     "grams": 60.0
    },
    {
     "name": "Funghi champignon",
     "grams": 50.0
    },
    {
     "name": "Verdure grigliate miste",
     "grams": 50.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 585.0,
   "cookedWeight": 492.5,
   "totals": {
    "kcal": 1067.7,
    "fat": 50.0,
    "sat": 19.8,
    "carb": 110.7,
    "sugar": 8.4,
    "fiber": 6.7,
    "protein": 47.6,
    "salt": 6.2
   },
   "per100": {
    "kcal": 216.8,
    "fat": 10.14,
    "sat": 4.01,
    "carb": 22.47,
    "sugar": 1.71,
    "fiber": 1.36,
    "protein": 9.66,
    "salt": 1.26
   },
   "kcalSocial": {
    "giuseppe": 1250,
    "cena": null
   }
  },
  {
   "name": "Pizza Capricciosa",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Prosciutto cotto",
     "grams": 40.0
    },
    {
     "name": "Funghi champignon",
     "grams": 40.0
    },
    {
     "name": "Carciofini sott'olio",
     "grams": 40.0
    },
    {
     "name": "Olive nere in salamoia",
     "grams": 15.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 560.0,
   "cookedWeight": 477.5,
   "totals": {
    "kcal": 962.9,
    "fat": 39.7,
    "sat": 15.7,
    "carb": 109.8,
    "sugar": 6.0,
    "fiber": 6.8,
    "protein": 44.5,
    "salt": 6.3
   },
   "per100": {
    "kcal": 201.65,
    "fat": 8.3,
    "sat": 3.29,
    "carb": 22.99,
    "sugar": 1.26,
    "fiber": 1.42,
    "protein": 9.32,
    "salt": 1.32
   },
   "kcalSocial": {
    "giuseppe": 1286,
    "cena": 860
   }
  },
  {
   "name": "Pizza Salsiccia",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Salsiccia fresca di maiale",
     "grams": 100.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 525.0,
   "cookedWeight": 437.5,
   "totals": {
    "kcal": 1143.3,
    "fat": 58.4,
    "sat": 23.2,
    "carb": 108.1,
    "sugar": 5.9,
    "fiber": 4.3,
    "protein": 51.2,
    "salt": 7.3
   },
   "per100": {
    "kcal": 261.33,
    "fat": 13.34,
    "sat": 5.3,
    "carb": 24.71,
    "sugar": 1.35,
    "fiber": 0.98,
    "protein": 11.69,
    "salt": 1.67
   },
   "kcalSocial": {
    "giuseppe": 1290,
    "cena": null
   }
  },
  {
   "name": "Pizza Panna e crudo",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Panna da cucina",
     "grams": 40.0
    },
    {
     "name": "Prosciutto crudo",
     "grams": 50.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 445.0,
   "cookedWeight": 392.0,
   "totals": {
    "kcal": 1052.3,
    "fat": 49.9,
    "sat": 22.1,
    "carb": 107.2,
    "sugar": 4.8,
    "fiber": 3.2,
    "protein": 48.9,
    "salt": 6.8
   },
   "per100": {
    "kcal": 268.45,
    "fat": 12.72,
    "sat": 5.64,
    "carb": 27.34,
    "sugar": 1.22,
    "fiber": 0.83,
    "protein": 12.47,
    "salt": 1.73
   },
   "kcalSocial": {
    "giuseppe": 1390,
    "cena": null
   }
  },
  {
   "name": "Pizza Patatine",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Patatine fritte",
     "grams": 100.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 525.0,
   "cookedWeight": 452.5,
   "totals": {
    "kcal": 1129.3,
    "fat": 45.7,
    "sat": 16.3,
    "carb": 147.5,
    "sugar": 5.6,
    "fiber": 8.1,
    "protein": 39.3,
    "salt": 5.0
   },
   "per100": {
    "kcal": 249.57,
    "fat": 10.09,
    "sat": 3.6,
    "carb": 32.6,
    "sugar": 1.24,
    "fiber": 1.79,
    "protein": 8.68,
    "salt": 1.11
   },
   "kcalSocial": {
    "giuseppe": 1392,
    "cena": null
   }
  },
  {
   "name": "Pizza Quattro formaggi",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 60.0
    },
    {
     "name": "Gorgonzola",
     "grams": 40.0
    },
    {
     "name": "Parmigiano Reggiano",
     "grams": 25.0
    },
    {
     "name": "Fontina",
     "grams": 40.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 420.0,
   "cookedWeight": 367.8,
   "totals": {
    "kcal": 1096.7,
    "fat": 53.5,
    "sat": 27.3,
    "carb": 105.9,
    "sugar": 3.6,
    "fiber": 3.2,
    "protein": 52.9,
    "salt": 6.0
   },
   "per100": {
    "kcal": 298.21,
    "fat": 14.56,
    "sat": 7.44,
    "carb": 28.79,
    "sugar": 0.99,
    "fiber": 0.88,
    "protein": 14.39,
    "salt": 1.63
   },
   "kcalSocial": {
    "giuseppe": 1405,
    "cena": 960
   }
  },
  {
   "name": "Pizza Carbonara",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Uovo di gallina",
     "grams": 50.0
    },
    {
     "name": "Pancetta",
     "grams": 50.0
    },
    {
     "name": "Parmigiano Reggiano",
     "grams": 15.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 470.0,
   "cookedWeight": 404.2,
   "totals": {
    "kcal": 1116.7,
    "fat": 54.4,
    "sat": 23.3,
    "carb": 105.4,
    "sugar": 3.2,
    "fiber": 3.2,
    "protein": 56.4,
    "salt": 6.2
   },
   "per100": {
    "kcal": 276.23,
    "fat": 13.45,
    "sat": 5.77,
    "carb": 26.08,
    "sugar": 0.79,
    "fiber": 0.8,
    "protein": 13.94,
    "salt": 1.53
   },
   "kcalSocial": {
    "giuseppe": 1560,
    "cena": null
   }
  },
  {
   "name": "Pizza Principessa",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Prosciutto cotto",
     "grams": 50.0
    },
    {
     "name": "Panna da cucina",
     "grams": 30.0
    },
    {
     "name": "Funghi champignon",
     "grams": 40.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 545.0,
   "cookedWeight": 459.5,
   "totals": {
    "kcal": 987.8,
    "fat": 42.4,
    "sat": 19.4,
    "carb": 109.9,
    "sugar": 6.8,
    "fiber": 5.2,
    "protein": 45.9,
    "salt": 5.6
   },
   "per100": {
    "kcal": 214.98,
    "fat": 9.24,
    "sat": 4.22,
    "carb": 23.92,
    "sugar": 1.48,
    "fiber": 1.14,
    "protein": 9.99,
    "salt": 1.23
   },
   "kcalSocial": {
    "giuseppe": null,
    "cena": 890
   }
  },
  {
   "name": "Pizza Prosciutto e funghi",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Prosciutto cotto",
     "grams": 60.0
    },
    {
     "name": "Funghi champignon",
     "grams": 60.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 545.0,
   "cookedWeight": 458.5,
   "totals": {
    "kcal": 936.5,
    "fat": 36.3,
    "sat": 15.5,
    "carb": 109.0,
    "sugar": 5.8,
    "fiber": 5.7,
    "protein": 47.4,
    "salt": 5.8
   },
   "per100": {
    "kcal": 204.26,
    "fat": 7.93,
    "sat": 3.39,
    "carb": 23.78,
    "sugar": 1.26,
    "fiber": 1.24,
    "protein": 10.34,
    "salt": 1.27
   },
   "kcalSocial": {
    "giuseppe": null,
    "cena": 820
   }
  },
  {
   "name": "Pizza Quattro stagioni",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Prosciutto cotto",
     "grams": 30.0
    },
    {
     "name": "Funghi champignon",
     "grams": 30.0
    },
    {
     "name": "Carciofini sott'olio",
     "grams": 30.0
    },
    {
     "name": "Olive nere in salamoia",
     "grams": 15.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 530.0,
   "cookedWeight": 452.5,
   "totals": {
    "kcal": 936.7,
    "fat": 38.1,
    "sat": 15.3,
    "carb": 109.2,
    "sugar": 5.9,
    "fiber": 6.3,
    "protein": 42.3,
    "salt": 6.0
   },
   "per100": {
    "kcal": 207.0,
    "fat": 8.43,
    "sat": 3.38,
    "carb": 24.14,
    "sugar": 1.29,
    "fiber": 1.39,
    "protein": 9.35,
    "salt": 1.32
   },
   "kcalSocial": {
    "giuseppe": null,
    "cena": 840
   }
  },
  {
   "name": "Pizza Americana",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Wurstel",
     "grams": 70.0
    },
    {
     "name": "Patatine fritte",
     "grams": 80.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 575.0,
   "cookedWeight": 487.0,
   "totals": {
    "kcal": 1252.6,
    "fat": 58.4,
    "sat": 20.5,
    "carb": 139.7,
    "sugar": 5.5,
    "fiber": 7.3,
    "protein": 48.8,
    "salt": 6.5
   },
   "per100": {
    "kcal": 257.21,
    "fat": 11.99,
    "sat": 4.21,
    "carb": 28.69,
    "sugar": 1.14,
    "fiber": 1.51,
    "protein": 10.02,
    "salt": 1.34
   },
   "kcalSocial": {
    "giuseppe": null,
    "cena": 930
   }
  },
  {
   "name": "Pizza Crudaiola",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 70.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Pomodorini freschi",
     "grams": 60.0
    },
    {
     "name": "Rucola",
     "grams": 20.0
    },
    {
     "name": "Parmigiano Reggiano",
     "grams": 20.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 525.0,
   "cookedWeight": 449.5,
   "totals": {
    "kcal": 936.1,
    "fat": 37.8,
    "sat": 17.5,
    "carb": 110.0,
    "sugar": 7.8,
    "fiber": 5.1,
    "protein": 43.5,
    "salt": 4.9
   },
   "per100": {
    "kcal": 208.26,
    "fat": 8.4,
    "sat": 3.9,
    "carb": 24.47,
    "sugar": 1.73,
    "fiber": 1.13,
    "protein": 9.67,
    "salt": 1.08
   },
   "kcalSocial": {
    "giuseppe": null,
    "cena": 780
   }
  },
  {
   "name": "Pizza Boscaiola",
   "ingredients": [
    {
     "name": "Impasto pizza crudo",
     "grams": 250.0
    },
    {
     "name": "Passata di pomodoro",
     "grams": 50.0
    },
    {
     "name": "Mozzarella di vacca",
     "grams": 100.0
    },
    {
     "name": "Funghi porcini",
     "grams": 60.0
    },
    {
     "name": "Salsiccia fresca di maiale",
     "grams": 50.0
    },
    {
     "name": "Olio extra vergine d'oliva",
     "grams": 5.0
    }
   ],
   "rawWeight": 515.0,
   "cookedWeight": 427.0,
   "totals": {
    "kcal": 1005.7,
    "fat": 45.4,
    "sat": 18.6,
    "carb": 107.8,
    "sugar": 5.6,
    "fiber": 5.5,
    "protein": 45.5,
    "salt": 6.0
   },
   "per100": {
    "kcal": 235.53,
    "fat": 10.63,
    "sat": 4.35,
    "carb": 25.25,
    "sugar": 1.31,
    "fiber": 1.29,
    "protein": 10.67,
    "salt": 1.4
   },
   "kcalSocial": {
    "giuseppe": null,
    "cena": 890
   }
  }
 ]
}
```
