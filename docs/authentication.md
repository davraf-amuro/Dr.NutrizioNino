# Autenticazione in Dr.NutrizioNino

## Panoramica

Il sistema di autenticazione si basa su **JWT (JSON Web Token)** trasportato via **localStorage** e inviato come header `Authorization: Bearer <token>` a ogni richiesta.

L'autorizzazione è basata su **ruoli**: `User` e `Admin`. Gli endpoint protetti usano `.RequireAuthorization()` o la policy `AdminOnly`.

Accanto al JWT degli utenti ci sono tre schemi a chiave, ciascuno valido per un solo gruppo di endpoint e con una chiave diversa:

| Schema | Header | Endpoint | Chi lo usa | Identità |
|--------|--------|----------|------------|----------|
| JWT Bearer | `Authorization: Bearer` | tutti gli altri | Frontend web | l'utente che ha fatto login |
| `DeviceKey` (policy `DeviceOnly`) | `X-Device-Key` | `api/v1/sync/*` | App Android Dr.NutrizioNino | l'utente proprietario del token del dispositivo |
| `ServiceApiKey` (policy `ServiceOnly`) | `X-Service-Key` | `api/v1/service/*` | App dr-photodrop | `Service:OwnerId` |
| `McpApiKey` (policy `McpApiKey`) | `X-Api-Key` | `/mcp` | Server MCP `nutrizionino` (Claude Code) | `Mcp:OwnerId` |

> **Nota:** La versione precedente usava cookie `httpOnly`. Il sistema è stato migrato a localStorage + header per semplificare il flusso cross-origin in sviluppo. Le implicazioni di sicurezza sono descritte in fondo.

---

## Stack tecnologico

| Componente | Tecnologia |
|---|---|
| Identity | ASP.NET Core Identity + `UserManager<ApplicationUser>` |
| Ruoli | `IdentityRole<Guid>`, due ruoli: `User` e `Admin` |
| Token | JWT firmato con HMAC-SHA256 |
| Trasporto token | `localStorage` (chiave: `auth_token`) |
| Invio token | Header `Authorization: Bearer <token>` via interceptor Axios |
| Autenticazione backend | Middleware `JwtBearer` standard |
| State management auth | Composable `useAuth` (singleton a livello modulo) |
| Routing guard | `router.beforeEach` in Vue Router |

---

## Flusso di login

```
Client (Vue)                      Backend (.NET)
     |                                   |
     |  POST /api/v1/auth/login          |
     |  { userName, password }           |
     |---------------------------------->|
     |                                   | 1. UserManager.FindByNameAsync()
     |                                   | 2. CheckPasswordAsync()
     |                                   | 3. GetRolesAsync()
     |                                   | 4. GenerateJwt() → token HMAC-SHA256
     |                                   |    Claim: sub, email, name, role, jti
     |                                   |    Scadenza: 8 ore
     |  200 OK                           |
     |  { token, userName, role }        |
     |<----------------------------------|
     |                                   |
     | saveToken(token)                  |
     | → localStorage["auth_token"]      |
     | user = { userName, role, ... }    |
     |                                   |
     | GET /api/v1/foods                 |
     | Authorization: Bearer <token>     |
     |---------------------------------->|
     |                                   | Validazione firma e scadenza
     |  200 OK                           |
     |<----------------------------------|
```

### Passi in dettaglio

1. Il client invia `POST /api/v1/auth/login` con `{ userName, password }`.
2. `AuthService.LoginAsync` verifica le credenziali tramite `UserManager`.
3. Se valide, genera un JWT con i claim: `sub`, `email`, `name`, `role`, `jti`.
4. La risposta restituisce `{ token, userName, role }`.
5. `useAuth.login()` chiama `saveToken(token)` → `localStorage["auth_token"]`.
6. Ogni richiesta successiva invia `Authorization: Bearer <token>` via interceptor Axios.
7. Il middleware `JwtBearer` valida firma e scadenza del token.

