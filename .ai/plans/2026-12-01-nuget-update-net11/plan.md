# Aggiornamento pacchetti NuGet su .NET 11

Data: 2026-12-01
Stato: COMPLETATO
Branch: plan/alimenti-foto-diario (piano approvato senza scelta esplicita: branch corrente)

## Obiettivo

Portare all'ultima versione stabile i pacchetti NuGet obsoleti del backend, restando su `net11.0` (già in uso dal commit `267f59e`).

Risultato di `dotnet list package --outdated` (2026-12-01):

| Progetto | Pacchetto | Attuale | Ultima |
|---|---|---|---|
| Dr.NutrizioNino.Api | Scalar.AspNetCore | 3.3.0 | 3.4.1 |
| Api.IntegrationTest | — | — | nessun obsoleto |

`EfCore.SchemaCompare 10.0.0` e `Asp.Versioning.* 10.x` sono già all'ultima versione pubblicata: restano invariati.

## Scope

### File da modificare
- `src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj` — versione di `Scalar.AspNetCore`

### Perimetro negativo
- Submodule `tools/dr-mcp-dbschema` (repo separato, resta su net10)
- `Directory.Build.props`, `global.json` e i rispettivi `.new` (merge manuale dell'utente)
- Frontend / npm
- Nessun cambio di codice applicativo, salvo breaking change di Scalar → in quel caso STOP e divergenza

## Fasi

### Fase 1: Aggiorna Scalar.AspNetCore
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sessione
- **Precondizione**: working tree pulito sui csproj
- **File**: `src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj`
- **Operazione**: EDIT
- **Azione**: `Scalar.AspNetCore` da `3.3.0` a `3.4.1`
- **Tool ammessi**: nessuno
- **Verifica passo**: riga `PackageReference` riporta `3.4.1`; `dotnet list package --outdated` senza voci per l'API
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 1: <cosa>` in plan.md, non procedere

### Fase 2: Build, lint e test
- **Stato**: [x]
- **Dipende da**: 1
- **Modello**: sessione
- **Precondizione**: Fase 1 [x]
- **File**: —
- **Operazione**: comando (verifica)
- **Azione**: `dotnet build` della solution, `dotnet format <api>.csproj --verify-no-changes`, `dotnet test` del progetto di integrazione
- **Tool ammessi**: nessuno
- **Verifica passo**: build exit 0 senza nuovi warning da Scalar; format exit 0; test verdi (o fallimenti preesistenti documentati)
- **Su divergenza**: STOP — scrivi `⚠️ Divergenza Fase 2: <cosa>` in plan.md, non procedere

## Criteri di verifica finale
- [x] Nessun pacchetto obsoleto in API e test (`dotnet list package --outdated`)
- [x] Build, format e test con esito documentato
- [x] Nessun file fuori scope modificato (`git status`)
- [x] Nessun commit automatico: lo decide l'utente
