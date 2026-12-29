namespace Dr.NutrizioNino.Api.Models;

/// <summary>Una pagina di risultati: righe della pagina, totale delle righe filtrate, pagina (da 1) e dimensione richieste.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);
