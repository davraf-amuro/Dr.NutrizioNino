namespace Dr.NutrizioNino.Api.ServiceAuth;

/// <summary>
/// Configurazione dell'accesso di servizio (sezione <c>Service</c>): la chiave che dr-photodrop invia in
/// <c>X-Service-Key</c> e l'utente a cui vanno le voci di diario registrate dal servizio.
/// Senza chiave o senza utente gli endpoint <c>service/*</c> rispondono 401.
/// </summary>
public sealed class ServiceOptions
{
    public const string SectionName = "Service";

    /// <summary>Lunghezza minima della chiave: sotto questa soglia l'avvio fallisce.</summary>
    public const int MinApiKeyLength = 32;

    /// <summary>Chiave attesa nell'header <c>X-Service-Key</c>.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Utente (AspNetUsers.Id) proprietario delle voci di diario del servizio.</summary>
    public Guid? OwnerId { get; set; }

    public bool IsEnabled => !string.IsNullOrWhiteSpace(ApiKey) && OwnerId.HasValue && OwnerId.Value != Guid.Empty;
}
