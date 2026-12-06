using Dr.NutrizioNino.Models.Dto;

namespace Dr.NutrizioNino.Api.Models;

/// <summary>
/// Corpo del PUT di una ricetta: nome, lista completa degli ingredienti e peso cotto, che sostituiscono quelli attuali.
/// Peso cotto assente o null = rimosso.
/// </summary>
public record UpdateRecipeRequest(string Name, IList<RecipeIngredientDto> Ingredients, decimal? CookedWeightGrams = null);
