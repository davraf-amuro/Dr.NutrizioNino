using Dr.NutrizioNino.Models.Dto;

namespace Dr.NutrizioNino.Api.Models;

/// <summary>Argomenti del tool MCP create_recipe: nome, ingredienti (alimento + grammi) e peso finale facoltativo.</summary>
public record McpCreateRecipeRequest(string Name, IList<RecipeIngredientDto> Ingredients, decimal? CookedWeightGrams);

/// <summary>Ricetta con nome simile alla ricerca, restituita da find_similar_recipes.</summary>
public record RecipeSuggestionDto(Guid Id, string Name, decimal WeightGrams);
