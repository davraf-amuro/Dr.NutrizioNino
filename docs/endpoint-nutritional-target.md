# Endpoint group: NutritionalTarget

## 1. Introduzione

Il gruppo `NutritionalTarget` gestisce l'obiettivo nutrizionale giornaliero dell'utente: i valori (calorie, carboidrati, proteine, fibre, grassi) usati come riferimento, ciascuno con il proprio **range corretto**. L'obiettivo può essere inserito a mano o copiato dall'ultima scheda energetica o Sciaudone. È **storicizzato**: ogni riga vale dal giorno `validFrom` in poi, quindi un cambio non altera il confronto dei giorni passati.

- **Route base:** `api/v1/users/me/nutritional-target`
- **Tag Scalar:** `NutritionalTarget`
- **File di mapping:** `src/Dr.NutrizioNino.Api/Endpoints/NutritionalTargetEndpoints.cs`
- **Versione API:** v1

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `NutritionalTargetEndpoints` | Mapping, validazione del corpo del `PUT`, risposte `ProblemDetails` |
| `SetNutritionalTargetDtoValidator` | `IValidator<SetNutritionalTargetDto>`: limiti dei valori, errori per campo (`src/Dr.NutrizioNino.Api/Validators/`) |
| `NutritionalTargetService` | Lettura, `GetForDaysAsync` (obiettivo valido in ciascun giorno, usato dal diario), `UpsertAsync` (valori manuali), `ApplyFromLatestEnergyCardAsync` e `ApplyFromLatestCardAsync` (copia dalla scheda), `StageFromEnergyCardIfMissingAsync` (primo obiettivo alla prima scheda energetica) |
| `TargetRangeCalculator` (`Helpers/`) | Range di ogni voce, calcolo puro |
| `UserDay` (`Helpers/`) | Giorno dell'utente (Europe/Rome) da cui vale l'obiettivo |
| `NutritionalTarget` | Entità EF Core |
| `NutritionalTargetDto`, `SetNutritionalTargetDto` | DTO di risposta e richiesta (`src/Dr.NutrizioNino.Models/Dto/NutritionalTargetDto.cs`) |
| `ClaimsPrincipalExtensions.GetUserId()` | Estrae l'id utente dal token |

I valori alimentano le soglie nei grafici e nel confronto (lato frontend: `src/modules/nutritionalTarget/`).

## 3. Descrizione endpoint

| Metodo | URL | Body | Risposta |
|--------|-----|------|----------|
| GET | `/api/v1/users/me/nutritional-target` | — | `200` `NutritionalTargetDto` · `404` "Fabbisogno non impostato." · `401` · `403` |
| PUT | `/api/v1/users/me/nutritional-target` | `SetNutritionalTargetDto { kcalTarget?, carbsTarget?, proteinTarget?, fiberTarget?, fatTarget? }` | `200` `NutritionalTargetDto` · `400` `ValidationProblem` · `401` · `403` |
| POST | `/api/v1/users/me/nutritional-target/from-energy-card` | nessuno | `200` `NutritionalTargetDto` · `404` nessuna scheda energetica · `401` · `403` |
| POST | `/api/v1/users/me/nutritional-target/from-card` | nessuno | `200` `NutritionalTargetDto` · `404` nessuna scheda · `401` · `403` |

**Autenticazione:** richiesta su tutto il gruppo (`RequireAuthorization()` sul `MapGroup`, JWT). Se il token è valido ma l'id utente non è estraibile, l'handler risponde `403` (`Results.Forbid()`). Le chiavi `X-Service-Key` e `X-Api-Key` non danno accesso.

### Forma della risposta (`NutritionalTargetDto`)

| Campo | Tipo | Significato |
|-------|------|-------------|
| `kcalTarget` | `decimal?` | Calorie giornaliere obiettivo |
| `carbsTarget` | `decimal?` | Carboidrati obiettivo (g) |
| `proteinTarget` | `decimal?` | Proteine obiettivo (g) |
| `fiberTarget` | `decimal?` | Fibre obiettivo (g) |
| `fatTarget` | `decimal?` | Grassi obiettivo (g) |
| `validFrom` | `DateOnly` | Primo giorno in cui vale; `0001-01-01` per gli obiettivi nati prima dello storico |
| `updatedAt` | `DateTime` | Ultimo aggiornamento (UTC) |
| `source` | `string` | Origine dell'obiettivo: `Manual` (inserito a mano), `Energy` (dalla scheda energetica) o `Card` (dalla scheda Sciaudone) |
| `sourceCardId` | `Guid?` | Id della scheda Sciaudone di origine; `null` se `source` non è `Card` |
| `sourceEnergyCardId` | `Guid?` | Id della scheda energetica di origine; `null` se `source` non è `Energy` |
| `ranges` | `TargetRangesDto` | `{ kcal, carbs, protein, fiber, fat }`, ognuno `{ min, max }` o `null` se la voce non ha un obiettivo |

### Range corretto (`ranges`)

| Voce | Minimo | Massimo |
|------|--------|---------|
| Kcal | −10% | +10% |
| Carboidrati | −20% | +20% |
| Proteine | 1,6 g/kg di peso ideale | 2,2 g/kg di peso ideale |
| Fibre | l'obiettivo | nessuno (`max` = `null`) |
| Grassi | 20% delle kcal | 35% delle kcal |

