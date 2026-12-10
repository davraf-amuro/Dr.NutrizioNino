namespace Dr.NutrizioNino.Api.Models;

/// <summary>Corpo di POST foods/extract-nutrients: immagine dell'etichetta in base64 e provider LLM scelto.</summary>
public sealed record ExtractNutrientsRequest(string Base64Image, string ProviderKey, string MediaType = "image/jpeg");
