using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;

namespace Dr.NutrizioNino.Api.IntegrationTest;

/// <summary>Margine del serverTime dei pull: logica pura con orologio fittizio, senza database.</summary>
[Trait("Category", "Unit")]
public sealed class SyncServerTimeTest
{
    [Fact]
    public void PullServerTime_IsNowMinusMargin()
    {
        var now = new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
        var service = new SyncService(null!, null!, null!, null!, null!, null!, new FixedTimeProvider(now), Microsoft.Extensions.Logging.Abstractions.NullLogger<SyncService>.Instance);

        Assert.Equal(now.UtcDateTime.AddSeconds(-SyncLimits.ServerTimeMarginSeconds), service.PullServerTime());
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