Se il riferimento di proteine o grassi non è calcolabile, o non contiene l'obiettivo scelto, vale ±20% dell'obiettivo. I ±20% sono una scelta pratica, non uno standard. Il peso ideale usato è quello salvato con l'obiettivo (`IdealWeightKg`).

### Storico

Ogni scrittura (`PUT`, `from-energy-card`, `from-card`) vale **da oggi**: crea una riga con `validFrom` = giorno corrente, o aggiorna quella di oggi se c'è già. Il GET restituisce l'obiettivo valido oggi; il diario usa per ogni giorno quello valido allora.

Il GET restituisce `404` "Fabbisogno non impostato." se l'utente non ha mai avuto un obiettivo.

### Validazioni e casi d'errore reali (`PUT`)

Il corpo passa da `SetNutritionalTargetDtoValidator` prima di qualsiasi scrittura; l'esito negativo è un `400` `ValidationProblem` con gli errori per campo (`kcalTarget`, `carbsTarget`, `proteinTarget`, `fiberTarget`, `fatTarget`), con messaggio "Il valore deve essere maggiore di zero e non superiore a {max} {unità}.".

| Campo | Regola |
|-------|--------|
| `kcalTarget` | opzionale; se presente maggiore di 0 e al massimo 10000 kcal |
| `carbsTarget`, `proteinTarget`, `fiberTarget`, `fatTarget` | opzionali; se presenti maggiori di 0 e al massimo 1000 g |

- I valori nulli passano il controllo.
- È un upsert che **sostituisce** tutti e cinque i campi: un campo omesso (nullo) cancella il valore salvato. Aggiorna anche `UpdatedAt` (UTC).
- Il `PUT` salva con l'obiettivo, in `IdealWeightKg`, il peso ideale dell'ultima misurazione: è la base del range delle proteine.
- Il `PUT` imposta sempre `source` = `Manual` e azzera `sourceCardId` e `sourceEnergyCardId`: un obiettivo modificato a mano non risulta più legato alla scheda.

### Obiettivo dalla scheda energetica (`POST from-energy-card`)

Copia calorie, carboidrati, proteine, fibre e grassi dell'ultima scheda energetica (formule in `endpoint-user-profile.md`). Nessun body: i valori sono letti dal server. Imposta `source` = `Energy` e `sourceEnergyCardId`. `404` "Nessuna scheda energetica disponibile: completa misurazione e data di nascita." se manca.

### Obiettivo dalla scheda Sciaudone (`POST from-card`)

Copia nell'obiettivo i valori dell'ultima scheda Sciaudone dell'utente (la più recente per `ComputedAt`).

- **Nessun body:** i valori sono letti dal server, il client non li invia.
- **Valori copiati:** calorie, proteine, fibre e grassi della scheda; i carboidrati sono la **quota residua** `(kcal − 4 × proteine − 9 × grassi) / 4` (`CarbsResidualG`) se la scheda la contiene, altrimenti `CarbsG` (schede storiche con formula 1, vedi `endpoint-user-profile.md`).
- Imposta `source` = `Card` e `sourceCardId` = id della scheda; vale da oggi come ogni altra scrittura.
- `200` con l'obiettivo aggiornato; `404` "Nessuna scheda disponibile: registra una misurazione con peso e peso ideale." se l'utente non ha schede.

### Creazione automatica alla prima scheda

Quando l'utente registra una misurazione che genera una **scheda energetica** (`POST /api/v1/users/me/profile`, oppure `PUT .../profile/energy/pace` se la data di nascita arriva dopo la misurazione; vedi `endpoint-user-profile.md`) e **non ha ancora un obiettivo**, l'obiettivo viene creato da quella nella stessa `SaveChanges` (`source` = `Energy`). Se l'obiettivo esiste già, non viene toccato: per aggiornarlo serve chiamare `from-energy-card`. La sola scheda Sciaudone non crea un obiettivo.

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
    A[POST .../from-energy-card<br/>POST .../from-card] --> B{Token valido}
    B -- no --> C[401]
    B -- sì --> D[NutritionalTargetService<br/>ApplyFromLatestEnergyCardAsync / ApplyFromLatestCardAsync]
    D --> E[(Ultima scheda del tipo richiesto)]
    E -.nessuna scheda.-> H[404 ProblemDetails]
    E --> F[Copia valori, valido da oggi<br/>Source = Energy o Card]
    F --> G[200 OK NutritionalTargetDto]
```

## 5. Test ed esempi

- Test (`test/Dr.NutrizioNino.Api.IntegrationTest`): `EnergyFormulaTest` (range) ed `EnergyCardDatabaseTest` (il cambio di obiettivo non tocca i giorni passati).
- Nessun file `.http` dedicato a questo gruppo.
- Schema: `ValidFrom`, `FiberTarget`, `IdealWeightKg` e UNIQUE (`UserId`, `ValidFrom`) introdotti da `schema-migrations/2026-12-30_target-history-fiber.sql`; `SourceEnergyCardId` da `2026-12-30_energy-cards.sql`.
- Schema precedente: colonne `Source` e `SourceCardId` introdotte da `schema-migrations/2026-12-29_target-source-formula-version.sql`; la FK verso `SciaudoneCards` è in `NO ACTION` (con `SET NULL` SQL Server segnala l'errore 1785, cascate multiple da `AspNetUsers`).

---
*Revisione v1.5 — 2026-12-30 15:42 — claude-sonnet-5-6 — peso ideale salvato dal `PUT`*
