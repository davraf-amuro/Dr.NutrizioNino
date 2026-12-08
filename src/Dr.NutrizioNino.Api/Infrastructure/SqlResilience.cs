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

    /// <summary>
    /// Limite per il controllo di stato e l'inizializzazione all'avvio: devono rispondere subito
    /// "non pronto" invece di aspettare tutti i tentativi.
    /// </summary>
    public const int ProbeTimeoutSeconds = 15;

    // Server irraggiungibile (es. servizio SQL fermo): EF non li considera transitori.
    // Da Linux il numero è 0, generico: vengono ritentati anche altri errori di rete senza codice.
    private const int ServerUnreachableFromLinux = 0;

    private const int ConnectionRefusedFromWindows = 1225;

    public static IReadOnlyList<int> AdditionalTransientErrorNumbers { get; } =
        [ServerUnreachableFromLinux, ConnectionRefusedFromWindows];
}
