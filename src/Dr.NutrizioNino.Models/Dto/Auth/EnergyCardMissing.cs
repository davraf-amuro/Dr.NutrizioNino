namespace Dr.NutrizioNino.Models.Dto.Auth;

/// <summary>Codici di <see cref="EnergyCardStateDto.Missing"/>.</summary>
public static class EnergyCardMissing
{
    public const string Measurement = "Measurement";
    public const string WeightKg = "WeightKg";
    public const string IdealWeightKg = "IdealWeightKg";
    public const string HeightCm = "HeightCm";
    public const string Sex = "Sex";
    public const string Activity = "Activity";
    public const string BirthDate = "BirthDate";

    /// <summary>Data di nascita presente ma età fuori dall'intervallo per adulti.</summary>
    public const string AgeNotSupported = "AgeNotSupported";
}
