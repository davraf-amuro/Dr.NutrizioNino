using Dr.NutrizioNino.Models.Dto;

namespace Dr.NutrizioNino.Api.Models;

/// <summary>Corpo del PUT di una ricetta: nome e lista completa degli ingredienti, che sostituisce quella attuale.</summary>
public record UpdateRecipeRequest(string Name, IList<RecipeIngredientDto> Ingredients);
