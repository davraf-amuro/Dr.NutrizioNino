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
| `UserProfileService` | Storico, misurazione corrente, inserimento di una nuova misurazione |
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
| Carboidrati (g) | (kcal − 990) / 4 |

I valori sono arrotondati a una cifra decimale. La quota 990 è una costante fissa e non è riparametrata sul peso: scelta dichiarata nel codice. Sono stime generiche, non una prescrizione. `sciaudone` e `sciaudone/history` leggono le schede già calcolate.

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
    K --> F[(DrNutrizioNinoContext<br/>un solo SaveChanges)]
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
*Revisione v1.1 — 2026-12-02 03:50 — claude-sonnet-5-5*
