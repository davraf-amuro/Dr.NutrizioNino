using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace Dr.NutrizioNino.Api.DeviceAuth;

/// <summary>Generazione e hash dei token dei dispositivi: nel DB si conserva solo lo SHA-256, mai il token in chiaro.</summary>
public static class DeviceTokenHasher
{
    /// <summary>Byte casuali del token (256 bit).</summary>
    private const int TokenBytes = 32;

    /// <summary>Lunghezza massima accettata per il token ricevuto: oltre, l'header non può essere valido.</summary>
    public const int MaxTokenLength = 128;

    /// <summary>Genera un token casuale in Base64Url (43 caratteri), adatto a un header HTTP.</summary>
    public static string GenerateToken() =>
        WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(TokenBytes));

    /// <summary>SHA-256 (32 byte) del token, come salvato in DeviceTokens.TokenHash.</summary>
    public static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}
