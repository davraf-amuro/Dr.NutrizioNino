# Piano: Vision UI — residui del piano 2026-06-21
Data: 2026-12-01
Stato: COMPLETATO (2026-12-10)
Branch: master (scelta dell'utente, 2026-12-10)
Piano precedente: [2026-06-21-vision-ui-fixes](../2026-06-21-vision-ui-fixes/plan.md) (SUPERATO, residui qui)
Agenti paralleli: 2

## Obiettivo
Chiudere i residui ancora validi del piano vision-ui-fixes: lightbox al posto di "Apri immagine", caricamento immagine da file condiviso, aria-label su "Incolla", validator di `extract-nutrients`, confronto unità case-insensitive.

## Analisi dei residui (verificata sul codice il 2026-12-01)

| Residuo | Esito | Evidenza |
|---|---|---|
| Pulsante "Apri immagine" + `openImageInNewWindow` | aperto | `FoodDetail.vue:136-144`, `:435-437` (nessun altro riferimento in `WebVue/src`) |
| `<img>` senza lightbox | aperto | `FoodDetail.vue:162` (nessun `n-image` nel progetto) |
| `loadImageFromFile` condiviso | aperto | `FileReader` triplicato: `FoodDetail.vue:528`, `:544`, `:568` |
| aria-label su "Incolla" | aperto | `FoodDetail.vue:112-114` (label già "📋 Incolla", manca `aria-label`) |
| `ExtractNutrientsRequestValidator` | aperto | `FoodVisionMapping.cs:13` (record privato) e `:28-36` (guard manuali con `Results.BadRequest`) |
| Confronto unità case-insensitive | aperto (riga cambiata) | `VisionExtractionService.cs:185`: `matched.CanonicalUnit == r.Unit` (ordinal) |
| Usare `value`+`unit` originali, non `convertedValue` | da confermare | `FoodDetail.vue:458-472`; il backend converte ancora (`VisionExtractionService.cs:193`), i piani del 2026-07-14 hanno tolto solo i kJ |
| Fase 6 vecchio piano: `IValidator.cs` | fatto | `src/Dr.NutrizioNino.Api/Validators/IValidator.cs` |
| Fase 4 vecchio piano: input file, pulsante Carica, `onFileSelected` | fatto | `FoodDetail.vue:116-125`, `:560-581` |

## Scope
### File da modificare
- [x] `src/Dr.NutrizioNino.WebVue/src/components/Foods/FoodDetail.vue` — lightbox, rimozione "Apri immagine", `loadImageFromFile`, aria-label, (condizionata) uso di `value`/`unit`
- [x] `src/Dr.NutrizioNino.Api/Endpoints/FoodVisionMapping.cs` — usa DTO pubblico e `IValidator<ExtractNutrientsRequest>`, rimuove i guard manuali
- [x] `src/Dr.NutrizioNino.Api/Program.cs` — registra il validator (blocco "Validatori degli input esterni", riga ~169-176)
- [x] `src/Dr.NutrizioNino.Api/Services/VisionExtractionService.cs` — confronto unità case-insensitive (riga 185)

### File da creare
- [x] `src/Dr.NutrizioNino.Api/Models/ExtractNutrientsRequest.cs` — record pubblico (convenzione: i request body stanno in `Api/Models/`, come `ReportFoodIssueRequest` e `DiaryEntryRequest`)
- [x] `src/Dr.NutrizioNino.Api/Validators/ExtractNutrientsRequestValidator.cs` — pattern `IValidator<T>` del progetto (non FluentValidation)
- [x] `test/Dr.NutrizioNino.Api.IntegrationTest/ExtractNutrientsValidatorTest.cs` — test come `ReportFoodIssueValidatorTest.cs`

### Perimetro negativo
- Non toccherò: `UnitConversionService.cs`, schema DB, progetto `Dr.NutrizioNino.Models`, `IValidator.cs`, `.github/`, `package.json`, altri endpoint e componenti.
- Nessuna modifica fuori da `.ai/plans/` finché il piano resta `PROPOSTO`.

## Decisioni aperte
1. **Regole del validator** (`input-validation.instructions.md` chiede di non assumerle): confermare `Base64Image` e `ProviderKey` obbligatori non vuoti e `MediaType` senza regole (come nel vecchio piano). Aggiungere un tetto di lunghezza a `Base64Image`?
2. **Fase 7**: il FE deve smettere di usare `convertedValue`/`canonicalUnit`? Il backend converte ancora (es. mg→g). Se la risposta è no, la Fase 7 si elimina.
3. **Posizione del DTO**: `Api/Models/` (proposto, convenzione attuale) o `Models/Dto` (indicato dal vecchio piano).

Nota: eseguire questo piano **dopo la chiusura** del piano `2026-12-01-alimenti-foto-e-diario` (oggi IN CORSO); questo piano non lo blocca perché è PROPOSTO.

## Decisioni prese (2026-12-10)
1. Validator: `Base64Image` e `ProviderKey` obbligatori non vuoti, `MediaType` libero, `Base64Image` max 14.000.000 caratteri (~10 MB di immagine).
2. Fase 7 eliminata: la conversione all'unità canonica resta.
3. DTO in `Api/Models/`.

## Fasi (formato atomico)

### Fase 1: DTO pubblico ExtractNutrientsRequest
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sonnet — creazione di un record dato
- **Precondizione**: `src/Dr.NutrizioNino.Api/Models/ExtractNutrientsRequest.cs` non esiste; `FoodVisionMapping.cs:13` contiene il record privato
- **File**: `src/Dr.NutrizioNino.Api/Models/ExtractNutrientsRequest.cs`
- **Operazione**: CREATE
- **Azione**: crea `public sealed record ExtractNutrientsRequest(string Base64Image, string ProviderKey, string MediaType = "image/jpeg")` nel namespace `Dr.NutrizioNino.Api.Models`, con commento XML
- **Tool ammessi**: nessuno
- **Verifica passo**: il file esiste e il namespace coincide con quello di `ReportFoodIssueRequest`
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 1: <cosa>` in plan.md, non procedere

### Fase 2: Validator ExtractNutrientsRequestValidator
- **Stato**: [x]
- **Dipende da**: 1
- **Modello**: sessione — regole di validazione di un input esterno
- **Precondizione**: Fase 1 `[x]`; regole confermate dall'utente (Decisioni aperte, punto 1)
- **File**: `src/Dr.NutrizioNino.Api/Validators/ExtractNutrientsRequestValidator.cs`
- **Operazione**: CREATE
- **Azione**: classe `ExtractNutrientsRequestValidator : IValidator<ExtractNutrientsRequest>`; errori con chiavi `base64Image` e `providerKey` (camelCase, come `ReportFoodIssueRequestValidator`) se null, vuoti o whitespace; nessuna regola su `MediaType`; ritorna `ValidationResult.Success()` o `Failure(errors)`
- **Tool ammessi**: nessuno
- **Verifica passo**: `dotnet build` senza errori e struttura uguale a `ReportFoodIssueRequestValidator.cs`
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 2: <cosa>` in plan.md, non procedere

### Fase 3: Registrazione e uso nell'endpoint
- **Stato**: [x]
- **Dipende da**: 2
- **Modello**: sessione
- **Precondizione**: Fase 2 `[x]`
- **File**: `src/Dr.NutrizioNino.Api/Program.cs`, `src/Dr.NutrizioNino.Api/Endpoints/FoodVisionMapping.cs`
- **Operazione**: EDIT
- **Azione**: in `Program.cs` aggiungi `AddScoped<IValidator<ExtractNutrientsRequest>, ExtractNutrientsRequestValidator>()` accanto agli altri validatori; in `FoodVisionMapping.cs` rimuovi il record privato (riga 13), inietta `IValidator<ExtractNutrientsRequest> validator`, sostituisci i due guard manuali con `var validation = validator.Validate(request); if (!validation.IsValid) return Results.ValidationProblem(validation.Errors);` (stile di `DiaryEndpoints.cs:66-71`), aggiungi gli `using` di `Dr.NutrizioNino.Api.Models` e `Dr.NutrizioNino.Api.Validators`
- **Tool ammessi**: nessuno
- **Verifica passo**: nessun `Results.BadRequest` residuo in `FoodVisionMapping.cs`; `dotnet build` senza errori
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 3: <cosa>` in plan.md, non procedere

### Fase 4: Test del validator
- **Stato**: [x]
- **Dipende da**: 2
- **Modello**: sonnet — test su esempio esistente
- **Precondizione**: Fase 2 `[x]`
- **File**: `test/Dr.NutrizioNino.Api.IntegrationTest/ExtractNutrientsValidatorTest.cs`
- **Operazione**: CREATE
- **Azione**: test xUnit: richiesta valida → `IsValid`; `Base64Image` vuoto o whitespace → errore `base64Image`; `ProviderKey` vuoto → errore `providerKey`; `MediaType` di default non genera errori
- **Tool ammessi**: nessuno
- **Verifica passo**: `dotnet test test/Dr.NutrizioNino.Api.IntegrationTest --filter ExtractNutrientsValidatorTest` verde
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 4: <cosa>` in plan.md, non procedere

### Fase 5: Confronto unità case-insensitive
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sonnet — modifica di una riga data
- **Precondizione**: `VisionExtractionService.cs:185` contiene `matched.CanonicalUnit == r.Unit`
- **File**: `src/Dr.NutrizioNino.Api/Services/VisionExtractionService.cs`
- **Operazione**: EDIT
- **Azione**: sostituisci `matched.CanonicalUnit == r.Unit` con `string.Equals(matched.CanonicalUnit, r.Unit, StringComparison.OrdinalIgnoreCase)`
- **Tool ammessi**: nessuno
- **Verifica passo**: la riga 185 usa `string.Equals(..., OrdinalIgnoreCase)`; `dotnet build` senza errori
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 5: <cosa>` in plan.md, non procedere

### Fase 6: FE — lightbox, rimozione "Apri immagine", loadImageFromFile, aria-label
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sessione — stesso file, 4 interventi coordinati (serie obbligata: stesso file)
- **Precondizione**: `FoodDetail.vue` contiene `openImageInNewWindow` (righe 140 e 435) e `<img :src="pastedImageUrl"` (riga 162)
- **File**: `src/Dr.NutrizioNino.WebVue/src/components/Foods/FoodDetail.vue`
- **Operazione**: EDIT
- **Azione**: (a) sostituisci `<img>` con `<n-image :src="pastedImageUrl" alt="Etichetta">` mantenendo lo stile; (b) rimuovi il pulsante "🔍 Apri immagine" (righe 136-144) e la funzione `openImageInNewWindow` (435-437); (c) estrai `loadImageFromFile(file: File | Blob, mediaType: string)` (FileReader → `pastedImageUrl`, `pastedImageBase64`, `pastedMediaType`, `handleImageExtraction`) e usala in `triggerImagePaste` (2 punti) e in `onFileSelected`; (d) aggiungi `aria-label="Incolla immagine etichetta dagli appunti"` al pulsante "📋 Incolla"; verifica che `NImage` sia disponibile come gli altri componenti Naive UI del file
- **Tool ammessi**: nessuno
- **Verifica passo**: `grep -n "openImageInNewWindow\|Apri immagine\|window.open" FoodDetail.vue` vuoto; un solo `new FileReader()` nel file; `npm run build` e `npx eslint .` (senza `--fix`) senza errori
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 6: <cosa>` in plan.md, non procedere

### Fase 7 — ELIMINATA (decisione 2026-12-10: la conversione resta)
- **Stato**: [ ]
- **Dipende da**: 6
- **Modello**: sessione — decisione di design
- **Precondizione**: l'utente ha confermato che la conversione automatica va disattivata nel FE
- **File**: `src/Dr.NutrizioNino.WebVue/src/components/Foods/FoodDetail.vue`
- **Operazione**: EDIT
- **Azione**: in `handleImageExtraction` usa `extracted.value` e cerca l'UoM per `extracted.unit` (non `canonicalUnit`); rimuovi il push in `extractionConversions` e l'alert "Conversioni"
- **Tool ammessi**: nessuno
- **Verifica passo**: "Sale 15 mg" importato come `quantity=15, unit=mg`; `npm run build` e `npx eslint .` verdi
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 7: <cosa>` in plan.md, non procedere

### Fase 8: Verifica finale isolata
- **Stato**: [x]
- **Dipende da**: 3, 4, 5, 6 (e 7 se attivata)
- **Modello**: opus — skill `dr-verify-plan`
- **Precondizione**: tutte le fasi precedenti `[x]`
- **File**: `.ai/plans/2026-12-01-vision-ui-residui/plan.md`
- **Operazione**: EDIT
- **Azione**: esegui i "Criteri di verifica finale" e aggiorna `Stato: COMPLETATO`
- **Tool ammessi**: dotnet, npm, npx
- **Verifica passo**: tutti i criteri `[x]`
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 8: <cosa>` in plan.md, non procedere

Parallelismo: la catena 1-4, la Fase 5 e la Fase 6 hanno file disgiunti e possono andare in parallelo (tetto 2 agenti); `dotnet build` e `dotnet test` girano una volta sul branch integrato. Su Copilot e Codex: serie.

## Note di esecuzione (2026-12-10)
- Fasi 1-5 dall'orchestratore; Fase 6 da un subagente sonnet (FileReader: i 3 blocchi differivano solo per il tipo MIME, comportamento invariato; `NImage` importato come gli altri componenti Naive UI).
- Fuori scope ma necessario: `docs/endpoint-foods.md` v1.4 e `docs/endpoint-vision.md` v1.3 descrivevano il vecchio 400 `{ error }`. Endpoint: `.ProducesValidationProblem()` al posto di `.ProducesProblem(400)`. Il FE (`apiClient.ts`) legge già `detail`/`title`: nessun impatto.
- Il test del validator ha `[Trait("Category", "Unit")]` (gira in CI, piano ci-net11-test).
- Verifiche: `dotnet build Dr.NutrizioNino.sln -c Release` → 0; `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes` → 0; `dotnet test test/Dr.NutrizioNino.Api.IntegrationTest` → 0 (250/250); WebVue `npm run build` → 0, `npx eslint .` → 0; fine riga pulito.
- Da provare a mano dopo il rebuild del container: click sull'anteprima (lightbox) e POST con body vuoto → 400 `ValidationProblem`.

## Criteri di verifica finale
- [x] `dotnet build` senza errori — `dotnet build Dr.NutrizioNino.sln --configuration Release` → exit 0
- [x] `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes` exit 0
- [x] `dotnet test test/Dr.NutrizioNino.Api.IntegrationTest` verde (incluso `ExtractNutrientsValidatorTest`) — completo `--configuration Release --no-build` → exit 0 (250/250); `--filter Category=Unit` → exit 0 (157/157)
- [x] In `src/Dr.NutrizioNino.WebVue`: `npm run build` senza errori (exit 0)
- [x] In `src/Dr.NutrizioNino.WebVue`: `npx eslint .` senza `--fix`, senza errori (exit 0)
- [x] POST `extract-nutrients` con body vuoto → 400 `ValidationProblem`, non `BadRequest` manuale — verificato staticamente (body `{}` → validator → `Results.ValidationProblem`; nessun `Results.BadRequest` in `FoodVisionMapping.cs`), prova a mano dell'utente. Nota: un corpo HTTP del tutto assente viene rifiutato dal binding di `[FromBody]` prima dell'handler (400 del framework, comportamento invariato)
- [x] Nessun riferimento a `openImageInNewWindow` / "Apri immagine" in `WebVue/src`
- [x] Click sull'anteprima apre il lightbox Naive UI — verificato staticamente (`<n-image>` con `NImage` importato, anteprima di default attiva), prova a mano dell'utente
- [x] Il pulsante "📋 Incolla" ha l'`aria-label`
- [x] Un solo `FileReader` in `FoodDetail.vue` (tramite `loadImageFromFile`)
- [x] `git ls-files --eol` senza `i/crlf|mixed` sui file toccati (i 3 file nuovi non sono ancora nell'index: vedi avviso fine riga sotto)

## Esito verifica finale (2026-12-10, opus, verificatore isolato)
⚠️ Divergenza Fase 8: criteri tutti soddisfatti, ma due non conformità minori alle direttive impediscono `COMPLETATO`:
1. **Fine riga (bassa, avviso)** — `src/Dr.NutrizioNino.Api/Models/ExtractNutrientsRequest.cs`, `src/Dr.NutrizioNino.Api/Validators/ExtractNutrientsRequestValidator.cs`, `test/Dr.NutrizioNino.Api.IntegrationTest/ExtractNutrientsValidatorTest.cs` sono CRLF nel working tree, mentre `.gitattributes` (`*.cs text eol=lf`) e `.editorconfig` chiedono LF (`line-endings.instructions.md`). Git li converte all'add, ma vanno normalizzati: `pwsh scripts/normalize-eol.ps1 -Path <file>`. La nota "fine riga pulito" sopra non era esatta.
2. **Footer doc (bassa)** — `docs/endpoint-foods.md` (ultima riga, v1.4) e `docs/endpoint-vision.md` (ultima riga, v1.3) hanno la data senza ora: `doc-versioning.instructions.md` chiede `{YYYY-MM-DD HH:MM}`.
Corretti i due punti, l'orchestratore può segnare Fase 8 `[x]` e `Stato: COMPLETATO (2026-12-10)`.
- Divergenze della Fase 8 risolte dall'orchestratore (2026-12-10): i 3 file nuovi sono già in LF (crlf=0, `normalize-eol.ps1` → niente da correggere); aggiunta l'ora ai footer di `endpoint-foods.md` v1.4 e `endpoint-vision.md` v1.3.
