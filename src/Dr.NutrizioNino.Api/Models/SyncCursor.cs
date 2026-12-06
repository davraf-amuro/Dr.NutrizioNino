using System.Globalization;

namespace Dr.NutrizioNino.Api.Models;

/// <summary>
/// Cursore keyset dei pull di sync: posizione dell'ultima riga ricevuta nell'ordine (UpdatedAt, Id).
/// Formato testuale: <c>yyyy-MM-ddTHH:mm:ss.fffffffZ|id</c> (UTC, 7 decimali come datetime2; id Guid formato D minuscolo).
/// </summary>
public readonly record struct SyncCursor(DateTime UpdatedAtUtc, Guid Id)
{
    private const string TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'";
    private const char Separator = '|';

    /// <summary>Scrive il cursore; <paramref name="updatedAt"/> è UTC (anche con Kind Unspecified, come arriva da datetime2).</summary>
    public static string Format(DateTime updatedAt, Guid id) =>
        $"{DateTime.SpecifyKind(updatedAt, DateTimeKind.Utc).ToString(TimestampFormat, CultureInfo.InvariantCulture)}{Separator}{id:D}";

    /// <summary>Interpreta un cursore; false se la forma non è esattamente quella prodotta da <see cref="Format"/>.</summary>
    public static bool TryParse(string? value, out SyncCursor cursor)
    {
        cursor = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var parts = value.Split(Separator);
        if (parts.Length != 2
            || !DateTime.TryParseExact(parts[0], TimestampFormat, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var updatedAt)
            || !Guid.TryParseExact(parts[1], "D", out var id))
        {
            return false;
        }

        cursor = new SyncCursor(DateTime.SpecifyKind(updatedAt, DateTimeKind.Utc), id);
        return true;
    }
}
