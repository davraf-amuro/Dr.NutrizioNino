# Dr. NutrizioNino --- Specifica di restyling frontend

## Direzione grafica: Dark Nutrition --- Precision & Wellness

**Destinatario:** Claude Code\
**Tipo di intervento:** restyling completo del frontend\
**Priorità:** preservare integralmente funzionalità e logica applicativa
esistenti

------------------------------------------------------------------------

## 1. Obiettivo

Rinnovare l'interfaccia di **Dr. NutrizioNino** trasformandola da
pannello amministrativo scuro a un'applicazione moderna per il
monitoraggio e l'analisi nutrizionale.

La nuova esperienza deve comunicare:

-   **Precisione:** dati, valori nutrizionali e statistiche leggibili e
    affidabili.
-   **Benessere:** palette ispirata alla natura e al mondo alimentare.
-   **Tecnologia:** dashboard curate, grafici chiari e componenti
    coerenti.
-   **Usabilità:** percorsi semplici, gerarchia visiva evidente e
    interfaccia responsive.

Non realizzare una classica app fitness generica. Il prodotto deve
mantenere la propria identità di strumento di analisi nutrizionale, con
diario, alimenti, ricette, confronti e simulazioni.

## 2. Vincoli fondamentali

1.  Prima di modificare il codice, analizzare la struttura del progetto,
    lo stack frontend, le dipendenze, il sistema di routing e i
    componenti già presenti.
2.  **Non modificare database, API, contratti HTTP, logica di calcolo o
    regole di business**, salvo che sia strettamente indispensabile e
    concordato.
3.  Non rimuovere, rinominare o rendere irraggiungibile alcuna
    funzionalità esistente.
4.  Riutilizzare i dati reali già esposti dall'applicazione. Non
    introdurre dati fittizi nell'interfaccia di produzione.
5.  Se una schermata o un dato non è disponibile nel codice, non
    inventare comportamenti: documentare il limite e mantenere il
    comportamento esistente.
6.  Evitare di aggiungere librerie se le funzionalità possono essere
    realizzate con dipendenze già presenti.
7.  Procedere per fasi, verificando build e funzionamento dopo ogni fase
    significativa.
8.  Mantenere compatibilità con gli utenti e i flussi attuali.

Le schermate allegate alla conversazione originale rappresentano il
riferimento dello stato attuale: - Diario alimentare: tabella
giornaliera con calorie, macro, numero di voci e azione di apertura. -
Profilo/preferenze alimentari: misurazione, scheda nutrizionale
calcolata e obiettivo giornaliero.

## 3. Identità visiva

### 3.1 Palette

Usare un tema dark con una lieve componente verde, evitando il nero
assoluto.

  Token              Colore      Utilizzo
  ------------------ ----------- --------------------------------
  `--app-bg`         `#101713`   Sfondo principale
  `--surface`        `#19231E`   Sidebar e superfici secondarie
  `--card`           `#202C25`   Card e pannelli
  `--primary`        `#55D6A5`   Azioni principali e accenti
  `--primary-soft`   `#8BC9A8`   Accenti secondari
  `--border`         `#34443A`   Bordi e separatori
  `--text`           `#E7EEE9`   Testo principale
  `--text-muted`     `#9AA9A1`   Testo secondario
  `--carbs`          `#E9B44C`   Carboidrati
  `--protein`        `#55A9E8`   Proteine
  `--fat`            `#B88BE8`   Grassi
  `--energy`         `#55D6A5`   Calorie/energia

I colori dei macronutrienti devono essere sempre coerenti in tutte le
sezioni: diario, analisi, alimenti, ricette, confronti e simulazioni.

Non usare il verde per tutti i grafici: il verde identifica l'energia e
le azioni principali; carboidrati, proteine e grassi mantengono i
rispettivi colori.

Verificare il contrasto dei testi e degli elementi interattivi. Non
comunicare mai uno stato esclusivamente tramite il colore: aggiungere
etichette, icone o valori.

### 3.2 Tipografia

Preferenza: - Inter per testi, titoli e controlli. - In alternativa,
usare il font già presente nel progetto se coerente. - Valori numerici
con cifre tabulari (`font-variant-numeric: tabular-nums`).

Gerarchia indicativa: - Titolo pagina: 24--28 px. - Titolo card: 16--18
px. - Valori principali: 28--36 px. - Testo standard: 14--16 px. -
Etichette e metadati: 12--13 px, mantenendo un contrasto adeguato.