---

## Gestione del token nel frontend

### `tokenStorage.ts`

```typescript
const TOKEN_KEY = 'auth_token'

export const saveToken   = (token: string): void => localStorage.setItem(TOKEN_KEY, token)
export const getToken    = (): string | null       => localStorage.getItem(TOKEN_KEY)
export const removeToken = (): void                => localStorage.removeItem(TOKEN_KEY)
```

### Interceptor Axios (`apiClient.ts`)

L'interceptor di request legge il token e lo aggiunge all'header:

```typescript
apiClient.interceptors.request.use((config) => {
  const token = getToken()
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})
```

### Validazione locale della scadenza

`useAuth.checkAuth()` decodifica il payload JWT prima di chiamare `/me`:

```typescript
function isTokenValid(token: string): boolean {
  const payload = JSON.parse(atob(token.split('.')[1]))
  return typeof payload.exp === 'number' && payload.exp * 1000 > Date.now()
}
```

Se il token è assente o scaduto, l'utente risulta non autenticato senza chiamate API; il token scaduto resta nel localStorage fino al login successivo.

---

## Logout

Il backend restituisce `204 No Content` senza logica server-side: il token JWT non viene revocato (vedi limitazioni).

Il frontend gestisce il logout in `useAuth.logout()`:
1. Chiama `POST /api/v1/auth/logout` (per compatibilità futura).
2. Chiama `removeToken()` → rimuove `localStorage["auth_token"]`.
3. Azzera `user` e il flag `checked`.

---

## Composable `useAuth`

Mantiene uno stato **singleton a livello modulo** (ref condivisi fuori dalla funzione), persistente per tutta la sessione del browser.

