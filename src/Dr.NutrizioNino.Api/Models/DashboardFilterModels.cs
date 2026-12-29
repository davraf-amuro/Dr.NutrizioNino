namespace Dr.NutrizioNino.Api.Models;

/// <summary>
/// Filtri di GET foods/dashboard. Valori della stessa lista in OR, filtri diversi in AND;
/// un filtro vuoto non restringe nulla.
/// </summary>
public sealed record FoodDashboardFilter(
    string? Name,
    IReadOnlyList<Guid> BrandIds,
    IReadOnlyList<Guid> CategoryIds,
    IReadOnlyList<Guid> SupermarketIds)
{
    /// <summary>Costruisce il filtro dalla query string: nome senza spazi ai bordi (vuoto = nessun filtro), liste mancanti = vuote.</summary>
    public static FoodDashboardFilter From(string? name, Guid[]? brandIds, Guid[]? categoryIds, Guid[]? supermarketIds) =>
        new(DashboardFilterText.Normalize(name), brandIds ?? [], categoryIds ?? [], supermarketIds ?? []);
}

/// <summary>Filtro di GET recipes/dashboard: nome parziale, vuoto = nessun filtro.</summary>
public sealed record RecipeDashboardFilter(string? Name)
{
    /// <summary>Costruisce il filtro dalla query string.</summary>
    public static RecipeDashboardFilter From(string? name) => new(DashboardFilterText.Normalize(name));
}

/// <summary>Pagina richiesta a un dashboard paginato: numero da 1 e righe per pagina.</summary>
public sealed record DashboardPage(int Page, int PageSize)
{
    /// <summary>Righe per pagina quando la query non le indica.</summary>
    public const int DefaultPageSize = 15;

    /// <summary>Costruisce la pagina dalla query string: mancante = pagina 1 da <see cref="DefaultPageSize"/> righe.</summary>
    public static DashboardPage From(int? page, int? pageSize) => new(page ?? 1, pageSize ?? DefaultPageSize);

    /// <summary>Righe da saltare per arrivare a questa pagina.</summary>
    public int Skip => (Page - 1) * PageSize;
}

internal static class DashboardFilterText
{
    /// <summary>Nome senza spazi ai bordi; vuoto o solo spazi = null.</summary>
    public static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