### 3.3 Spaziatura e forme

-   Basare le spaziature su multipli di 4 px.
-   Card: raggio indicativo 12 px.
-   Input e pulsanti: raggio 8 px.
-   Bordi sottili e discreti.
-   Ombre leggere, senza effetto "neon".
-   Transizioni sobrie di circa 150--200 ms.
-   Evitare gradienti vistosi, animazioni continue e decorazioni che
    distraggono dai dati.

## 4. Layout generale e navigazione

Introdurre un layout condiviso per tutte le pagine.

### Desktop

Preferire una sidebar verticale a sinistra, con: - Logo/nome
**Dr. NutrizioNino**. - Voci di navigazione con icona e testo. -
Evidenza chiara della sezione attiva. - Area utente nella parte
inferiore o superiore. - Possibilità di comprimere la sidebar, se
compatibile con l'architettura esistente.

Voci da preservare e organizzare:

1.  Dashboard
2.  Diario
3.  Analisi diario
4.  Alimenti
5.  Ricette
6.  Confronto ricette
7.  Simulazioni
8.  Configurazione
9.  Problemi
10. Utenti

La Dashboard è una nuova pagina di ingresso proposta. Se non esistono
ancora dati aggregati o funzionalità necessarie, realizzare la pagina
usando solo dati già disponibili e non inventare API.

### Tablet e smartphone

-   Sidebar comprimibile o menu compatto su tablet.
-   Navigazione mobile utilizzabile senza scroll orizzontale.
-   Tabelle convertite in card o viste compatte.
-   Filtri e azioni accessibili anche su schermi piccoli.
-   Grafici ridimensionabili e leggibili.

## 5. Dashboard

Creare una dashboard iniziale che offra una visione d'insieme, senza
duplicare tutte le funzioni del Diario.

Sezioni suggerite:

### Riepilogo giornaliero

-   Calorie consumate.
-   Obiettivo calorico.
-   Calorie residue, se il dato è calcolabile con le regole già
    presenti.
-   Indicatori dei tre macronutrienti.

### Andamento

-   Grafico calorie degli ultimi sette giorni, se i dati sono
    disponibili.
-   Media giornaliera.
-   Riepilogo delle giornate registrate.

### Stato e attività

-   Ultime giornate del diario.
-   Accesso rapido alle ricette.
-   Eventuali giornate incomplete o dati mancanti, solo se
    l'applicazione dispone già di questa informazione.

Non mostrare widget vuoti o numeri fittizi. Se non sono disponibili
dati, usare uno stato vuoto esplicativo con un'azione utile.

## 6. Diario alimentare

La schermata attuale contiene una tabella con giorno, kcal, macro, voci
e azioni. Conservare tutte queste informazioni, migliorandone la
gerarchia.

### Nuova organizzazione proposta

1.  Titolo pagina e azioni principali.
2.  Selettore dell'intervallo di date.
3.  Riepilogo della giornata selezionata.
4.  Elenco delle giornate registrate.

### Riepilogo della giornata

Mettere in evidenza: - Calorie assunte e obiettivo. - Barra di
avanzamento. - Carboidrati assunti/obiettivo. - Proteine
assunte/obiettivo. - Grassi assunti/obiettivo.

Ogni macro deve usare il proprio colore. Le barre devono indicare
chiaramente il rapporto tra valore assunto e obiettivo, senza nascondere
eventuali superamenti.

### Elenco giornate

Valutare card o righe espanse invece della tabella molto larga attuale.
Ogni giornata deve mostrare: - Data. - Kcal assunte e obiettivo. -
Percentuale o barra di avanzamento. - Valori dei tre macro. - Numero di
voci. - Azione per aprire la giornata.

Conservare ordinamento, filtri, intervallo date e tutte le azioni già
disponibili.

### Dettaglio giornata

Se già presente, rinnovare anche il dettaglio: - Pasti raggruppati per
tipologia. - Alimenti e quantità. - Totali per pasto e giornata. -
Azioni di inserimento, modifica ed eliminazione già previste.

Non introdurre nuove categorie di pasto se non sono supportate dal
modello dati.

## 7. Profilo e preferenze alimentari

La schermata attuale presenta tre aree: Misurazione, Scheda Sciaudone e
Obiettivo giornaliero. Conservare la logica e i campi, migliorando la
presentazione.