| Proprietà/Metodo | Descrizione |
|---|---|
| `user` | Oggetto utente corrente (`MeResponse` o `null`) |
| `isAuthenticated` | `computed` — `true` se `user !== null` |
| `isAdmin` | `computed` — `true` se `user.role === 'Admin'` |
| `checked` | Flag: la verifica iniziale è già avvenuta |
| `checkAuth()` | Valida il token localmente; chiama `GET /me` una sola volta |
| `login()` | Chiama `POST /login`, salva il token, popola lo stato |
| `logout()` | Chiama `POST /logout`, rimuove il token, azzera lo stato |
| `resetAuth()` | Rimuove il token e azzera lo stato senza chiamate API (usato dall'interceptor 401) |

---

## Navigation guard

Il file `src/router/index.ts` registra un `beforeEach` che protegge le rotte non pubbliche.

```
Navigazione verso rotta protetta
        |
        | to.meta.public? → true → accesso libero
        |
        | false → checkAuth()
               |
               | token valido + già verificato? → usa stato in memoria
               |
               | token valido + non verificato → GET /api/v1/auth/me
               |        200 OK → accesso
               |        errore  → redirect a /login?redirect=<path>
               |
               | to.meta.requiresAdmin? → isAdmin? no → redirect a /
               |
               | token assente o scaduto → redirect a /login
```

La rotta `/login` è l'unica marcata `meta: { public: true }`.
Le rotte `/admin/users`, `/food-issues` (pagina Problemi) e `/section-configs` sono marcate `meta: { requiresAdmin: true }`.

---

## Protezione degli endpoint backend

### Autenticazione standard

Qualsiasi utente con token valido (`User` o `Admin`).

| Endpoint | Metodo | Note |
|---|---|---|
| `GET /api/v1/auth/me` | `RequireAuthorization()` | Dati utente corrente |
| `PATCH /api/v1/auth/me/birthdate` | `RequireAuthorization()` | Aggiorna data di nascita |
| `PATCH /api/v1/auth/me/theme` | `RequireAuthorization()` | Aggiorna la preferenza di tema |
| Scritture dei cataloghi | `RequireAuthorization()` | Creazione, modifica ed eliminazione di alimenti, ricette, marche, categorie, supermercati, unità di misura e nutrienti |
| `api/v1/diary/*` | `RequireAuthorization()` | Diario: ogni utente vede solo le proprie voci |
| `api/v1/users/me/*`, `api/v1/daily-simulations/*` | `RequireAuthorization()` | Profilo, fabbisogno, preferenze e simulazioni dell'utente |
| `api/v1/device-tokens` | `RequireAuthorization()` | Dispositivi dell'utente |
| `api/v1/foods/{id}/measures`, `api/v1/recipes/{id}/measures`, `api/v1/measures/{id}` | `RequireAuthorization()` | Misure casalinghe, anche in lettura |
| `GET /api/v1/sections`, `GET /api/v1/sections/active` | `RequireAuthorization()` | Sezioni della giornata |
| `POST /api/v1/foods/extract-nutrients`, `GET /api/v1/vision/providers` | `RequireAuthorization()` | Estrazione dei nutrienti da foto e provider disponibili |
| `POST /api/v1/nutrients/aliases` | `RequireAuthorization()` | Alias dei nutrienti |

Le letture dei cataloghi e delle ricette possono essere anonime: il dettaglio per endpoint è nei file `docs/endpoint-*.md`.

### Policy AdminOnly

Solo `Admin`. Il nome sta nella costante `AuthPolicies.AdminOnly` (`Infrastructure/AuthPolicies.cs`), condivisa da registrazione, endpoint e documento OpenAPI; definita in `Program.cs`:
```csharp
opt.AddPolicy(AuthPolicies.AdminOnly, p => p.RequireRole("Admin"));
```

| Endpoint | Metodo |
|---|---|
| `GET /api/v1/admin/users` | Elenco utenti |
| `POST /api/v1/admin/users` | Crea utente |
| `GET /api/v1/admin/users/{id}` | Dettaglio utente |
| `PUT /api/v1/admin/users/{id}` | Aggiorna utente |
| `DELETE /api/v1/admin/users/{id}` | Elimina utente |
| `PATCH /api/v1/admin/users/{id}/role` | Cambia ruolo |
| `GET /api/v1/food-issues`, `GET /api/v1/food-issues/open-counts`, `POST /api/v1/food-issues/{id}/resolve` | Pagina Problemi del backoffice |
| `PUT /api/v1/nutrients/reorder` | Riordino dei nutrienti |
| `POST`, `PUT`, `DELETE` su `api/v1/sections` | Gestione delle sezioni della giornata |

### Endpoint pubblici

| Endpoint | Note |
|---|---|
| `POST /api/v1/auth/login` | `AllowAnonymous()` |
| `POST /api/v1/auth/logout` | `AllowAnonymous()` |
| `GET /api/v1/status` | `AllowAnonymous()` |
| `POST /api/v1/status/retry-database` | `AllowAnonymous()` |

### Comportamento su 401 e 403

Il middleware Identity non redirige a `/Account/Login`. Restituisce `401` o `403` direttamente.

L'interceptor Axios su 401 chiama `resetAuth()` e redirige a `/login?redirect=<path>&reason=session_expired`.

### Come l'OpenAPI descrive l'autenticazione

Il transformer `src/Dr.NutrizioNino.Api/Transformers/AddSecurity.cs` dichiara nel documento `/openapi/v1.json` tre schemi di sicurezza e assegna a ogni operazione quello che vale davvero, leggendo i metadati di autorizzazione dell'endpoint.

| Schema OpenAPI | Header | Usato da |
|---|---|---|
| `Bearer` | `Authorization: Bearer <jwt>` | Frontend web, endpoint standard e `AdminOnly` |
| `DeviceKey` | `X-Device-Key` | App Android, `api/v1/sync/*` |
| `ServiceKey` | `X-Service-Key` | dr-photodrop, endpoint di servizio |

Le operazioni protette dichiarano anche la risposta `401`; quelle `AdminOnly` anche `403`. Gli endpoint anonimi restano senza schema. Così Scalar mostra il campo giusto per provare ogni chiamata.

---

## Configurazione

### Backend — `appsettings.json` / `appsettings.local.json`

| Chiave | Descrizione | Sensibile |
|---|---|---|
| `Jwt:Secret` | Chiave simmetrica HMAC-SHA256 (min. 32 caratteri) | **Sì** |
| `AllowedOrigins` | Array origini CORS (es. `http://localhost:5173`) | No |
| `ConnectionStrings:DrNutrizioNinoSql` | Connection string SQL Server | **Sì** |
| `Mcp:ApiKey`, `Mcp:OwnerId` | Chiave (min. 32 caratteri) e utente proprietario per `/mcp` | **Sì** |
| `Service:ApiKey`, `Service:OwnerId` | Chiave (min. 32 caratteri) e utente per `api/v1/service/*` | **Sì** |

Il file `appsettings.local.json` non viene committato. Con `docker compose` le stesse chiavi stanno nel `.env` (non committato) con il separatore `__`, per esempio `Jwt__Secret`; il modello è `.env.example`.

### Frontend — file `.env`

| Variabile | Default | Descrizione |
|---|---|---|
| `VITE_API_BASE_URL` | `/api/v1` in `.env.development` | URL base API; in sviluppo il proxy di Vite inoltra `/api` a `https://localhost:7048`. `.env.example` propone `http://localhost:5083/api/v1` |

In produzione (`.env.production`, container `fe`) vale `/api/v1`: nginx inoltra `/api/` al container `api`, quindi il browser parla con una sola origine.

### CORS

La policy `permitGetPost` ammette le origini in `AllowedOrigins` con i metodi `GET`, `POST`, `PUT`, `PATCH`, `DELETE`, `OPTIONS` e `.AllowCredentials()`. Il token viaggia nell'header `Authorization`, non in un cookie: le credenziali CORS restano abilitate nel codice ma non servono al flusso JWT.

---

## Considerazioni di sicurezza

| Aspetto | Stato attuale | Impatto |
|---|---|---|
| XSS e localStorage | Token leggibile da JS — rischio se XSS presente | Medio |
| Revoca token | I JWT emessi non sono revocabili prima della scadenza; i token dei dispositivi invece si revocano subito | Medio |
| Refresh token | Nessuno — re-login manuale dopo 8 ore | Basso |
| Brute-force login | Nessun rate limiting sull'endpoint `/login` | Medio |
| Issuer/Audience | `ValidateIssuer` e `ValidateAudience` disabilitati | Basso |
| Audit log | Login/logout/cambio ruolo non tracciati separatamente | Basso |
| Rete del telefono | `api/v1/sync/*` viaggia in HTTP in chiaro nella LAN domestica; nessun rate limit dedicato | Basso |

---

## Accesso di servizio (dr-photodrop)

Gli endpoint `api/v1/service/*` non usano il JWT degli utenti ma lo schema `ServiceApiKey`, con la policy `ServiceOnly`.

| Aspetto | Valore |
|---|---|
| Header | `X-Service-Key`, confronto a tempo costante (digest SHA-256) |
| Configurazione | `Service:ApiKey` (`Service__ApiKey` nel `.env`, almeno 32 caratteri) e `Service:OwnerId` (`Service__OwnerId`, Id `AspNetUsers`) |
| Chiave o utente mancanti | gli endpoint rispondono `401` a tutto |
| Identità | claim `NameIdentifier` = `Service:OwnerId`: le voci di diario del telefono appartengono a quell'utente |
| Separazione | chiave diversa da `Mcp__ApiKey`; la chiave di servizio non apre gli endpoint JWT e viceversa |

Dettagli degli endpoint: [endpoint-service.md](endpoint-service.md).

---

## Accesso dei dispositivi (app Android)

Gli endpoint `api/v1/sync/*` non usano il JWT degli utenti ma lo schema `DeviceKey`, con la policy `DeviceOnly`. A differenza della chiave di servizio, ogni dispositivo ha un **token proprio**, legato a un utente e revocabile.

| Aspetto | Valore |
|---|---|
| Header | `X-Device-Key` |
| Generazione | pagina profilo del web, sezione "Dispositivi" (`POST api/v1/device-tokens`, con il JWT dell'utente): 32 byte casuali in Base64Url (43 caratteri) |
| Conservazione | nel DB c'è solo l'**SHA-256** del token (`DeviceTokens.TokenHash`, indice univoco); il token in chiaro compare **una sola volta**, nella risposta di creazione, e non si può più recuperare |
| Verifica | l'handler (`DeviceAuth/DeviceKeyAuthenticationHandler.cs`) calcola l'hash dell'header e cerca la riga con `RevokedAt` nullo; header assente, ripetuto, vuoto o più lungo di 128 caratteri: non autenticato |
| Identità | claim `NameIdentifier` = utente del token, claim `Name` = nome del dispositivo; il perimetro (tutti gli alimenti e le ricette, solo il proprio diario) si ricava da qui, mai da un `userId` nel body |
| Revoca | `DELETE api/v1/device-tokens/{id}` (o il pulsante nella pagina profilo): dalla richiesta successiva l'app riceve 401 e mostra "Token non valido o revocato". Si revoca solo un dispositivo proprio; un id altrui dà 404 |
| Elenco | `GET api/v1/device-tokens`: dispositivi dell'utente, anche revocati, senza mai il token |
| Limite | al massimo 10 dispositivi attivi per utente (oltre, 409); nome da 1 a 50 caratteri |
| Ultimo uso | `LastUsedAt` si aggiorna al massimo una volta ogni 5 minuti, per non scrivere a ogni richiesta |
| Cancellazione utente | i token dell'utente si cancellano a cascata |
| Rete | l'API è in LAN sulla porta `5076`, in HTTP senza cifratura: scelta dichiarata del piano per la rete domestica |

Il token resta sul telefono cifrato con una chiave dell'Android Keystore e non viene mai scritto nei log.

Dettagli degli endpoint: [endpoint-sync.md](endpoint-sync.md) (sincronizzazione) e [endpoint-device-tokens.md](endpoint-device-tokens.md) (gestione dei token).

---

## Accesso MCP (server `nutrizionino`)

L'endpoint `/mcp` non usa il JWT degli utenti ma lo schema `McpApiKey`, con l'omonima policy.

| Aspetto | Valore |
|---|---|
| Header | `X-Api-Key`, confronto a tempo costante (digest SHA-256) |
| Configurazione | `Mcp:ApiKey` (`Mcp__ApiKey` nel `.env`, almeno 32 caratteri) e `Mcp:OwnerId` (`Mcp__OwnerId`, Id `AspNetUsers`) |
| Chiave mancante | `/mcp` rifiuta ogni richiesta; sotto i 32 caratteri l'avvio fallisce |
| Identità | claim `NameIdentifier` = `Mcp:OwnerId`: alimenti, marche e ricette creati via MCP appartengono a quell'utente |
| Rete | in Docker la porta `5070` è pubblicata solo su `127.0.0.1`, ma la stessa API risponde anche sulla porta `5076` in LAN (app Android): `/mcp` è quindi raggiungibile dalla rete di casa, protetto dalla chiave `X-Api-Key` in HTTP e dal firewall limitato al profilo Privato |
| Limite | rate limiting `mcp`: 60 richieste al minuto, oltre `429` |

Dettagli dei tool: [endpoint-mcp.md](endpoint-mcp.md).

---

*Revisione v1.3 — 2026-12-30 15:42 — claude-sonnet-5-6 — token scaduto, endpoint pubblici e JWT, `VITE_API_BASE_URL`, esposizione di `/mcp`*
