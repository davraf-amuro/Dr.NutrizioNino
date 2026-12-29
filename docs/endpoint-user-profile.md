# Endpoint group: UserProfile

## 1. Introduzione

Il gruppo `UserProfile` registra e restituisce le misurazioni antropometriche dell'utente (peso, peso ideale, altezza, sesso, livello di attività) e la scheda Sciaudone calcolata da ciascuna misurazione. Ogni misurazione è una riga storica: l'ultima registrata rappresenta il profilo corrente.

- **Route base:** `api/v1/users/me/profile`
- **Tag Scalar:** `UserProfile`
- **File di mapping:** `src/Dr.NutrizioNino.Api/Endpoints/UserProfileEndpoints.cs`
- **Versione API:** v1

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `UserProfileEndpoints` | Mapping, validazione del corpo, risposte |
| `AddProfileEntryRequestValidator` | `IValidator<AddProfileEntryRequest>`: dominio dei valori, errori per campo |
| `UserProfileService` | Storico, misurazione corrente, inserimento di una nuova misurazione (e, se manca, dell'obiettivo dalla scheda) |
| `SciaudoneCardService` | Calcolo e lettura della scheda (corrente e storico) |
| `SciaudoneFormula` (`Helpers/`) | Formule della scheda, fonte unica |
| `UserProfileEntry`, `SciaudoneCard` | Entità EF Core |
| `AddProfileEntryRequest`, `ProfileEntryResponse`, `SciaudoneCardDto` | DTO (`src/Dr.NutrizioNino.Models/Dto/Auth/`) |

Le misurazioni non si aggiornano: ogni variazione produce una nuova riga, così lo storico resta consultabile. L'id utente viene letto dal claim del token; ogni operazione agisce solo sui dati dell'utente autenticato.

## 3. Descrizione endpoint

| Metodo | URL | Body | Risposta |
|--------|-----|------|----------|
| GET | `/api/v1/users/me/profile` | — | `200` `IList<ProfileEntryResponse>` (dal più recente; elenco vuoto se non ci sono misurazioni) |
| GET | `/api/v1/users/me/profile/current` | — | `200` `ProfileEntryResponse` · `404` nessuna misurazione |
| POST | `/api/v1/users/me/profile` | `AddProfileEntryRequest { weightKg?, idealWeightKg?, heightCm?, sex?, job? }` | `201` `ProfileEntryResponse` (con `Location`) · `400` validazione · `401` |
| GET | `/api/v1/users/me/profile/sciaudone` | — | `200` `SciaudoneCardDto` · `404` nessuna scheda |
| GET | `/api/v1/users/me/profile/sciaudone/history` | — | `200` `IList<SciaudoneCardDto>` (dalla più recente) |

**Autenticazione:** richiesta su tutto il gruppo (`RequireAuthorization()` sul `MapGroup`, JWT). Senza token `401`. Le chiavi `X-Service-Key` e `X-Api-Key` non danno accesso.

### Validazioni e casi d'errore reali (`POST`)

Il corpo passa da `AddProfileEntryRequestValidator` prima di qualsiasi scrittura; l'esito negativo è un `400` `ValidationProblem` con gli errori per campo:

| Campo | Regola |
|-------|--------|
| `weightKg`, `idealWeightKg`, `heightCm` | opzionali; se presenti maggiori di 0 e al massimo 999,99 (colonne `numeric(5,2)`) |
| `sex` | opzionale; valori ammessi `M`, `F` |
| `job` | opzionale; valori ammessi `sedentario`, `moderato`, `attivo`, `molto_attivo` |

Tutti i campi sono opzionali: un corpo vuoto `{}` è valido e crea una misurazione senza valori (esito di prodotto: **Da verificare**).

### Scheda Sciaudone

Al `POST`, nella stessa transazione della misurazione, `SciaudoneCardService` accoda anche la scheda **solo se** sono presenti sia `weightKg` sia `idealWeightKg`; altrimenti non la genera (lo registra nel log). Formule (`SciaudoneFormula`):

| Valore | Formula |
|--------|---------|
| Kcal | peso attuale × 22 |
| Proteine (g) | peso ideale × 2 |
| Grassi (g) | peso attuale × 0,66 |
| Fibre (g) | kcal / 1000 × 15 |
| Carboidrati (g), `carbsG` | (kcal − 990) / 4 |
| Carboidrati a quota residua (g), `carbsResidualG` | (kcal − 4 × proteine − 9 × grassi) / 4, mai sotto 0 |

I valori sono arrotondati a una cifra decimale (i rapporti informativi a due). La quota 990 di `carbsG` è una costante fissa e non è riparametrata sul peso: scelta dichiarata nel codice, per questo la formula originale resta in `carbsG`. La quota residua chiude invece il bilancio kcal = 4P + 9F + 4C per qualsiasi peso ed è il valore usato per l'obiettivo. Sono stime generiche, non una prescrizione. `sciaudone` e `sciaudone/history` leggono le schede già calcolate e ne ricavano al volo rapporti e avvisi (`SciaudoneCardService.ToDto`).

#### Risposta della scheda (`SciaudoneCardDto`)

| Campo | Tipo | Significato |
|-------|------|-------------|
| `id` | `Guid` | Id della scheda |
| `profileEntryId` | `Guid` | Misurazione da cui è calcolata |
| `computedAt` | `DateTime` | Data del calcolo |
| `weightKg`, `idealWeightKg` | `decimal` | Pesi usati nel calcolo |
| `kcal`, `proteinG`, `fatG`, `fiberG` | `decimal` | Valori giornalieri secondo le formule sopra |
| `carbsG` | `decimal` | Carboidrati con la formula originale (kcal − 990) / 4 |
| `carbsResidualG` | `decimal?` | Carboidrati a quota residua; `null` sulle schede storiche |
| `formulaVersion` | `int` | `1` schede storiche (solo formula 990), `2` schede con quota residua (versione corrente) |
| `carbsGPerKg` | `decimal?` | Carboidrati in g per kg di peso attuale, calcolati su `carbsResidualG` (su `carbsG` se assente); `null` se il peso non è positivo. Informativo |
| `fatGPerKg` | `decimal?` | Grassi in g per kg di peso attuale; `null` se il peso non è positivo. Informativo |
| `fatKcalShare` | `decimal?` | Quota delle kcal che arriva dai grassi (0–1, es. 0,25 = 25%); `null` se le kcal non sono positive. Informativo |
| `warnings` | `string[]` | Avvisi non bloccanti (vuoto se nessuno) |

Codici di `warnings` (non impediscono né la scheda né il salvataggio):

| Codice | Quando |
|--------|--------|
| `FatBelowKcalShare` | i grassi coprono meno del 20% delle kcal (riferimento LARN 20–35% En) |
| `FatBelowGramsPerKg` | i grassi sono sotto 0,5 g per kg di peso attuale |

Le schede storiche (`formulaVersion` 1) hanno `carbsResidualG` `null`: non vengono ricalcolate. Rapporti e avvisi sono comunque calcolati anche per loro.

#### Effetto sull'obiettivo nutrizionale

Se la misurazione genera una scheda e l'utente **non ha ancora un obiettivo**, nella stessa `SaveChanges` viene creato l'obiettivo dai valori della scheda (carboidrati a quota residua, `source` = `Card`). Un obiettivo già esistente non viene modificato. Dettaglio e `POST .../nutritional-target/from-card` in `endpoint-nutritional-target.md`.

## 4. Flusso endpoint

```mermaid
flowchart LR
    A[POST /users/me/profile] --> B{Token valido}
    B -- no --> C[401]
    B -- sì --> V{AddProfileEntryRequestValidator}
    V -- non valido --> X[400 ValidationProblem]
    V -- valido --> E[UserProfileService]
    E --> S{Peso e peso ideale presenti}
    S -- sì --> K[SciaudoneCardService accoda la scheda]
    S -- no --> F
    K --> T[NutritionalTargetService: se manca l'obiettivo<br/>lo accoda dalla scheda]
    T --> F[(DrNutrizioNinoContext<br/>un solo SaveChanges)]
    F --> G[201 ProfileEntryResponse]
```

```mermaid
flowchart LR
    A[GET /users/me/profile/...] --> B{Token valido}
    B -- no --> C[401]
    B -- sì --> D[GetUserId dal token]
    D --> E[UserProfileService / SciaudoneCardService]
    E --> F[(DrNutrizioNinoContext)]
    F --> G[200 / 404 su current e sciaudone]
```

## 5. Test ed esempi

- Test: nessun test dedicato a `AddProfileEntryRequestValidator` o al gruppo nel progetto `test/Dr.NutrizioNino.Api.IntegrationTest` (esistono per altri validatori: diario, ricette, segnalazioni).
- Esempi di chiamata: `src/Dr.NutrizioNino.Api/UserProfile.http`.

---
*Revisione v1.2 — 2026-12-29 17:48 — claude-sonnet-5-5*
