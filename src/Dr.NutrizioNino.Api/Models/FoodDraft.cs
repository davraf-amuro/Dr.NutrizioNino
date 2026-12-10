using System.ComponentModel;
using Dr.NutrizioNino.Models.Dto;

namespace Dr.NutrizioNino.Api.Models;

/// <summary>Base su cui sono espressi i valori dell'etichetta.</summary>
public static class NutrientBasis
{
    public const string Per100 = "per100";
    public const string PerServing = "perServing";
}

/// <summary>Unità di riferimento dell'alimento: i valori si salvano sempre per 100 di questa unità.</summary>
public static class FoodReferenceUnit
{
    public const string Grams = "g";
    public const string Milliliters = "ml";
}

/// <summary>Un valore nutrizionale così come stampato sull'etichetta.</summary>
public sealed class FoodDraftNutrient
{
    [Description("Nutrient as written on the label, or its catalog name or id (e.g. 'Grassi', 'di cui zuccheri', 'Sodio (Na)'). Resolved against catalog names and aliases from get_catalogs.")]
    public string Nutrient { get; init; } = string.Empty;

    [Description("Value exactly as printed on the label, on the basis declared in the draft (per 100 or per serving). Never pre-convert.")]
    public decimal Value { get; init; }

    [Description("Unit as printed: g, mg, mcg (or µg), kcal, kJ.")]
    public string Unit { get; init; } = string.Empty;

    [Description("True when the value is hard to read or ambiguous: it is flagged in the summary for the user to check. Do not guess silently.")]
    public bool Uncertain { get; init; }
}

/// <summary>Misura casalinga indicata nella bozza (es. "misurino" = 30 g), da creare sull'alimento.</summary>
public sealed class FoodDraftMeasure
{
    [Description("Household measure name, 1-50 characters (e.g. 'misurino', 'cucchiaio raso', 'fetta'). Unique per food.")]
    public string Name { get; init; } = string.Empty;

    [Description("Grams (or ml for a food in ml) of ONE such measure, greater than 0 and at most 5000 (e.g. 30 for 'misurino = 30 g').")]
    public decimal Grams { get; init; }
}

/// <summary>Bozza di un alimento letta da una o più foto. In aggiornamento, un campo null lascia il valore attuale.</summary>
public sealed class FoodDraft
{
    [Description("Product name, max 50 characters (e.g. 'Fette biscottate integrali'). Required for a new food; null on update keeps the current name.")]
    public string? Name { get; init; }

    [Description("Reference unit of the food: 'g' (solids, default for new foods) or 'ml' (liquids). Values are stored per 100 of this unit.")]
    public string? ReferenceUnit { get; init; }

    [Description("Basis of the label values: 'per100' (per 100 g/ml) or 'perServing' (then servingSize is required). Required when nutrients are given. Prefer the per-100 column when the label has both.")]
    public string? Basis { get; init; }

    [Description("Serving size in the reference unit (e.g. 30 for a 30 g serving). Only with basis 'perServing'.")]
    public decimal? ServingSize { get; init; }

    [Description("Nutrition values as printed. On update only the listed nutrients change, the others keep their current value.")]
    public IList<FoodDraftNutrient>? Nutrients { get; init; }

    [Description("Optional household measures to add to the food (e.g. a printed '1 misurino = 30 g'). Existing measures are never removed; a name already present is skipped with a note. With basis 'perServing' the label serving is proposed automatically as the measure 'porzione (etichetta)' = servingSize, unless a listed measure already has that weight.")]
    public IList<FoodDraftMeasure>? Measures { get; init; }

    [Description("Brand id from get_catalogs or quick_add_brand. Null keeps the current brand (none for a new food).")]
    public Guid? BrandId { get; init; }

    [Description("EAN barcode digits, max 50 characters, if readable.")]
    public string? Barcode { get; init; }

    [Description("Category ids from get_catalogs. On update the list replaces the current one; null keeps it.")]
    public IList<Guid>? CategoryIds { get; init; }

    [Description("Supermarket ids from get_catalogs. On update the list replaces the current one; null keeps it.")]
    public IList<Guid>? SupermarketIds { get; init; }
}

/// <summary>Riga del riepilogo: valore normalizzato per 100 e valore originale dell'etichetta.</summary>
public sealed record FoodDraftNutrientLine(string Nutrient, decimal Per100, string Unit, string? FromLabel, bool Uncertain);

/// <summary>
/// Misura nel riepilogo: in get_food è una misura salvata (Origin "saved"); in preview_food è una misura che verrà
/// creata (Origin "draft" = indicata nella bozza, "label" = porzione dell'etichetta proposta). Note valorizzata se
/// la misura non verrà creata (es. nome già presente).
/// </summary>
public sealed record FoodDraftMeasureLine(string Name, decimal Grams, string Origin, string? Note = null);

/// <summary>Riepilogo da mostrare all'utente prima del salvataggio, nell'ordine della scheda web.</summary>
public sealed record FoodDraftPreview(
    Guid? FoodId,
    string Name,
    string Reference,
    string? Brand,
    string? Barcode,
    IList<string> Categories,
    IList<string> Supermarkets,
    IList<FoodDraftNutrientLine> Nutrients,
    IList<string> Warnings,
    IList<FoodSuggestionDto> SimilarFoods,
    string? ConfirmationToken,
    IList<FoodWarning>? Issues = null,
    IList<FoodIssueSummary>? OpenIssues = null,
    IList<FoodDraftMeasureLine>? Measures = null);

/// <summary>Esito di un salvataggio via MCP.</summary>
public sealed record FoodSaveResult(
    Guid FoodId,
    string Name,
    string Message,
    IList<FoodIssueSummary> Issues,
    IList<PortionMeasureDto>? Measures = null,
    IList<string>? MeasureWarnings = null);

/// <summary>Nutriente del catalogo con unità di salvataggio e alias da etichetta.</summary>
public sealed record CatalogNutrient(Guid Id, string Name, string Unit, IList<string> Aliases);

/// <summary>Tutti i cataloghi utili alla compilazione di una bozza, in una sola risposta.</summary>
public sealed record FoodCatalogs(
    IList<CatalogNutrient> Nutrients,
    IList<UnitOfMeasureDto> Units,
    IList<BrandDto> Brands,
    IList<CategoryDto> Categories,
    IList<SupermarketDto> Supermarkets);

/// <summary>Esito di quick_add_brand.</summary>
public sealed record QuickBrandResult(Guid Id, string Name, bool Created);

/// <summary>Errore di dominio della bozza: il messaggio è destinato al modello e all'utente.</summary>
public sealed class FoodDraftException(string message) : Exception(message);

/// <summary>Esito di quick_add_supermarket.</summary>
public sealed record QuickSupermarketResult(Guid Id, string Name, bool Created);

/// <summary>Dettaglio ricetta per i tool MCP: i campi di <see cref="RecipeDetailDto"/> più le misure casalinghe.</summary>
public sealed record McpRecipeDetail(
    Guid Id,
    string Name,
    decimal WeightGrams,
    IList<RecipeDetailIngredientDto> Ingredients,
    IList<RecipeDetailNutrientDto> Nutrients,
    int UsageCount,
    decimal? CookedWeightGrams,
    IList<PortionMeasureDto> Measures)
{
    public static McpRecipeDetail From(RecipeDetailDto d, IList<PortionMeasureDto> measures) =>
        new(d.Id, d.Name, d.WeightGrams, d.Ingredients, d.Nutrients, d.UsageCount, d.CookedWeightGrams, measures);
}
