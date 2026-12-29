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

internal static class DashboardFilterText
{
    /// <summary>Nome senza spazi ai bordi; vuoto o solo spazi = null.</summary>
    public static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
