namespace Dr.NutrizioNino.Api.Models;

/// <summary>Ritmi ammessi e relativo deficit.</summary>
public static class EnergyPace
{
    public const string Slow = "slow";
    public const string Standard = "standard";
    public const string Fast = "fast";

    /// <summary>Deficit in percentuale del dispendio, null se il ritmo non è ammesso.</summary>
    public static int? DeficitPct(string? pace) => pace switch
    {
        Slow => 10,
        Standard => 20,
        Fast => 25,
        _ => null
    };
}
