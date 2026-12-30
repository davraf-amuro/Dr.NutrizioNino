namespace Dr.NutrizioNino.Models.Dto.Auth;

/// <summary>Pesata rapida: gli altri dati si copiano dall'ultima misurazione.</summary>
public record AddWeightRequest(decimal? WeightKg);
