namespace Dr.NutrizioNino.Models.Dto;

/// <summary>
/// Nuova ricetta. <paramref name="CookedWeightGrams"/> è il peso finale dopo la cottura, facoltativo:
/// cambia i valori per 100 g, non i nutrienti totali.
/// </summary>
public record CreateRecipeDto(string Name, IList<RecipeIngredientDto> Ingredients, decimal? CookedWeightGrams = null);
