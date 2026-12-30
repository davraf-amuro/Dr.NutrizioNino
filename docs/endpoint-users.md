# Endpoint group: Users

## 1. Introduzione

Il gruppo `Users` conserva le preferenze di visualizzazione dell'utente autenticato. Attualmente espone la scelta dei nutrienti da mostrare nei grafici.

- **Route base:** `api/v1/users/me`
- **Tag Scalar:** `Users`
- **File di mapping:** `src/Dr.NutrizioNino.Api/Endpoints/UserPreferencesMapping.cs`
- **Versione API:** v1

> Altri gruppi montano route più specifiche sotto lo stesso prefisso: `UserProfile` su `api/v1/users/me/profile` e `NutritionalTarget` su `api/v1/users/me/nutritional-target`.

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `UserPreferencesMapping` | Mapping degli endpoint; record privati `ChartPreferencesResponse` e `UpdateChartPreferencesRequest` |
| `UserManager<ApplicationUser>` | Lettura e scrittura della preferenza (non passa da servizio o repository applicativo) |
| `ApplicationUser.NutrientChartPreferences` | Colonna con l'elenco serializzato in JSON dei nomi dei nutrienti |

L'utente è risolto con `UserManager.GetUserAsync(principal)`. Se l'utente non esiste più, la risposta è `401`.

## 3. Descrizione endpoint

| Metodo | URL | Body | Risposta |
|--------|-----|------|----------|
| GET | `/api/v1/users/me/chart-preferences` | — | `200` `{ visibleNutrients: string[] }` · `401` |
| PUT | `/api/v1/users/me/chart-preferences` | `{ visibleNutrients: string[] }` | `204` · `400` · `401` |

**Autenticazione:** richiesta su tutto il gruppo (`RequireAuthorization()` sul `MapGroup`, JWT). Le chiavi `X-Service-Key` e `X-Api-Key` non danno accesso.

### Comportamento reale

- **Valore predefinito**: se l'utente non ha mai salvato una preferenza (o il JSON salvato è nullo), il `GET` restituisce `Energia`, `Grassi`, `Carboidrati`, `Fibre`, `Proteine`.
- **Valori accettati**: i nomi sono salvati così come arrivano, senza verificare che esistano nel catalogo dei nutrienti né limiti di numero o lunghezza. Con `visibleNutrients` assente o `null` il `PUT` risponde `204` e il `GET` torna ai predefiniti (dedotto dal codice, non provato); corpo assente o JSON non valido danno `400` del binding.
- **Esito di `UpdateAsync`**: il risultato di `userManager.UpdateAsync` non è controllato: un errore di Identity non cambierebbe la risposta `204`.

## 4. Flusso endpoint

```mermaid
flowchart LR
    A[GET/PUT /users/me/chart-preferences] --> B{Token valido}
    B -- no --> C[401]
    B -- sì --> D[UserManager.GetUserAsync]
    D -- utente assente --> C
    D -- trovato --> G[GET: 200 visibleNutrients<br/>PUT: 204 No Content]
```

> Il gruppo non usa `IValidator<T>`: non ci sono controlli sull'input oltre al binding del corpo.

## 5. Test ed esempi

- Test: nessun test dedicato nel progetto `test/Dr.NutrizioNino.Api.IntegrationTest`.
- Esempi di chiamata: `src/Dr.NutrizioNino.Api/UserPreferences.http`.

---
*Revisione v1.2 — 2026-12-30 15:42 — claude-sonnet-5-6 — `visibleNutrients` assente o nullo*
