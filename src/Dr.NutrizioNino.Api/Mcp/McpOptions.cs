namespace Dr.NutrizioNino.Api.Mcp;

/// <summary>Configurazione del server MCP locale (sezione <c>Mcp</c>). Senza <see cref="ApiKey"/> l'endpoint /mcp rifiuta ogni richiesta.</summary>
public sealed class McpOptions
{
    public const string SectionName = "Mcp";

    /// <summary>Percorso dell'endpoint MCP.</summary>
    public const string EndpointPath = "/mcp";

    /// <summary>Lunghezza minima della chiave: sotto questa soglia l'avvio fallisce.</summary>
    public const int MinApiKeyLength = 32;

    /// <summary>Chiave attesa nell'header <c>X-Api-Key</c>.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Utente proprietario di alimenti, marche e ricette creati via MCP; null = nessun proprietario.</summary>
    public Guid? OwnerId { get; set; }

    /// <summary>
    /// Unica porta su cui risponde l'endpoint MCP (vedi <see cref="McpPortMiddleware"/>); null = tutte.
    /// Nel container è una porta interna pubblicata solo su 127.0.0.1.
    /// </summary>
    public int? Port { get; set; }

    public bool IsEnabled => !string.IsNullOrWhiteSpace(ApiKey);
}
