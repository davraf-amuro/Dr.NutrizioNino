# Piano: Restyling frontend "Dark Nutrition"
Brief: [Restyling_Specifica_Claude_Code.md](../../../briefs/Restyling_Specifica_Claude_Code.md)
Data: 2026-12-29
Stato: COMPLETATO
Branch: restiling (scelta utente)
Agenti paralleli: 3

## Obiettivo
Nuova veste grafica del frontend secondo il brief, senza cambiare API, calcoli, permessi o funzioni.

## Stato attuale
- Vue 3.5, Vue Router, Naive UI, Chart.js. Nessun Tailwind, nessuna libreria di icone. `type-check` ed ESLint puliti.
- Menu orizzontale in `App.vue`, 17 route, pagina iniziale `/foods`, tema chiaro/scuro/sistema salvato per utente.
- Colori sparsi in 9 file, palette dei grafici duplicata; le barre dei macro usano tutte il colore primario.

## Decisioni
1. **Tema**: palette del brief nel tema scuro. Il tema chiaro resta (funzione esistente), con una variante coerente.
2. **Token**: valori del brief, nomi del contratto `design-tokens.instructions.md` (`--app-bg` → `--c-bg`, `--card` → `--c-surface`, `--primary` → `--c-federal`; macro `--c-nutri-*`). Naive UI e Chart.js leggono i valori da `tokens.css`, unica fonte.
3. **Bordi dei controlli**: `#34443A` non raggiunge 3:1 sulle card. Resta per i separatori; input e select hanno un token più chiaro.
4. **Navigazione**: sidebar comprimibile su desktop e tablet, menu a cassetto su smartphone.
5. **Dashboard**: `/dashboard`, nuova pagina iniziale al posto di `/foods`. Solo dati di `GET diary/days`.
6. **Tabelle**: `ResponsiveTable` usa le stesse colonne e azioni, e sotto 768 px le mostra come card.
7. **Dipendenze**: nessuna nuova. Icone SVG interne; Inter se presente sul dispositivo, altrimenti font di sistema.

## Limiti dei dati (nessuna API nuova)
- Le liste di alimenti e ricette espongono solo kcal e quantità: niente macro, porzioni o numero di ingredienti sulle card. I macro restano nel dettaglio.
- Nessuna immagine disponibile per alimenti e ricette: icona di categoria.

