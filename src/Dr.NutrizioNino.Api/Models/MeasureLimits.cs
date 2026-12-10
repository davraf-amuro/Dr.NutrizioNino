namespace Dr.NutrizioNino.Api.Models;

/// <summary>
/// Limiti di dominio di misure e quantità del diario: fonte unica per validatori, servizi e descrizioni.
/// La lunghezza del nome di una misura è <see cref="Infrastructure.Models.Configurations.PortionMeasureConfiguration.NameMaxLength"/>.
/// </summary>
public static class MeasureLimits
{
    /// <summary>Grammi massimi di una misura o di una voce di diario (0 &lt; g &le; max).</summary>
    public const decimal MaxGrams = 5000m;

    /// <summary>Quantità massima di misure in una voce di diario (0 &lt; q &le; max).</summary>
    public const decimal MaxMeasureQuantity = 100m;
}
