using Dr.NutrizioNino.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Dr.NutrizioNino.Api.Infrastructure;

public partial class DrRepository
{
    /// <summary>Numero di token non revocati dell'utente.</summary>
    public async Task<int> CountActiveDeviceTokensAsync(Guid userId, CancellationToken ct = default) =>
        await drContext.DeviceTokens!
            .AsNoTracking()
            .CountAsync(t => t.UserId == userId && t.RevokedAt == null, ct)
            .ConfigureAwait(false);

    /// <summary>Salva un nuovo token (solo l'hash).</summary>
    public async Task AddDeviceTokenAsync(DeviceToken token, CancellationToken ct = default)
    {
        drContext.DeviceTokens!.Add(token);
        await drContext.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    /// <summary>Dispositivi dell'utente (anche revocati), dal più recente. Mai l'hash. Date in UTC.</summary>
    public async Task<IList<DeviceTokenDto>> GetDeviceTokensAsync(Guid userId, CancellationToken ct = default)
    {
        var rows = await drContext.DeviceTokens!
            .AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new DeviceTokenDto(t.Id, t.Name, t.CreatedAt, t.LastUsedAt, t.RevokedAt))
            .ToListAsync(ct)
            .ConfigureAwait(false);

        // datetime2 torna con Kind Unspecified: nel contratto è UTC e va serializzato con il suffisso Z
        return rows
            .Select(d => d with
            {
                CreatedAt = DateTime.SpecifyKind(d.CreatedAt, DateTimeKind.Utc),
                LastUsedAt = d.LastUsedAt is { } used ? DateTime.SpecifyKind(used, DateTimeKind.Utc) : null,
                RevokedAt = d.RevokedAt is { } revoked ? DateTime.SpecifyKind(revoked, DateTimeKind.Utc) : null,
            })
            .ToList();
    }

    /// <summary>Revoca il token dell'utente; false se non esiste o non è suo. Revocare due volte è innocuo.</summary>
    public async Task<bool> RevokeDeviceTokenAsync(Guid id, Guid userId, DateTime now, CancellationToken ct = default)
    {
        var token = await drContext.DeviceTokens!
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId, ct)
            .ConfigureAwait(false);
        if (token is null)
        {
            return false;
        }

        if (token.RevokedAt is null)
        {
            token.RevokedAt = now;
            await drContext.SaveChangesAsync(ct).ConfigureAwait(false);
        }

        return true;
    }
}
