namespace Dr.NutrizioNino.Models.Dto.Auth;

/// <summary>Intervallo indicativo di date verso il peso ideale.</summary>
public record WeightForecastDto(DateOnly Earliest, DateOnly Latest);
