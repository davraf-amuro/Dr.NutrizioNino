namespace Dr.NutrizioNino.Api.Helpers;

/// <summary>Giorno di calendario dell'utente: il server può girare in UTC (container), l'obiettivo vale per giorno locale.</summary>
public static class UserDay
{
    private const string TimeZoneId = "Europe/Rome";

    private static readonly TimeZoneInfo _timeZone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    /// <summary>Oggi nel fuso dell'utente.</summary>
    public static DateOnly Today(TimeProvider timeProvider) => FromUtc(timeProvider.GetUtcNow().UtcDateTime);

    /// <summary>Giorno locale di un istante UTC (anche letto da DB senza <see cref="DateTime.Kind"/>).</summary>
    public static DateOnly FromUtc(DateTime utc) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), _timeZone));
}
