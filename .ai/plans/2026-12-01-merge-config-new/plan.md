# Merge dei file .new di configurazione (dr-get-latest)

Data: 2026-12-01
Stato: COMPLETATO
Branch: plan/alimenti-foto-diario (scelta utente)

## Obiettivo

Portare in `global.json` e `Directory.Build.props` le novità dei `.new` scritti da `/dr-get-latest` (opzione b scelta dall'utente), con i dati reali del progetto negli assembly info, poi eliminare i `.new`.

## Scope

### File da modificare
- `global.json`: `rollForward` `latestMinor` → `latestMajor`
- `Directory.Build.props`: rimozione `LangVersion` (con commento del template), commento Code Quality del template, assembly info `Authors`/`Company` = `davraf`, `Copyright` = `© davraf. All rights reserved.`, `Product` = `Dr.NutrizioNino`
- `global.json.new`, `Directory.Build.props.new` (DELETE)

### Perimetro negativo
- Altre proprietà di `Directory.Build.props` (Debug/Release, NoWarn, GenerateDocumentationFile)
- csproj dei progetti, pacchetti NuGet
- Nessun commit automatico

## Fasi

### Fase 1: merge e pulizia
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sessione
- **Precondizione**: `.new` presenti, file originali LF senza BOM
- **File**: `global.json`, `Directory.Build.props`, i 2 `.new`
- **Operazione**: EDIT + DELETE
- **Azione**: applicare le modifiche, cancellare i `.new` (non tracciati: rimozione semplice)
- **Tool ammessi**: Edit, rm
- **Verifica passo**: diff dei file corrisponde allo scope; `.new` assenti
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 1: <cosa>` in plan.md, non procedere

### Fase 2: verifica
- **Stato**: [x]
- **Dipende da**: 1
- **Modello**: sessione
- **Precondizione**: Fase 1 [x]
- **File**: —
- **Operazione**: comando (verifica)
- **Azione**: `dotnet build Dr.NutrizioNino.sln`, `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes`, `dotnet test test/Dr.NutrizioNino.Api.IntegrationTest/Dr.NutrizioNino.Api.IntegrationTest.csproj`, controllo fine riga dei 2 file
- **Tool ammessi**: dotnet, git
- **Verifica passo**: tutti exit 0, test 118/118
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 2: <cosa>` in plan.md, non procedere

## Criteri di verifica finale
- [x] `global.json` con `latestMajor`; `Directory.Build.props` senza `LangVersion` e senza `YourCompany`
- [x] `.new` eliminati
- [x] build, format e test con esito riportato
- [x] Nessun commit automatico

## Note di esecuzione
- `dotnet build Dr.NutrizioNino.sln` exit 0; `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes` exit 0; test 118/118.
- `global.json` e `Directory.Build.props`: LF, nessun BOM. `.new` eliminati.