## Scope
Percorsi relativi a `src/Dr.NutrizioNino.WebVue/`.
### File da creare
- [x] `src/assets/styles/tokens.css`, `src/assets/styles/main.css`
- [x] `src/core/theme/` — lettura token, override Naive UI, colori dei grafici
- [x] `src/components/shared/` — AppIcon, PageHeader, StatCard, ProgressBar, SectionHeader, EmptyState, LoadingState, ErrorState, OwnerMark, ResponsiveTable
- [x] `src/components/layout/` (AppLayout, AppNavigation: sostituiscono l'AppSidebar prevista in `shared/`), `src/core/composables/useMediaQuery.ts`, `src/components/Diary/DaySummaryCard.vue`, `src/components/Diary/dayMacros.ts`, `src/components/Foods/NutrientName.vue`
- [x] `src/views/DashboardView.vue`, `src/components/Dashboard/`, `src/modules/dashboard/composables/useDashboard.ts`
### File da modificare
- [x] `index.html`, `src/main.ts`, `src/App.vue`, `src/router/index.ts`, `src/modules/auth/composables/useTheme.ts`
- [x] `src/views/*.vue`; componenti di dominio in `src/components/` (solo template, stile e resa delle colonne)
- [x] `src/modules/diary/diaryAnalysis.ts` — solo le costanti colore e `BAND_VISIBLE_WIDTH_PERCENT`, rimasta senza usi
- [x] `docs/architecture-frontend-findings.md`
### File da eliminare
- [x] `src/assets/base.css`, `src/assets/main.css` — sostituiti da `src/assets/styles/`
- [x] `src/assets/layout.css` — mai importato (aggiunto allo Scope su decisione dell'utente)

### Perimetro negativo
- Non toccherò: backend, database, API, MCP, app Android, formule, permessi e ruoli, `package.json`, il brief.
- Non toccherò le modifiche già presenti: `.ai/dr-guidelines-packages.json`, `.ai/plans/2026-12-10-import-crea/`, il brief non tracciato, submodule `tools/dr-mcp-dbschema` (due file non tracciati).
- Nessun commit, push o deploy sul container senza richiesta.

## Fasi
Per tutte: su divergenza STOP e nota in questo file.

### Fase 1: Design system e layout
- **Stato**: [x]
- **Dipende da**: —
- **Azione**: token, tema Naive UI, componenti condivisi, sidebar, route `/dashboard`
- **Verifica passo**: contrasti misurati e annotati in `tokens.css`; tutte le voci di menu raggiungibili; type-check, lint e build a 0

### Fase 2: Dashboard e Diario
- **Stato**: [x]
- **Dipende da**: 1
- **Azione**: Dashboard, elenco giornate a card, riepilogo e dettaglio giornata, macro con colori propri
- **Verifica passo**: ordinamento, intervallo, nuova giornata, inserimento, modifica ed eliminazione presenti

### Fase 3: Profilo
- **Stato**: [x]
- **Dipende da**: 1 (parallela a 2 e 4)
- **Azione**: misurazione, scheda e obiettivo distinti; avvertenza visibile
- **Verifica passo**: stessi campi e stesse chiamate di prima

### Fase 4: Alimenti e Ricette
- **Stato**: [x]
- **Dipende da**: 1 (parallela a 2 e 3)
- **Azione**: filtri, elenco alimenti con kcal, ricette a card, dettagli e modali
- **Verifica passo**: filtri, paginazione, confronto, clona, modifica ed elimina presenti

### Fase 5: Analisi, Confronto e Simulazioni
- **Stato**: [x]
- **Dipende da**: 2
- **Azione**: grafici con titolo, unità, legenda e colori comuni; input e risultati separati
- **Verifica passo**: nessuna formula nel diff

### Fase 6: Amministrazione, Login e rifiniture
- **Stato**: [x]
- **Dipende da**: 1 (parallela a 5)
- **Azione**: anagrafiche, Problemi, Utenti, Login; focus visibile, etichette, movimento ridotto
- **Verifica passo**: guard e ruoli invariati

### Fase 7: Riallinea la documentazione al codice
- **Stato**: [x]
- **Dipende da**: 2, 3, 4, 5, 6
- **Azione**: aggiorna `docs/architecture-frontend-findings.md`

## Note di esecuzione
- Fasi 2, 4 e 3+6 eseguite da tre esecutori in parallelo su file disgiunti; fase 5 dall'orchestratore.
- `StatusBadge` non creato: i badge usano `NTag` con i colori del tema.
- Confronto HTTP: 26 percorsi di interazione eseguiti sulla versione originale e su quella nuova, a 1440 px; la nuova anche a 390 px.
- ⚠️ Divergenza (prima verifica isolata), corretta: colori dei pasti ripetuti dal sesto in poi; data sovrapposta ai pulsanti a 390 px; "seleziona tutti" assente su smartphone; raggi di Naive UI scritti a mano; tema di sistema senza `data-theme`.
- ⚠️ Divergenza (seconda verifica isolata), corretta: focus del menu invisibile, anello tagliato nelle simulazioni, etichette dei campi di testo e numerici non applicate all'input, conteggio assente su smartphone, gruppo "Configurazione" e pulsante "+" del diario non usabili da tastiera (questi ultimi due preesistenti), codice senza usi.
- Limiti noti: a barra compressa "Configurazione" si apre solo col mouse (da tastiera si espande prima la barra); alcuni menu a tendina e selettori di data o ora hanno l'etichetta sul contenitore e non sull'input.
- ⚠️ Divergenza, chiusa: `src/assets/layout.css` (preesistente, mai importato) conteneva 7 `solid black`. Eliminato su decisione dell'utente.
- Deviazioni accettate dal contratto dei token: `--c-caution` come testo dei tag (contrasto ≥ 5,1); `outline-offset` locale nelle righe sezione di diario e simulazioni e nel menu, altrimenti l'anello di focus viene tagliato. Pulsanti piccoli sotto 44 px: preesistenti.

## Criteri di verifica finale
- [x] type-check, lint e build con exit code 0
- [x] Nessun colore letterale fuori da `tokens.css` (escluse le icone e i componenti di esempio Vue inutilizzati)
- [x] Tutte le route esistenti raggiungibili, guard admin invariati
- [x] Nessuna modifica a file `*.api.ts`, formule o backend nel diff
- [x] Ogni pagina aperta in Chrome a 1440, 820 e 390 px, tema scuro e chiaro: nessun overflow orizzontale della pagina, nessun errore in console (API simulate solo nel test)
- [x] Salvataggio, modifica ed eliminazione inviano le stesse richieste HTTP di prima
- [x] Verifica isolata con `dr-verify-plan`
