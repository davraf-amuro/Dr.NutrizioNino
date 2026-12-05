namespace Dr.NutrizioNino.Api.Models;

/// <summary>
/// Token di un dispositivo (app Android) legato a un utente. Nel DB c'è solo lo SHA-256 del token:
/// il valore in chiaro si mostra una volta sola, alla generazione. Revocato = <see cref="RevokedAt"/> valorizzato.
/// </summary>
public class DeviceToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = null!;
    public byte[] TokenHash { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
}
