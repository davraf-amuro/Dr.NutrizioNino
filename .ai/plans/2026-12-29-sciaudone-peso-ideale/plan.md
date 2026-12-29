# Piano: scheda Sciaudone calcolata sul peso ideale
Data: 2026-12-29
Stato: COMPLETATO
Branch: plan/sciaudone-peso-ideale (da plan/obiettivi-macro-profilo c9489da, scelta utente)
Agenti paralleli: 1 (piccolo, in serie)

## Obiettivo
Calcolare tutte le voci della scheda Sciaudone sul peso ideale della Misurazione, con peso ideale e altezza obbligatori per generarla e un avviso non bloccante se le kcal scendono sotto 1200.

## Decisioni (utente, 2026-12-29; parere del Coach in conversazione)
- **D1 Peso di calcolo**: peso ideale puro per kcal (×22), proteine (×2), grassi (×0,66), e quindi per fibre e carboidrati (formula 990 e quota residua). È una modifica esplicita del brief `briefs/20260816-02.md` (che usava il peso attuale per kcal e grassi). Il brief non si modifica: la decisione vive qui e nel codice.
- **D2 Requisiti**: la scheda si genera solo con **peso ideale e altezza** presenti. Il peso attuale non serve più (resta salvato se c'è). Senza i due dati la misurazione si salva comunque, ma senza scheda: il form lo dice prima di salvare.
- **D3 Avviso**: `KcalBelowMinimum` se kcal < 1200 (non bloccante, testo neutro). Gli avvisi sui grassi restano: con il peso ideale la quota è sempre 27% e 0,66 g/kg, quindi di fatto non scattano più.
- **D4 Storico**: le schede nuove hanno `FormulaVersion = 3`; quelle esistenti restano come sono (v1/v2, sul peso attuale). I rapporti g/kg delle schede v3 sono riferiti al peso ideale; per v1/v2 restano sul peso attuale.
- Rischio segnalato dal Coach e accettato dall'utente: chi è molto sopra il peso ideale ottiene un deficit marcato (95 kg attuale, 75 ideale → 1650 kcal invece di 2090).

## Scope
### File da modificare
- [x] `schema-migrations/2026-12-29_sciaudone-weight-nullable.sql` — nuovo: `SciaudoneCards.WeightKg` nullable
- [x] `src/Dr.NutrizioNino.Api/Infrastructure/Models/SciaudoneCard.cs` — `WeightKg` → `decimal?`, commenti
- [x] `src/Dr.NutrizioNino.Api/Infrastructure/Models/UserProfileEntry.cs` — commento del peso ideale (base di tutta la scheda)
- [x] `src/Dr.NutrizioNino.Api/Helpers/SciaudoneFormula.cs` — commenti «peso ideale», `KcalMinWarning = 1200`, `CurrentFormulaVersion = 3`
- [x] `src/Dr.NutrizioNino.Api/Services/SciaudoneCardService.cs` — requisiti (ideale + altezza), calcolo sul peso ideale, g/kg sul peso di calcolo per versione, avviso kcal
- [x] `src/Dr.NutrizioNino.Models/Dto/Auth/SciaudoneCardDto.cs` — `WeightKg` nullable, codice `KcalBelowMinimum`
- [x] `src/Dr.NutrizioNino.WebVue/src/Interfaces/userProfile/SciaudoneCardDto.ts` — allineamento
- [x] `src/Dr.NutrizioNino.WebVue/src/components/UserProfile/SciaudoneCardPanel.vue` — testo dell'avviso kcal, riga «calcolata su peso ideale», messaggio dei requisiti
- [x] `src/Dr.NutrizioNino.WebVue/src/views/UserProfileView.vue` — nel form Misurazione, avviso se peso ideale o altezza mancano («senza questi dati la scheda non si calcola»)
- [x] `src/Dr.NutrizioNino.Api/Endpoints/UserProfileEndpoints.cs` — descrizione OpenAPI con i requisiti nuovi (aggiunto dopo la verifica isolata)
- [x] `src/Dr.NutrizioNino.Api/Services/UserProfileService.cs` — commento con i requisiti nuovi (aggiunto dopo la verifica isolata)
- [x] `docs/endpoint-user-profile.md` — formule v3, requisiti, avviso kcal

### Perimetro negativo
- Non toccherò: `briefs/` (file dell'utente), le schede già salvate (nessun ricalcolo), l'obiettivo giornaliero già salvato, il diario, la validazione del POST della misurazione (resta tutto opzionale: la misurazione si salva anche senza scheda), `CarbGrams` con la costante 990 (cambia solo l'input, kcal sul peso ideale).

## Fasi

### Fase 1: Migration
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sessione — schema
- **Precondizione**: `SciaudoneCards.WeightKg numeric(5,2) NOT NULL` (verificato)
- **File**: `schema-migrations/2026-12-29_sciaudone-weight-nullable.sql`
- **Operazione**: CREATE + esecuzione con sqlcmd
- **Azione**: `ALTER COLUMN WeightKg NUMERIC(5,2) NULL`, idempotente (controllo `is_nullable` in `sys.columns`), con DOWN commentato
- **Tool ammessi**: sqlcmd
- **Verifica passo**: `IS_NULLABLE = YES`; seconda esecuzione senza errori
- **Su divergenza**: STOP

### Fase 2: Backend
- **Stato**: [x]
- **Dipende da**: 1
- **Modello**: sessione — formula nutrizionale
- **Precondizione**: Fase 1 [x]
- **File**: `SciaudoneCard.cs`, `UserProfileEntry.cs`, `SciaudoneFormula.cs`, `SciaudoneCardService.cs`, `SciaudoneCardDto.cs`
- **Operazione**: EDIT
- **Azione**:
  - `StageForEntry` genera la scheda solo con `IdealWeightKg` e `HeightCm` presenti; altrimenti log informativo con placeholder e null.
  - Kcal, proteine e grassi sul peso ideale; fibre e carboidrati dalle kcal; `FormulaVersion = 3`; `WeightKg` copiato se presente.
  - `ToDto`: g/kg sul peso ideale per v3 e sul peso attuale per v1/v2; avviso `KcalBelowMinimum` se kcal < `KcalMinWarning`.
- **Tool ammessi**: nessuno
- **Nota esecuzione**: `dotnet build` in Debug bloccato dal debug VS Code dell'utente (dll in uso): build e test eseguiti in Release (exit 0, 324/324).
- **Verifica passo**: build exit 0; caso 95/75 (altezza 175) → kcal 1650, P 150, F 49,5, carboidrati residui 151,1; caso 50 ideale → kcal 1100 con avviso; senza altezza → nessuna scheda
- **Su divergenza**: STOP

### Fase 3: Frontend
- **Stato**: [x]
- **Dipende da**: 2
- **Modello**: sessione
- **Precondizione**: Fase 2 [x]
- **File**: `SciaudoneCardDto.ts`, `SciaudoneCardPanel.vue`, `UserProfileView.vue`
- **Operazione**: EDIT
- **Azione**:
  - Tipo `weightKg: number | null` e codice di avviso nuovo.
  - Testo neutro dell'avviso kcal.
  - Riga dei metadati «calcolata sul peso ideale X kg» (peso attuale solo se presente).
  - Testo della scheda vuota: «servono peso ideale e altezza».
  - Nel form Misurazione: alert info visibile se peso ideale o altezza sono vuoti.
- **Tool ammessi**: nessuno
- **Verifica passo**: `npm run type-check` e `npm run lint` exit 0
- **Su divergenza**: STOP

### Fase 4: Riallinea il documento al codice
- **Stato**: [x]
- **Dipende da**: 2, 3
- **Modello**: sessione
- **Precondizione**: Fasi 2 e 3 [x]
- **File**: `docs/endpoint-user-profile.md`
- **Operazione**: EDIT
- **Azione**: formule v3 sul peso ideale, requisiti (ideale + altezza), `weightKg` nullable, avviso `KcalBelowMinimum`, footer secondo doc-versioning
- **Tool ammessi**: nessuno
- **Verifica passo**: ogni affermazione nuova ha riscontro in `SciaudoneCardService`/`SciaudoneFormula`
- **Su divergenza**: STOP

### Fase 5: Verifica
- **Stato**: [x]
- **Dipende da**: 1–4
- **Modello**: opus (`/dr-verify-plan`)
- **Precondizione**: Fasi 1–4 [x]
- **File**: —
- **Operazione**: comandi
- **Azione**: `dotnet build`, `dotnet test`, `dotnet format Dr.NutrizioNino.sln --verify-no-changes`, `npm run lint`, `npm run type-check`, controllo EOL, verifica isolata
- **Tool ammessi**: nessuno
- **Verifica passo**: exit 0 citati
- **Su divergenza**: STOP

## Esito della verifica isolata (dr-verify-plan, opus, 2026-12-29)
- Formule, requisiti, peso attuale facoltativo, avviso kcal e schede storiche confermati; aritmetica dei casi 75 e 50 corretta.
- Corretti dopo la verifica: flowchart del documento («Peso ideale e altezza presenti»), descrizione OpenAPI di `AddProfileEntry` e commento in `UserProfileService` (requisiti vecchi).
- Limite noto: nessun test automatico sulla scheda Sciaudone (gap preesistente, fuori da questo piano).

## Criteri di verifica finale
- [x] Scheda nuova: kcal = 22 × ideale, P = 2 × ideale, F = 0,66 × ideale, `FormulaVersion = 3`
- [x] Senza peso ideale o senza altezza: misurazione salvata, nessuna scheda, form che lo segnala prima del salvataggio
- [x] Scheda generata anche senza peso attuale (`WeightKg` null)
- [x] Avviso `KcalBelowMinimum` sotto 1200 kcal, testo neutro
- [x] Schede storiche invariate e lette correttamente (g/kg sul peso attuale)
- [x] Lint .NET e Vue exit 0, test verdi, EOL pulito
- [x] `docs/endpoint-user-profile.md` allineato
