namespace Dr.NutrizioNino.Api.IntegrationTest;

/// <summary>Orologio fermo per i test della scheda energetica e dello storico dell'obiettivo.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
