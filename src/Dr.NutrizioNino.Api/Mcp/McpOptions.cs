namespace Dr.NutrizioNino.Api.Mcp;

/// <summary>Configurazione del server MCP locale (sezione <c>Mcp</c>). Senza <see cref="ApiKey"/> l'endpoint /mcp rifiuta ogni richiesta.</summary>
public sealed class McpOptions
{
    public const string SectionName = "Mcp";

    /// <summary>Lunghezza minima della chiave: sotto questa soglia l'avvio fallisce.</summary>
    public const int MinApiKeyLength = 32;

    /// <summary>Chiave attesa nell'header <c>X-Api-Key</c>.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Utente proprietario degli alimenti e delle marche creati via MCP; null = nessun proprietario.</summary>
    public Guid? OwnerId { get; set; }

    public bool IsEnabled => !string.IsNullOrWhiteSpace(ApiKey);
}