### 7.1 Misurazione

Raggruppare in una card: - Peso attuale. - Peso ideale/obiettivo. -
Altezza. - Sesso. - Livello di attività. - Azione "Salva misurazione".

I campi numerici devono avere unità di misura esplicite e controlli
coerenti. Evitare che i pulsanti +/- riducano lo spazio disponibile o
risultino poco accessibili.

### 7.2 Scheda nutrizionale calcolata

Presentare la scheda come riepilogo informativo distinto dai campi
modificabili.

Mostrare, se presenti: - Kcal. - Proteine. - Grassi. - Fibre. -
Carboidrati. - Parametri o coefficienti descrittivi già previsti. - Data
del calcolo. - Peso di riferimento usato nel calcolo.

L'azione per usare la scheda come obiettivo deve essere chiaramente
distinguibile.

Mantenere visibile l'avvertenza che si tratta di una stima generica e
che non sostituisce una consulenza nutrizionale.

### 7.3 Obiettivo giornaliero

Card dedicata con: - Kcal. - Carboidrati. - Proteine. - Grassi. - Azione
"Salva obiettivo".

Distinguere chiaramente i valori suggeriti dalla scheda da quelli
effettivamente impostati dall'utente.

## 8. Analisi diario

Rinnovare la pagina con una gerarchia basata sui dati.

Elementi da valorizzare, se già supportati: - Intervallo temporale
selezionato. - Calorie giornaliere. - Medie e totali. - Andamento dei
macronutrienti. - Confronto con gli obiettivi. - Grafici
settimanali/mensili.

Usare grafici semplici e leggibili. Ogni grafico deve avere titolo,
unità di misura, legenda e stato vuoto appropriato.

## 9. Alimenti

Rendere più efficace la consultazione del database alimentare.

Proposta: - Ricerca ben visibile. - Filtri per categorie, se
disponibili. - Elenco con nome alimento e principali valori
nutrizionali. - Dettaglio alimento in una pagina o pannello dedicato. -
Distinzione visiva tra elementi standard e personalizzati, se prevista
dai dati.

Non inserire fotografie casuali che possano essere scambiate per
immagini reali dell'alimento. Se non è disponibile un'immagine
attendibile, usare un'icona di categoria.

## 10. Ricette

Usare card più visuali, mantenendo la precisione dei dati.

Ogni card può mostrare: - Nome ricetta. - Immagine, solo se disponibile
e pertinente. - Kcal per porzione. - Carboidrati, proteine e grassi. -
Numero di ingredienti o porzioni, se già disponibile. - Azione per
aprire la ricetta.

Nel dettaglio: - Ingredienti e quantità. - Porzioni. - Valori
nutrizionali. - Azioni già esistenti per modifica e gestione.

## 11. Confronto ricette

La comparazione deve essere immediata.

-   Ricette affiancate.
-   Valori calorici in evidenza.
-   Confronto dei tre macronutrienti con colori coerenti.
-   Differenze assolute e percentuali solo se già calcolate
    correttamente.
-   Layout adattivo per più ricette o schermi piccoli.

Evitare grafici complessi se una tabella comparativa leggibile è più
efficace.

## 12. Simulazioni

Mantenere la simulazione come area operativa e non trasformarla in una
semplice dashboard.

-   Separare input e risultati.
-   Evidenziare i valori modificabili.
-   Rendere riconoscibili i risultati ricalcolati.
-   Usare indicatori macro coerenti.
-   Distinguere valori iniziali e simulati.
-   Conservare tutte le formule e le regole di calcolo esistenti.

## 13. Configurazione, Problemi e Utenti

Applicare lo stesso sistema grafico: - Form organizzati in sezioni. -
Etichette sempre visibili. - Messaggi di validazione vicino ai campi. -
Conferme esplicite per operazioni importanti. - Tabelle responsive. -
Badge per stati e tipologie. - Filtri e ricerca coerenti con il resto
dell'app.

Non cambiare permessi, ruoli o comportamenti amministrativi.

## 14. Componenti condivisi da realizzare

Creare o uniformare componenti riutilizzabili, in base allo stack già
presente:

