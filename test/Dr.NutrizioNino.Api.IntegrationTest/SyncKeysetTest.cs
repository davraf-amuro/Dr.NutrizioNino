using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Validators;

namespace Dr.NutrizioNino.Api.IntegrationTest;

/// <summary>
/// Cursore keyset dei pull di sync: formato, parsing e validazione. La paginazione su DB reale è in
/// <see cref="SyncKeysetDatabaseTest"/>.
/// </summary>
[Trait("Category", "Unit")]
public class SyncKeysetTest
{
    private static readonly Guid _id = Guid.Parse("3f2b8c1e-0000-4000-8000-000000000001");

    [Fact]
    public void Format_UsesSevenDecimalsUtcAndLowercaseGuid()
    {
        var at = new DateTime(2026, 12, 5, 10, 30, 15, DateTimeKind.Unspecified).AddTicks(1234567 % 10_000_000);

        var cursor = SyncCursor.Format(at, Guid.Parse("3F2B8C1E-0000-4000-8000-00000000000A"));

        Assert.Equal("2026-12-05T10:30:15.1234567Z|3f2b8c1e-0000-4000-8000-00000000000a", cursor);
    }

    [Fact]
    public void FormatThenParse_RoundTripsTicksAndId()
    {
        var at = new DateTime(2026, 12, 5, 10, 30, 15, DateTimeKind.Utc).AddTicks(7);

        Assert.True(SyncCursor.TryParse(SyncCursor.Format(at, _id), out var parsed));

        Assert.Equal(at, parsed.UpdatedAtUtc);
        Assert.Equal(DateTimeKind.Utc, parsed.UpdatedAtUtc.Kind);
        Assert.Equal(_id, parsed.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("2026-12-05T10:30:15.1234567Z")]
    [InlineData("2026-12-05T10:30:15.1234567Z|")]
    [InlineData("2026-12-05T10:30:15.1234567Z|not-a-guid")]
    [InlineData("2026-12-05T10:30:15Z|3f2b8c1e-0000-4000-8000-000000000001")]
    [InlineData("2026-13-45T10:30:15.1234567Z|3f2b8c1e-0000-4000-8000-000000000001")]
    [InlineData("2026-12-05T10:30:15.1234567Z|3f2b8c1e-0000-4000-8000-000000000001|x")]
    public void TryParse_Malformed_ReturnsFalse(string value) => Assert.False(SyncCursor.TryParse(value, out _));

    [Fact]
    public void PullQuery_MalformedCursor_IsInvalid()
    {
        var result = new SyncPullQueryValidator().Validate(new SyncPullQuery(null, 0, "garbage"));

        Assert.False(result.IsValid);
        Assert.Contains("cursor", result.Errors.Keys);
    }

    [Fact]
    public void PullQuery_ValidCursor_IsValidAndParsed()
    {
        var query = new SyncPullQuery(null, 0, SyncCursor.Format(DateTime.UtcNow, _id));

        Assert.True(new SyncPullQueryValidator().Validate(query).IsValid);
        Assert.Equal(_id, query.CursorValue!.Value.Id);
    }

    [Fact]
    public void PullQuery_WithoutCursor_IsValidAndCursorIsNull()
    {
        var query = new SyncPullQuery(null, 0);

        Assert.True(new SyncPullQueryValidator().Validate(query).IsValid);
        Assert.Null(query.CursorValue);
    }

    [Fact]
    public void ServerTimeMargin_IsPositive() => Assert.True(SyncLimits.ServerTimeMarginSeconds > 0);
}
