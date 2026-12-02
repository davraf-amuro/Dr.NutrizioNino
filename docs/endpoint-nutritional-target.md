# Endpoint group: NutritionalTarget

## 1. Introduzione

Il gruppo `NutritionalTarget` gestisce il fabbisogno nutrizionale dichiarato dall'utente: i valori obiettivo (calorie, carboidrati, proteine, grassi) usati come soglie di confronto. Esiste una sola riga per utente, senza storico.

- **Route base:** `api/v1/users/me/nutritional-target`
- **Tag Scalar:** `NutritionalTarget`
- **File di mapping:** `src/Dr.NutrizioNino.Api/Endpoints/NutritionalTargetEndpoints.cs`
- **Versione API:** v1

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `NutritionalTargetEndpoints` | Mapping, controllo dei valori, risposte `ProblemDetails` |
| `NutritionalTargetService` | Lettura e `UpsertAsync` della riga unica dell'utente |
| `NutritionalTarget` | Entità EF Core |
| `NutritionalTargetDto`, `SetNutritionalTargetDto` | DTO di risposta e richiesta (`src/Dr.NutrizioNino.Models/Dto/NutritionalTargetDto.cs`) |
| `ClaimsPrincipalExtensions.GetUserId()` | Estrae l'id utente dal token |

I valori alimentano le soglie nei grafici e nel confronto (lato frontend: `src/modules/nutritionalTarget/`).

## 3. Descrizione endpoint

| Metodo | URL | Body | Risposta |
|--------|-----|------|----------|
| GET | `/api/v1/users/me/nutritional-target` | — | `200` `NutritionalTargetDto { kcalTarget, carbsTarget, proteinTarget, fatTarget, updatedAt }` · `404` "Fabbisogno non impostato." · `401` · `403` |
| PUT | `/api/v1/users/me/nutritional-target` | `SetNutritionalTargetDto { kcalTarget?, carbsTarget?, proteinTarget?, fatTarget? }` | `200` `NutritionalTargetDto` · `400` · `401` · `403` |

**Autenticazione:** richiesta su tutto il gruppo (`RequireAuthorization()` sul `MapGroup`, JWT). Se il token è valido ma l'id utente non è estraibile, l'handler risponde `403` (`Results.Forbid()`). Le chiavi `X-Service-Key` e `X-Api-Key` non danno accesso.

### Validazioni e casi d'errore reali (`PUT`)

- Ogni valore **fornito** deve essere maggiore di zero; altrimenti `400` "Valore non valido" con dettaglio "Ogni valore di fabbisogno, se fornito, deve essere maggiore di zero.". I valori nulli passano il controllo.
- È un upsert che **sostituisce** tutti e quattro i campi: un campo omesso (nullo) cancella il valore salvato. Aggiorna anche `UpdatedAt` (UTC).
- Nessun limite superiore sui valori né scala massima (le colonne decimali possono comunque rifiutare valori fuori misura: esito **Da verificare**).
- Il controllo è inline nell'handler: il gruppo non usa `IValidator<T>`.

## 4. Flusso endpoint

```mermaid
flowchart LR
    A[GET /users/me/nutritional-target] --> B{Token valido}
    B -- no --> C[401]
    B -- sì --> D[NutritionalTargetService]
    D --> E[(DrNutrizioNinoContext)]
    E --> F[NutritionalTargetDto]
    F --> G[200 OK]
    E -.target assente.-> H[404 ProblemDetails]
```

```mermaid
flowchart LR
    A[PUT /users/me/nutritional-target] --> B{Controllo inline:<br/>valori forniti maggiori di zero}
    B -- non validi --> C[400 ProblemDetails]
    B -- validi --> D[NutritionalTargetService.UpsertAsync]
    D --> E[(DrNutrizioNinoContext)]
    E --> F[NutritionalTargetDto]
    F --> G[200 OK]
```

## 5. Test ed esempi

- Test: nessun test dedicato nel progetto `test/Dr.NutrizioNino.Api.IntegrationTest`.
- Nessun file `.http` dedicato a questo gruppo.

---
*Revisione v1.1 — 2026-12-02 03:50 — claude-sonnet-5-5*
