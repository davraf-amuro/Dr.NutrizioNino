namespace Dr.NutrizioNino.Api.Models;

/// <summary>Misura casalinga di un alimento o di una ricetta: <see cref="Grams"/> grammi per una misura.</summary>
public sealed record PortionMeasureDto(Guid Id, string Name, decimal Grams, int DisplayOrder);

/// <summary>Corpo di POST/PUT delle misure. <see cref="DisplayOrder"/> assente = 0.</summary>
public sealed record PortionMeasureRequest(string Name, decimal Grams, int DisplayOrder = 0);

/// <summary>Esito di un'operazione sulle misure, tradotto in HTTP dall'endpoint.</summary>
public enum PortionMeasureStatus
{
    Ok,
    NotFound,
    Forbidden,
    DuplicateName,
}

/// <summary>Esito con la misura (valorizzata solo con <see cref="PortionMeasureStatus.Ok"/> nelle scritture).</summary>
public sealed record PortionMeasureResult(PortionMeasureStatus Status, PortionMeasureDto? Measure = null);
