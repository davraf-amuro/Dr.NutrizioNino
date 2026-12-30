namespace Dr.NutrizioNino.Models.Dto.Auth;

/// <summary>Ultima scheda (null se mai calcolata) e dati che mancano all'ultima misurazione per calcolarne una nuova.</summary>
public record EnergyCardStateDto(EnergyCardDto? Card, IReadOnlyList<string> Missing);