-   `AppLayout` / layout principale.
-   `Sidebar` e navigazione responsive.
-   `PageHeader`.
-   `Card` e `StatCard`.
-   `MacroIndicator` / `MacroProgress`.
-   `CalorieSummary`.
-   `ProgressBar`.
-   `SectionHeader`.
-   `EmptyState`.
-   `LoadingState`.
-   `ErrorState`.
-   `FormField`.
-   `StatusBadge`.
-   `ResponsiveTable` o equivalente.
-   Componenti grafici condivisi.

Centralizzare colori, spaziature, raggi, tipografia e dimensioni in
variabili CSS, theme provider o sistema equivalente già adottato dal
progetto.

Non creare componenti astratti inutilmente complessi: la riusabilità
deve semplificare il codice.

## 15. Accessibilità e qualità

Verificare: - Contrasto dei testi. - Navigazione da tastiera. - Focus
visibile. - Etichette associate agli input. - Pulsanti con nomi
accessibili. - Tooltip o descrizioni per icone non ovvie. - Unità di
misura sempre esplicite. - Nessuna informazione comunicata solo tramite
colore. - Layout senza overflow orizzontale non intenzionale. - Stati di
caricamento, errore e assenza dati.

## 16. Piano di implementazione

Procedere con queste fasi.

### Fase 0 --- Analisi

-   Ispezionare repository e struttura.
-   Identificare framework, librerie UI, routing e componenti.
-   Mappare le pagine e le funzionalità attuali.
-   Individuare i dati disponibili per ogni schermata.
-   Proporre un piano aderente al codice esistente prima di modifiche
    invasive.

### Fase 1 --- Design system e layout

-   Definire token grafici.
-   Uniformare tipografia e spaziature.
-   Realizzare layout e navigazione responsive.
-   Creare i componenti condivisi.

### Fase 2 --- Dashboard e Diario

-   Implementare la nuova Dashboard con dati reali disponibili.
-   Rinnovare Diario e dettaglio giornata.
-   Verificare tutte le azioni esistenti.

### Fase 3 --- Profilo e preferenze

-   Rinnovare misurazione, scheda nutrizionale e obiettivi.
-   Verificare salvataggi e calcoli senza modificarli.

### Fase 4 --- Alimenti e Ricette

-   Rinnovare ricerca, liste, dettagli e card.
-   Preservare filtri e operazioni esistenti.

### Fase 5 --- Analisi, Confronti e Simulazioni

-   Uniformare grafici e viste comparative.
-   Preservare formule e risultati.

### Fase 6 --- Amministrazione e rifiniture

-   Rinnovare Configurazione, Problemi e Utenti.
-   Verificare responsive, accessibilità e stati UI.

## 17. Criteri di accettazione

Il lavoro è completato quando:

-   Tutte le sezioni esistenti sono raggiungibili.
-   Nessuna funzionalità precedente è stata persa.
-   I dati visualizzati provengono dalle fonti reali dell'applicazione.
-   Il tema dark è coerente in tutte le pagine.
-   I colori dei macronutrienti sono uniformi.
-   Form, tabelle, card e pulsanti hanno uno stile comune.
-   Le pagine sono utilizzabili su desktop, tablet e smartphone.
-   Non ci sono errori di build o errori runtime introdotti dal
    restyling.
-   Le operazioni di salvataggio, modifica, eliminazione e navigazione
    continuano a funzionare.
-   Le formule nutrizionali non sono state modificate.

## 18. Istruzioni operative per Claude Code

Prima di iniziare: 1. Leggi la struttura del progetto e le istruzioni
già presenti (`CLAUDE.md`, README e documentazione). 2. Individua tutte
le schermate e i componenti esistenti. 3. Riporta una breve mappa dello
stack e delle pagine. 4. Evidenzia eventuali rischi o dipendenze prima
di intervenire.

Durante il lavoro: - Procedi per fasi e mantieni modifiche
circoscritte. - Non riscrivere l'applicazione da zero. - Non sostituire
dati reali con mock data. - Non modificare la logica nutrizionale. -
Riutilizza componenti e dipendenze presenti. - Esegui i test e la build
disponibili dopo ogni fase.

Alla fine: - Elenca i file principali modificati. - Riassumi le scelte
grafiche implementate. - Indica le funzionalità verificate. - Segnala
chiaramente ciò che non è stato completato o che richiede decisioni.

**Priorità assoluta: migliorare sensibilmente la qualità visiva e
l'usabilità senza compromettere il comportamento attuale di
Dr. NutrizioNino.**
