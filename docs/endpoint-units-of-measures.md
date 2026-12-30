# Endpoint group: Units Of Measures

## 1. Introduzione

Il gruppo `Units Of Measures` gestisce l'anagrafica delle unità di misura usate da alimenti, nutrienti e ricette (grammi, millilitri e simili). Espone il CRUD. Le unità di misura sono un catalogo **globale**: le misure casalinghe di un singolo alimento o ricetta ("1 cucchiaio = 20 g") non sono unità di misura ma hanno una tabella e degli endpoint propri, descritti in `endpoint-measures.md`.

- **Route base:** `api/v1/unitsOfMeasures`
- **Tag Scalar:** `Units Of Measures`
- **File di mapping:** `src/Dr.NutrizioNino.Api/Endpoints/UnitsOfMeasureEndpoints.cs`
- **Versione API:** v1

## 2. Architettura

| Componente | Responsabilità |
|------------|----------------|
| `UnitsOfMeasureEndpoints` | Mapping e risposte `ProblemDetails`; traduce `UomOperationResult` in codici HTTP |
| `UnitsOfMeasureService` | Logica applicativa: duplicati di nome e abbreviazione, uso, CRUD |
| `UnitConversionService` | Conversioni tra unità, usata dall'estrazione dei nutrienti da foto e dalle bozze MCP (singleton, non è esposta da questo gruppo) |
| `DrRepository` (`Infrastructure/DrRepository.UnitsOfMeasures.cs`) | Accesso dati EF Core |
| `UnitOfMeasure`, `UnitConversion` | Entità EF Core |
| `UnitOfMeasureExtensions` | Proiezione entità → DTO |
| `UnitOfMeasureDto`, `CreateUnitOfMeasureDto` | DTO (`{ id, name, abbreviation }` / `{ name, abbreviation }`) |

Colonne: `Name` `NOT NULL` max 50, `Abbreviation` `NOT NULL` max 5.

## 3. Descrizione endpoint

| Metodo | URL | Auth | Body | Risposta |
|--------|-----|------|------|----------|
| GET | `/api/v1/unitsOfMeasures` | anonimo | — | `200` `IList<UnitOfMeasureDto>` · `404` se l'elenco è vuoto |
| GET | `/api/v1/unitsOfMeasures/{id}` | anonimo | — | `200` `UnitOfMeasureDto` · `404` |
| POST | `/api/v1/unitsOfMeasures` | JWT | `CreateUnitOfMeasureDto { name, abbreviation }` | `200` `UnitOfMeasureDto` · `400` · `401` · `409` nome o abbreviazione già presenti |
| PUT | `/api/v1/unitsOfMeasures/{id}` | JWT | `UnitOfMeasure { id, name, abbreviation }` | `200` · `400` id di route e body diversi · `401` · `404` · `409` |
| DELETE | `/api/v1/unitsOfMeasures/{id}` | JWT | — | `200` · `401` · `404` · `409` unità in uso |

Non esiste un endpoint `is-in-use` per le unità di misura. Gli errori sono `ProblemDetails`.

### Validazioni e casi d'errore reali

- **Duplicati (`409`)**: prima il nome ("Esiste già un'unità di misura con questo nome."), poi l'abbreviazione ("...con questa abbreviazione."). Il confronto è su uguaglianza di stringa nel database (la distinzione di maiuscole dipende dalla collation della colonna: **Da verificare**). Nel `PUT` il record stesso è escluso.
- **Id di route e body (`400`)**: filtro sul `PUT`: `Guid.Empty` nel body diventa l'id di route, valori diversi danno `400` "UnitOfMeasure id in route and body must match.".
- **Eliminazione (`409`)**: l'unità usata da un alimento (`Foods.UnitOfMeasureId`), da un nutriente di un alimento (`FoodsNutrients.UnitOfMeasureId`) o come unità di default di un nutriente (`Nutrients.DefaultUnitOfMeasureId`) non si elimina. Altri riferimenti (ad esempio le conversioni `UnitConversion`) non sono verificati dal controllo: eventuali errori di vincolo FK in quel caso sono **Da verificare**.
- **Nome o abbreviazione vuoti o troppo lunghi**: nessun controllo esplicito nell'handler; esito **Da verificare**.
- **Body mancante o non deserializzabile (`400`)**: binding delle Minimal API.

## 4. Accesso di servizio e MCP

- **Scritture da utente:** `POST`, `PUT`, `DELETE` richiedono un JWT valido. Senza token la risposta è `401`, prima di raggiungere l'handler.
- **`X-Service-Key` (app dr-photodrop):** vale solo sugli endpoint `service/*`, non su questo gruppo. Vedi `endpoint-service.md`.
- **MCP `nutrizionino`:** le unità di misura sono in sola lettura (`get_catalogs`); non esiste un `quick_add` per le unità. Vedi `endpoint-mcp.md`.

## 5. Flusso endpoint

```mermaid
flowchart LR
    A[POST /unitsOfMeasures<br/>PUT /unitsOfMeasures/id] --> J{JWT valido}
    J -- no --> K[401]
    J -- sì --> B{Nome già presente}
    B -- sì --> C[409 ProblemDetails]
    B -- no --> D{Abbreviazione già presente}
    D -- sì --> C
    D -- no --> E[UnitsOfMeasureService]
    E --> F[DrRepository]
    F --> G[(DrNutrizioNinoContext)]
    G --> H[UnitOfMeasureExtensions → DTO]
    H --> I[200 OK]
```

```mermaid
flowchart LR
    A[DELETE /unitsOfMeasures/id] --> C{Unità referenziata da alimenti,<br/>nutrienti di alimento o come<br/>unità predefinita di un nutriente}
    C -- sì --> D[409 ProblemDetails]
    C -- no --> E[UnitsOfMeasureService → DrRepository]
    E --> F[(DrNutrizioNinoContext)]
    F --> G[200 OK / 404]
```

## 6. Test ed esempi

- Test: `CatalogWriteAuthorizationTest` copre `401` anonimo su `POST`, `PUT`, `DELETE`. Nessun test dedicato a `409` e `404`.
- Nessun file `.http` dedicato a questo gruppo.

---
*Revisione v1.3 — 2026-12-30 15:43 — claude-sonnet-5-6 — chi usa `UnitConversionService`, controllo di utilizzo nel diagramma della `DELETE`*
