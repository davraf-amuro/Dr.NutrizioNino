namespace Dr.NutrizioNino.Api.Infrastructure;

/// <summary>
/// Parametri del retry sui guasti transitori di SQL Server (es. database ancora in ripristino dopo
/// un riavvio del servizio). Con il retry attivo, una transazione aperta a mano va eseguita dentro
/// <c>Database.CreateExecutionStrategy().ExecuteAsync(...)</c>, altrimenti EF solleva un'eccezione.
/// </summary>
public static class SqlResilience
{
    public const int MaxRetryCount = 6;

    public const int MaxRetryDelaySeconds = 30;
}
