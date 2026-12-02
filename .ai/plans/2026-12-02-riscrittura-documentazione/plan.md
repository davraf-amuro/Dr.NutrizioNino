# Riscrittura completa della documentazione

Data: 2026-12-02
Stato: COMPLETATO
Branch: master (richiesta esplicita dell'utente: commit, tag patch e push diretti)

## Obiettivo

Riscrivere tutta la documentazione (README.md, src/Dr.NutrizioNino.WebVue/README.md, docs/*.md) con `/dr-professor` eseguito da un sub-agente, allineandola al codice attuale.

## Fasi

- [x] 1. Sub-agente dr-professor riscrive la documentazione (nessun commit da parte sua)
- [x] 2. Revisione dell'esito: niente credenziali, link interni validi, fine riga LF
- [x] 3. Gate: `dotnet format src/Dr.NutrizioNino.Api/Dr.NutrizioNino.Api.csproj --verify-no-changes`, controllo fine riga index
- [x] 4. Commit `docs:` (escluso `.github/workflows/ci.yml`, che resta nel piano 2026-12-02-ci-net11-test)
- [x] 5. Tag `v1.2.1` (patch dopo v1.2.0), push di master e del tag

## Perimetro negativo

- Nessuna modifica a codice, workflow, CLAUDE.md, `.github/instructions`, skill, piani esistenti, `docs/migrations`.

## Criteri di verifica

- [x] Documentazione coerente con il codice attuale (struttura src/test, .NET 11, diario, problemi, ricette modifica/clona)
- [x] Gate citati con exit 0
- [x] Tag v1.2.1 su origin

## Note di esecuzione

- 27 file riscritti/aggiornati da dr-professor (3 sub-agenti su gruppi disgiunti); verifica a freddo opus della skill non eseguita.
- CodeQL e submit-nuget non sono in `ci.yml` (configurazione GitHub esterna al repo): nei documenti segnati "Da verificare".
- Anomalie del codice documentate, non corrette: `POST /diary/entries` sempre 201; `PUT daily-simulations/{id}/entries/{entryId}` ricalcola dalla ricetta attuale; `lastError` di `/status` esposto agli anonimi.
