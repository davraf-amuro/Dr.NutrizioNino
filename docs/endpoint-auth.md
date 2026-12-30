# Endpoint group: Auth

## 1. Introduzione

Il gruppo `Auth` gestisce l'accesso al sistema e i dati dell'utente autenticato: login con emissione del token JWT, logout, lettura del profilo corrente e aggiornamento di data di nascita e preferenza tema.

- **Route base:** `api/v1/auth`
- **Tag Scalar:** `Auth`
- **File di mapping:** `src/Dr.NutrizioNino.Api/Endpoints/AuthEndpoints.cs`
- **Versione API:** v1

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `AuthEndpoints` | Mapping e risposte `ProblemDetails` |
| `AuthService` | Verifica credenziali (per `UserName`), emissione JWT, lettura e aggiornamento dati utente |
| ASP.NET Core Identity | Store utenti e ruoli, hashing password (`ApplicationUser`, `IdentityRole<Guid>`) |
| `DrNutrizioNinoContext` | Store Identity via `AddEntityFrameworkStores` |
| `LoginRequest`, `LoginResponse`, `MeResponse`, `UpdateBirthdateRequest`, `UpdateThemeRequest` | DTO di richiesta e risposta (`src/Dr.NutrizioNino.Models/Dto/Auth/`) |

**Configurazione del token** (da `Program.cs` e `AuthService`):

| Parametro | Valore |
|-----------|--------|
| Schema | JWT Bearer (sovrascrive gli schema predefiniti di Identity) |
| Firma | HMAC-SHA256 con chiave da `Jwt:Secret` (configurazione, mai nel repository) |
| Durata | 8 ore dall'emissione (claim `exp`) |
| Claim | `sub` (id utente), `email`, nome utente, ruolo, `jti` |
| Validazione issuer e audience | disattivata |
| ClockSkew | 5 minuti |

**Regole password Identity:** lunghezza minima 8, nessun obbligo di caratteri non alfanumerici o maiuscole, restano obbligatorie almeno una cifra e una lettera minuscola (predefiniti di Identity), email univoca obbligatoria.

Oltre allo schema JWT, `Program.cs` registra tre schemi a chiave distinti, separati dagli utenti: `X-Api-Key` per l'endpoint MCP, `X-Service-Key` per gli endpoint `service/*` (app dr-photodrop) e `X-Device-Key` per gli endpoint `sync/*` (app Android). Non danno accesso agli endpoint di questo gruppo. Dettagli in `authentication.md`.

## 3. Descrizione endpoint

| Metodo | URL | Auth | Body | Risposta |
|--------|-----|------|------|----------|
| POST | `/api/v1/auth/login` | anonimo | `LoginRequest { userName, password }` | `200` `LoginResponse { token, userName, role }` · `401` credenziali non valide |
| POST | `/api/v1/auth/logout` | anonimo | — | `204` |
| GET | `/api/v1/auth/me` | JWT | — | `200` `MeResponse { id, userName, email, dateOfBirth, role, themePreference }` · `401` · `404` |
| PATCH | `/api/v1/auth/me/birthdate` | JWT | `UpdateBirthdateRequest { dateOfBirth }` | `204` · `400` validazione · `401` · `404` |
| PATCH | `/api/v1/auth/me/theme` | JWT | `UpdateThemeRequest { theme }` | `204` · `400` · `401` · `404` |

### Validazioni e casi d'errore reali

- **Login**: cerca l'utente per `UserName` (non per email) e controlla la password; utente inesistente e password errata sono indistinguibili (`401` "Credenziali non valide."). Se l'utente ha più ruoli, il token riporta il primo; senza ruoli il ruolo è `User`. La risposta non contiene la scadenza: il frontend la legge dal claim `exp` del token. Il login non applica il blocco account (lockout): `AuthService.LoginAsync` usa solo `CheckPasswordAsync`, che non conta i tentativi falliti.
- **Logout**: non fa nulla sul server (restituisce `204` senza invalidare il token, che resta valido fino a scadenza). La sessione si chiude lato client rimuovendo il token.
- **`me/theme`**: valori ammessi `light`, `dark`, `system`; altri valori danno `400` "Valore tema non valido. Usa: light, dark, system.". Il campo è anche `[Required]` nel DTO.
- **`me/birthdate`**: `UpdateBirthdateRequestValidator` accetta solo date che danno un'età tra 18 e 100 anni; altrimenti `400` `ValidationProblem` sul campo `dateOfBirth`. La data serve alla scheda energetica (`endpoint-user-profile.md`); `0001-01-01` in lettura significa mai inserita.
- **`401` interno**: se il token è valido ma manca l'identificativo utente, l'handler risponde `401` "Utente non autenticato.". Utente cancellato dopo l'emissione del token: `404`.
- **Body mancante o non deserializzabile (`400`)**: binding delle Minimal API.

## 4. Flusso endpoint

Login:

```mermaid
flowchart LR
    A[POST /auth/login] --> B[AuthService]
    B --> C[Identity UserManager:<br/>FindByName + verifica password]
    C -- credenziali errate --> D[401 ProblemDetails]
    C -- credenziali valide --> E[Genera JWT<br/>HMAC-SHA256, 8 ore]
    E --> F[LoginResponse<br/>token, userName, role]
    F --> G[200 OK]
```

Aggiornamento dati dell'utente autenticato:

```mermaid
flowchart LR
    A[PATCH /auth/me/birthdate<br/>PATCH /auth/me/theme] --> B{Token valido}
    B -- no --> C[401]
    B -- sì --> D{theme: light, dark, system<br/>età tra 18 e 100}
    D -- non valido --> E[400]
    D -- valido --> F[AuthService]
    F --> G[Identity UserManager]
    G --> H[(DrNutrizioNinoContext)]
    H --> I[204 No Content]
    G -.utente assente.-> J[404]
```

> `me/birthdate` usa `IValidator<UpdateBirthdateRequest>` (`UpdateBirthdateRequestValidator`); il controllo sul tema è inline nell'handler.

## 5. Test ed esempi

- Test: il validatore della data di nascita è coperto da `EnergyFormulaTest` (`test/Dr.NutrizioNino.Api.IntegrationTest`); nessun altro test dedicato al gruppo.
- Nessun file `.http` dedicato a questo gruppo.

---
*Revisione v1.3 — 2026-12-30 15:42 — claude-sonnet-5-6 — validatore della data di nascita, tre schemi a chiave, regole password, nessun lockout*
