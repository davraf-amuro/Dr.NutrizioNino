namespace Dr.NutrizioNino.Models.Dto;

public record RecipeDetailNutrientDto(
    Guid NutrientId,
    string Name,
    int PositionOrder,
    Guid UnitOfMeasureId,
    decimal Quantity
);

public record RecipeDetailIngredientDto(
    Guid FoodId,
    string FoodName,
    decimal QuantityGrams
);

/// <summary>Dettaglio ricetta. WeightGrams è il peso effettivo: CookedWeightGrams se presente, altrimenti la somma degli ingredienti; dopo un riscalamento è il peso della porzione.</summary>
public record RecipeDetailDto(
    Guid Id,
    string Name,
    decimal WeightGrams,
    IList<RecipeDetailIngredientDto> Ingredients,
    IList<RecipeDetailNutrientDto> Nutrients,
    int UsageCount = 0,
    decimal? CookedWeightGrams = null
);

public record RescaleRecipeRequest(decimal WeightGrams, bool Recalculate = false);
