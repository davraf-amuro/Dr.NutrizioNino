# Endpoint group: NutritionalTarget

## 1. Introduzione

Il gruppo `NutritionalTarget` gestisce l'obiettivo nutrizionale giornaliero dell'utente: i valori (calorie, carboidrati, proteine, grassi) usati come soglie di confronto. L'obiettivo può essere inserito a mano o copiato dall'ultima scheda Sciaudone. Esiste una sola riga per utente, senza storico.

- **Route base:** `api/v1/users/me/nutritional-target`
- **Tag Scalar:** `NutritionalTarget`
- **File di mapping:** `src/Dr.NutrizioNino.Api/Endpoints/NutritionalTargetEndpoints.cs`
- **Versione API:** v1

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `NutritionalTargetEndpoints` | Mapping, validazione del corpo del `PUT`, risposte `ProblemDetails` |
| `SetNutritionalTargetDtoValidator` | `IValidator<SetNutritionalTargetDto>`: limiti dei valori, errori per campo (`src/Dr.NutrizioNino.Api/Validators/`) |
| `NutritionalTargetService` | Lettura, `UpsertAsync` (valori manuali), `ApplyFromLatestCardAsync` (copia dalla scheda), `StageFromCardIfMissingAsync` (primo obiettivo alla prima scheda) |
| `NutritionalTarget` | Entità EF Core |
| `NutritionalTargetDto`, `SetNutritionalTargetDto` | DTO di risposta e richiesta (`src/Dr.NutrizioNino.Models/Dto/NutritionalTargetDto.cs`) |
| `ClaimsPrincipalExtensions.GetUserId()` | Estrae l'id utente dal token |

I valori alimentano le soglie nei grafici e nel confronto (lato frontend: `src/modules/nutritionalTarget/`).

## 3. Descrizione endpoint

| Metodo | URL | Body | Risposta |
|--------|-----|------|----------|
| GET | `/api/v1/users/me/nutritional-target` | — | `200` `NutritionalTargetDto` · `404` "Fabbisogno non impostato." · `401` · `403` |
| PUT | `/api/v1/users/me/nutritional-target` | `SetNutritionalTargetDto { kcalTarget?, carbsTarget?, proteinTarget?, fatTarget? }` | `200` `NutritionalTargetDto` · `400` `ValidationProblem` · `401` · `403` |
| POST | `/api/v1/users/me/nutritional-target/from-card` | nessuno | `200` `NutritionalTargetDto` · `404` nessuna scheda · `401` · `403` |

**Autenticazione:** richiesta su tutto il gruppo (`RequireAuthorization()` sul `MapGroup`, JWT). Se il token è valido ma l'id utente non è estraibile, l'handler risponde `403` (`Results.Forbid()`). Le chiavi `X-Service-Key` e `X-Api-Key` non danno accesso.

### Forma della risposta (`NutritionalTargetDto`)

| Campo | Tipo | Significato |
|-------|------|-------------|
| `kcalTarget` | `decimal?` | Calorie giornaliere obiettivo |
| `carbsTarget` | `decimal?` | Carboidrati obiettivo (g) |
| `proteinTarget` | `decimal?` | Proteine obiettivo (g) |
| `fatTarget` | `decimal?` | Grassi obiettivo (g) |
| `updatedAt` | `DateTime` | Ultimo aggiornamento (UTC) |
| `source` | `string` | Origine dell'obiettivo: `Manual` (inserito a mano) o `Card` (copiato dalla scheda) |
| `sourceCardId` | `Guid?` | Id della scheda Sciaudone di origine; `null` se `source` è `Manual` |

Il GET restituisce `404` "Fabbisogno non impostato." se l'utente non ha mai avuto un obiettivo.

### Validazioni e casi d'errore reali (`PUT`)

Il corpo passa da `SetNutritionalTargetDtoValidator` prima di qualsiasi scrittura; l'esito negativo è un `400` `ValidationProblem` con gli errori per campo (`kcalTarget`, `carbsTarget`, `proteinTarget`, `fatTarget`), con messaggio "Il valore deve essere maggiore di zero e non superiore a {max} {unità}.".

| Campo | Regola |
|-------|--------|
| `kcalTarget` | opzionale; se presente maggiore di 0 e al massimo 10000 kcal |
| `carbsTarget`, `proteinTarget`, `fatTarget` | opzionali; se presenti maggiori di 0 e al massimo 1000 g |

- I valori nulli passano il controllo.
- È un upsert che **sostituisce** tutti e quattro i campi: un campo omesso (nullo) cancella il valore salvato. Aggiorna anche `UpdatedAt` (UTC).
- Il `PUT` imposta sempre `source` = `Manual` e azzera `sourceCardId`: un obiettivo modificato a mano non risulta più legato alla scheda.

### Obiettivo dalla scheda (`POST from-card`)

Copia nell'obiettivo i valori dell'ultima scheda Sciaudone dell'utente (la più recente per `ComputedAt`).

- **Nessun body:** i valori sono letti dal server, il client non li invia.
- **Valori copiati:** calorie, proteine e grassi della scheda; i carboidrati sono la **quota residua** `(kcal − 4 × proteine − 9 × grassi) / 4` (`CarbsResidualG`) se la scheda la contiene, altrimenti `CarbsG` (schede storiche con formula 1, vedi `endpoint-user-profile.md`).
- Imposta `source` = `Card` e `sourceCardId` = id della scheda; sovrascrive l'obiettivo esistente (manuale o no) o lo crea se manca.
- `200` con l'obiettivo aggiornato; `404` "Nessuna scheda disponibile: registra una misurazione con peso e peso ideale." se l'utente non ha schede.

### Creazione automatica alla prima scheda

Quando l'utente registra una misurazione che genera una scheda (`POST /api/v1/users/me/profile`, vedi `endpoint-user-profile.md`) e **non ha ancora un obiettivo**, l'obiettivo viene creato dalla scheda nella stessa `SaveChanges` (stessa copia del `from-card`, `source` = `Card`). Se l'obiettivo esiste già, non viene toccato: per aggiornarlo dalla nuova scheda serve chiamare `from-card`.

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
    A[PUT /users/me/nutritional-target] --> B{SetNutritionalTargetDtoValidator}
    B -- non valido --> C[400 ValidationProblem]
    B -- valido --> D[NutritionalTargetService.UpsertAsync<br/>Source = Manual]
    D --> E[(DrNutrizioNinoContext)]
    E --> F[NutritionalTargetDto]
    F --> G[200 OK]
```

```mermaid
flowchart LR
    A[POST /users/me/nutritional-target/from-card] --> B{Token valido}
    B -- no --> C[401]
    B -- sì --> D[NutritionalTargetService.ApplyFromLatestCardAsync]
    D --> E[(Ultima scheda Sciaudone)]
    E -.nessuna scheda.-> H[404 ProblemDetails]
    E --> F[Copia valori<br/>carboidrati a quota residua<br/>Source = Card]
    F --> G[200 OK NutritionalTargetDto]
```

## 5. Test ed esempi

- Test: nessun test dedicato nel progetto `test/Dr.NutrizioNino.Api.IntegrationTest`.
- Nessun file `.http` dedicato a questo gruppo.
- Schema: colonne `Source` e `SourceCardId` introdotte da `schema-migrations/2026-12-29_target-source-formula-version.sql`; la FK verso `SciaudoneCards` è in `NO ACTION` (con `SET NULL` SQL Server segnala l'errore 1785, cascate multiple da `AspNetUsers`).

---
*Revisione v1.2 — 2026-12-29 17:48 — claude-sonnet-5-5*
