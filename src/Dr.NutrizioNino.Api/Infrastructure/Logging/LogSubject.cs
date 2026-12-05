namespace Dr.NutrizioNino.Api.Infrastructure.Logging;

/// <summary>Apre lo scope del soggetto del log: ogni evento scritto dentro porta la proprietà <c>Subject</c> (<c>Campo=valore</c>).</summary>
internal static class LogSubject
{
    /// <summary>Nome fisso della proprietà strutturata.</summary>
    public const string PropertyName = "Subject";

    /// <summary>Campo del soggetto per i flussi di sincronizzazione: l'utente del token del dispositivo.</summary>
    public const string UserIdField = "UserId";

    /// <summary>Apre lo scope; il chiamante lo chiude con <c>using</c> all'uscita del flusso.</summary>
    public static IDisposable? Begin(ILogger logger, string field, object value) =>
        logger.BeginScope(new Dictionary<string, object> { [PropertyName] = $"{field}={value}" });
}
