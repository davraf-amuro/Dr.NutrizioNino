namespace Dr.NutrizioNino.Models.Dto;

/// <summary>Estremi del range; <c>Max</c> null = solo minimo.</summary>
public record TargetRangeDto(decimal Min, decimal? Max);
