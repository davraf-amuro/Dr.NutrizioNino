namespace Dr.NutrizioNino.Models.Dto;

/// <summary>Range corretto di ogni voce (kcal o grammi); null se la voce non ha un obiettivo.</summary>
public record TargetRangesDto(
    TargetRangeDto? Kcal,
    TargetRangeDto? Carbs,
    TargetRangeDto? Protein,
    TargetRangeDto? Fiber,
    TargetRangeDto? Fat);
