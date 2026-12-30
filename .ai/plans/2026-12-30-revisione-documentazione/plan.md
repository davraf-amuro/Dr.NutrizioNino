# Piano: revisione completa della documentazione
Data: 2026-12-30
Stato: COMPLETATO
Branch: plan/scheda-energetica-progressi (scelta utente con l'approvazione del piano, 2026-12-30)
Agenti paralleli: 3

## Obiettivo
Allineare tutti i documenti al codice in un solo commit. Revisione già fatta in sola lettura su 36 documenti: 32 da correggere, 4 corretti (`endpoint-nutrients`, `endpoint-categories`, `endpoint-supermarkets`, `endpoint-device-tokens`).

## Regole
- Solo Markdown. Ogni voce si ricontrolla sul codice prima di scriverla.
- Footer di revisione aggiornato in ogni file di `docs/` e nei README che lo hanno.
- Esiti dedotti dal codice e non provati a runtime (es. 503 su lunghezza, 500 sul ruolo) si scrivono come «dedotto dal codice, non provato».
- L'esposizione di `/mcp` si descrive com'è oggi, senza correggerla qui.

## Scope
Fase 1, documenti generali:
- [x] `README.md`: test 356/200 (157 Fact, 43 Theory, 15 file Unit), tag v1.5.0, `architecture-*` indicati come storici
- [x] `docs/architettura.md`: conteggio test, servizi che usano direttamente il context, TTL cache Vision 1439 min, app Android che legge solo i grammi, voci di ricetta provvisorie sul telefono, esposizione `/mcp` (righe 20, 66, 175, 308)
- [x] `docs/onboarding.md`: eccezione nell'ordine degli script (`section-start-time` prima di `-unique`), database nuovo non ottenibile dai soli script, `AddSecurity`, fonte della regola sui namespace, Claude Code primario, tag, `/mcp`
- [x] `docs/card-Dr.NutrizioNino.Api.md`: tag, script e tabelle nuovi, obiettivo storicizzato, validatori, descrizione, `/mcp`
- [x] `docs/card-Dr.NutrizioNino.WebVue.md`: tag, cartelle mancanti, `core/theme`, dashboard e menu, griglie paginate
- [x] `docs/card-Dr.NutrizioNino.Android.md`, `src/Dr.NutrizioNino.Android/README.md`: voci di ricetta provvisorie e fuori dal totale kcal
- [x] `src/Dr.NutrizioNino.WebVue/README.md`: `/` va a `/dashboard`, riga `/dashboard`
- [x] `docs/architecture-{backend,frontend}-{findings,plan}.md`: avviso «documento storico» in testa, B06 chiuso, dashboard che usa anche le API del profilo

Fase 2, endpoint gruppo A:
- [x] `docs/authentication.md`: `/mcp`, token scaduto che resta nel localStorage, `VITE_API_BASE_URL`, endpoint pubblici e JWT mancanti, ricette create via MCP
- [x] `docs/endpoint-auth.md`: validatore della data di nascita, tre schemi a chiave, regole password, nessun lockout
- [x] `docs/endpoint-user-profile.md`: avviso inesistente nel form, forme di `EnergyCardDto` e `ProfileEntryResponse`
- [x] `docs/endpoint-nutritional-target.md`: peso ideale salvato dal `PUT`
- [x] `docs/endpoint-diary.md`: `measureId` in `PUT` richiede `measureQuantity` nel corpo
- [x] `docs/endpoint-daily-simulations.md`: sezione disattivata, id diversi nel confronto, sezione inesistente, lunghezza del nome
- [x] `docs/endpoint-measures.md`: la cancellazione non rimanda la sorgente nel pull
- [x] `docs/endpoint-users.md`: `visibleNutrients` assente o nullo
- [x] `docs/endpoint-admin.md`: ruolo non valido, regole password
- [x] `docs/endpoint-status.md`: 503 per ogni errore SQL, healthcheck sano anche a database giù
- [x] `docs/endpoint-sections.md`: lunghezza e unicità del nome

Fase 3, endpoint gruppo B:
- [x] `docs/endpoint-foods.md`: ramo 404 inesistente, validatori, 503, 403 con ProblemDetails, massimo di `page`, ricette rese obsolete
- [x] `docs/endpoint-recipes.md`: quantità scalata senza rileggere la ricetta, 403, ricalcolo del peso, massimo di `page`, forma di `compare`
- [x] `docs/endpoint-service.md`: `recipeId`, `measureId`, `measureQuantity`, obbligatorietà, ordine dei controlli
- [x] `docs/endpoint-mcp.md`: `/mcp`, soglia macro 101 g, tolleranze, campi di `get_recipe`, limite della misura
- [x] `docs/endpoint-brands.md`: `/mcp`
- [x] `docs/endpoint-food-issues.md`: formato del codice, soglia macro
- [x] `docs/endpoint-units-of-measures.md`: chi usa `UnitConversionService`, diagramma della DELETE
- [x] `docs/endpoint-vision.md`: provider non configurato → 422
- [x] `docs/endpoint-sync.md`: campi degli elementi del pull

### Perimetro negativo
- Non toccherò: codice, commenti nel codice, `docker-compose.yml`, `CLAUDE.md`, `.github/`, `.claude/`, contenuto storico dei quattro `architecture-*` oltre a quanto sopra.
- Fuori dal commit: `.ai/dr-guidelines-packages.json`, `tools/dr-mcp-dbschema`, `.ai/plans/2026-12-10-import-crea/`.
- Nessun push, merge o rilascio.

### Difetti del codice emersi, da trattare a parte
1. **`/mcp` raggiungibile dalla rete di casa** sulla porta 5076: `docker-compose.yml:33` pubblica la stessa porta interna e `Program.cs:345` non filtra. Lo protegge la chiave `X-Api-Key`, in HTTP.
2. Ruolo non valido in amministrazione: utente creato senza ruolo, oppure ruoli tolti e non riassegnati (dedotto).
3. `DatabaseExceptionHandler`: ogni errore SQL, anche di dati, risulta «database non raggiungibile».
4. `PUT` di una voce di diario: `measureId` da solo dà 400 anche se la voce ha già una quantità.
5. Healthcheck del container sano anche a database giù.
6. Minori: nomi senza controllo di lunghezza, risposta del clone con il nome originale, ordine delle voci di simulazione dopo una modifica, voci di ricetta non contate sul telefono.

### Esito della verifica isolata (2026-12-30)
- ⚠️ Divergenza, corretta: ordine degli script in `onboarding`, utente senza ruolo assente dall'elenco in `endpoint-admin`, cache e timeout in `endpoint-vision`, `403` in `endpoint-daily-simulations`. Aggiunti anche il `404` con peso zero in `endpoint-recipes` e tre endpoint JWT in `authentication`. Correzioni ricontrollate sul codice dall'orchestratore, senza un secondo giro del verificatore.
- Restano «Da verificare» i punti che richiedono una prova a runtime (es. nomi troppo lunghi nei cataloghi).

## Fasi
### Fase 1: Documenti generali
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sessione
### Fase 2: Endpoint gruppo A
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sessione
### Fase 3: Endpoint gruppo B
- **Stato**: [x]
- **Dipende da**: —
- **Modello**: sessione
### Fase 4: Verifica isolata, gate, commit unico
- **Stato**: [x]
- **Dipende da**: 1, 2, 3
- **Modello**: opus per la verifica
- **Azione**: verificatore indipendente su piano, diff e codice; link; `dotnet format`, eslint, fine riga; un solo commit

## Criteri di verifica finale
- [x] Ogni voce di Scope corretta e confermata sul codice
- [x] Nessun documento dice che `/mcp` è raggiungibile solo da questo PC
- [x] Nessun «Ultimo tag» diverso da v1.5.0, nessun conteggio di test diverso da 356/200
- [x] Link relativi tutti validi
- [x] Diff di soli file `.md`; gate con exit code 0; un solo commit
