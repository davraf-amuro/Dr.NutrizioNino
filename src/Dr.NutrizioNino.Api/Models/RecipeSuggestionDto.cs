namespace Dr.NutrizioNino.Api.Models;

/// <summary>Ricetta con nome simile alla ricerca, restituita da find_similar_recipes.</summary>
public record RecipeSuggestionDto(Guid Id, string Name, decimal WeightGrams);
