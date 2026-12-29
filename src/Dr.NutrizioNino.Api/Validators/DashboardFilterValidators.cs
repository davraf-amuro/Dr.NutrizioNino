using Dr.NutrizioNino.Api.Models;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>Limiti comuni dei filtri dei dashboard di alimenti e ricette.</summary>
public static class DashboardFilterLimits
{
    /// <summary>Lunghezza massima del nome cercato: la stessa della colonna <c>Foods.Name</c> (ricette comprese).</summary>
    public const int MaxNameLength = 50;

    /// <summary>Id massimi per lista di filtro (marche, categorie, supermercati).</summary>
    public const int MaxIdsPerList = 50;

    internal static void AddIfNameTooLong(Dictionary<string, string[]> errors, string? name)
    {
        if (name is not null && name.Length > MaxNameLength)
        {
            errors["name"] = [$"name cannot exceed {MaxNameLength} characters."];
        }
    }

    internal static void AddIfTooManyIds(Dictionary<string, string[]> errors, string field, IReadOnlyList<Guid> ids)
    {
        if (ids.Count > MaxIdsPerList)
        {
            errors[field] = [$"{field} cannot contain more than {MaxIdsPerList} values."];
        }
    }
}

/// <summary>Valida i filtri di GET foods/dashboard: lunghezza del nome e numero di id per lista.</summary>
public sealed class FoodDashboardFilterValidator : IValidator<FoodDashboardFilter>
{
    public ValidationResult Validate(FoodDashboardFilter input)
    {
        var errors = new Dictionary<string, string[]>();

        DashboardFilterLimits.AddIfNameTooLong(errors, input.Name);
        DashboardFilterLimits.AddIfTooManyIds(errors, "brandIds", input.BrandIds);
        DashboardFilterLimits.AddIfTooManyIds(errors, "categoryIds", input.CategoryIds);
        DashboardFilterLimits.AddIfTooManyIds(errors, "supermarketIds", input.SupermarketIds);

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }
}

/// <summary>Valida il filtro di GET recipes/dashboard: lunghezza del nome.</summary>
public sealed class RecipeDashboardFilterValidator : IValidator<RecipeDashboardFilter>
{
    public ValidationResult Validate(RecipeDashboardFilter input)
    {
        var errors = new Dictionary<string, string[]>();

        DashboardFilterLimits.AddIfNameTooLong(errors, input.Name);

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }
}
