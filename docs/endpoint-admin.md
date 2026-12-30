# Endpoint group: Admin

## 1. Introduzione

Il gruppo `Admin` espone la gestione degli utenti riservata agli amministratori: elenco, creazione, lettura, aggiornamento, eliminazione e cambio di ruolo.

- **Route base:** `api/v1/admin/users`
- **Tag Scalar:** `Admin`
- **File di mapping:** `src/Dr.NutrizioNino.Api/Endpoints/AdminEndpoints.cs`
- **Versione API:** v1

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `AdminEndpoints` | Mapping e risposte `ProblemDetails` |
| `AdminUserService` | Operazioni su utenti e ruoli tramite Identity |
| ASP.NET Core Identity | `UserManager<ApplicationUser>`, `RoleManager<IdentityRole<Guid>>` |
| `UserListItem`, `CreateUserRequest`, `UpdateUserRequest`, `ChangeRoleRequest` | DTO (`src/Dr.NutrizioNino.Models/Dto/Auth/`) |
| `DatabaseStartupService` | Garantisce i ruoli `User` e `Admin` all'avvio e al retry (usa `AdminUserService.EnsureRolesExistAsync`) |

## 3. Descrizione endpoint

| Metodo | URL | Body | Risposta |
|--------|-----|------|----------|
| GET | `/api/v1/admin/users` | — | `200` `IList<UserListItem { id, userName, email, dateOfBirth, role }>` |
| POST | `/api/v1/admin/users` | `CreateUserRequest { userName, email, password, dateOfBirth, role = "User" }` | `201` (senza corpo) · `400` · `500` ruolo non valido |
| GET | `/api/v1/admin/users/{id}` | — | `200` `UserListItem` · `404` |
| PUT | `/api/v1/admin/users/{id}` | `UpdateUserRequest { userName, email, dateOfBirth }` | `204` · `400` (anche utente inesistente) |
| DELETE | `/api/v1/admin/users/{id}` | — | `204` · `400` (anche utente inesistente) |
| PATCH | `/api/v1/admin/users/{id}/role` | `ChangeRoleRequest { role }` | `204` · `400` (anche utente inesistente) · `500` ruolo non valido |

**Autenticazione:** l'intero gruppo richiede la policy `AdminOnly` (`RequireAuthorization("AdminOnly")` sul `MapGroup`, ruolo `Admin`). Senza token `401`; con token di un utente non Admin `403`. Il parametro `{id}` è vincolato a `Guid` (`{id:guid}`): altri valori non corrispondono alla route (`404`).

**X-Service-Key e MCP:** le chiavi di servizio (`X-Service-Key` di dr-photodrop, `X-Api-Key` dell'MCP) non danno accesso a questo gruppo.

### Validazioni e casi d'errore reali

- **Errori Identity (`400`)**: gli errori restituiti da Identity (password sotto 8 caratteri o priva di una cifra o di una lettera minuscola, email o nome utente già in uso) sono uniti con `; ` nel campo `detail` di un `ProblemDetails` `400`.
- **Creazione**: assicura prima l'esistenza dei ruoli `User` e `Admin`; se `role` è vuoto usa `User`. Un ruolo diverso da `User`/`Admin` (i soli creati da `EnsureRolesExistAsync`) fa fallire l'assegnazione con un errore non gestito (`500`, dedotto dal codice, non provato) **dopo** che l'utente è già stato creato: l'utente resta senza ruolo e non compare nell'elenco (il codice non annulla la creazione). La risposta `201` non ha `Location` né corpo.
- **Aggiornamento**: sovrascrive nome utente, email e data di nascita; un utente inesistente produce `400` "Utente non trovato." (non `404`).
- **Eliminazione**: un utente inesistente produce `400`. Il codice non impedisce a un amministratore di eliminare se stesso o l'ultimo amministratore: **Da verificare** se serve una protezione.
- **Cambio ruolo**: rimuove tutti i ruoli attuali e poi assegna il nuovo; un ruolo non valido dà `500` (dedotto dal codice, non provato) quando i ruoli precedenti sono già stati rimossi (non è una transazione): l'utente può restare senza ruolo (in tal caso `GET {id}` lo mostra come `User`, ma non compare nell'elenco `GET /admin/users`). Anche qui nessuna protezione contro l'auto-declassamento.
- **Elenco**: unisce gli utenti dei ruoli `Admin` e `User`; un utente senza alcun ruolo non compare nell'elenco.

## 4. Flusso endpoint

```mermaid
flowchart LR
    A[Richiesta su /admin/users] --> B{Token valido}
    B -- no --> C[401]
    B -- sì --> D{Ruolo Admin}
    D -- no --> E[403 Forbidden]
    D -- sì --> F[AdminUserService]
    F --> G[Identity UserManager<br/>RoleManager]
    G --> H[(DrNutrizioNinoContext)]
    H --> I[200 / 201 / 204]
    G -.errore Identity o utente non trovato.-> J[400 ProblemDetails]
    G -.ruolo non valido.-> K[500]
```

> Il gruppo non usa `IValidator<T>`: non ci sono controlli inline sull'input oltre a quelli di Identity, tradotti in `400 ProblemDetails`.

## 5. Test ed esempi

- Test: nessun test dedicato al gruppo `Admin` nel progetto `test/Dr.NutrizioNino.Api.IntegrationTest`.
- Nessun file `.http` dedicato a questo gruppo.

---
*Revisione v1.2 — 2026-12-30 15:42 — claude-sonnet-5-6 — ruolo non valido, regole password*
