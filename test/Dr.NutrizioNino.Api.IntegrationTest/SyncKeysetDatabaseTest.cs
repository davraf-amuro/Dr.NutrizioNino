using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dr.NutrizioNino.Api.IntegrationTest;

/// <summary>
/// Paginazione keyset dei pull su SQL Server reale: crea un database temporaneo (EnsureCreated), lo elimina a fine
/// test. Se SQL Server locale non è raggiungibile i test escono senza verificare nulla (esito "verde" vuoto, dichiarato):
/// non toccano mai il database applicativo.
/// </summary>
public sealed class SyncKeysetDatabaseTest : IAsyncLifetime
{
    private const string ServerConnection = "Server=localhost;Integrated Security=true;TrustServerCertificate=true;Encrypt=true;Connect Timeout=5";

    private readonly string _databaseName = $"DrNutrizioNino_KeysetTest_{Guid.NewGuid():N}";
    private readonly List<string> _sql = [];
    private bool _available;

    private string DatabaseConnection => $"{ServerConnection};Database={_databaseName}";

    Task IAsyncLifetime.InitializeAsync() => InitializeCoreAsync();

    Task IAsyncLifetime.DisposeAsync() => DropAsync();

    private async Task InitializeCoreAsync()
    {
        try
        {
            await using var context = NewContext();
            await context.Database.EnsureCreatedAsync();
            _available = true;
        }
        catch (SqlException)
        {
            _available = false;
        }
    }

    private async Task DropAsync()
    {
        if (!_available)
        {
            return;
        }

        SqlConnection.ClearAllPools();
        await using var connection = new SqlConnection(ServerConnection);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_databaseName}];";
        await command.ExecuteNonQueryAsync();
    }

    private DrNutrizioNinoContext NewContext()
    {
        var options = new DbContextOptionsBuilder<DrNutrizioNinoContext>()
            .UseSqlServer(DatabaseConnection)
            .AddInterceptors(new SyncTimestampInterceptor())
            .LogTo(_sql.Add, Microsoft.Extensions.Logging.LogLevel.Information)
            .Options;
        return new DrNutrizioNinoContext(options, NullLoggerFactory.Instance);
    }

    private static readonly DateTime _t0 = new(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);

    // 5 alimenti: due condividono lo stesso UpdatedAt per esercitare lo spareggio sull'Id
    private async Task<List<Guid>> SeedFoodsAsync()
    {
        await using var context = NewContext();
        var unit = new UnitOfMeasure { Id = Guid.NewGuid(), Name = "grammo", Abbreviation = "g" };
        context.UnitsOfMeasures!.Add(unit);
        var ids = new List<Guid>();
        for (var i = 0; i < 5; i++)
        {
            var id = Guid.NewGuid();
            ids.Add(id);
            context.Foods!.Add(new Food { Id = id, Name = $"Alimento {i}", Barcode = string.Empty, Quantity = 100, UnitOfMeasureId = unit.Id });
        }

        await context.SaveChangesAsync();

        // Timestamp deterministici: gli ultimi due alimenti hanno lo stesso UpdatedAt
        var stamps = new[] { 0, 1, 2, 3, 3 };
        for (var i = 0; i < ids.Count; i++)
        {
            var at = _t0.AddMinutes(stamps[i]);
            var id = ids[i];
            await context.Foods!.Where(f => f.Id == id).ExecuteUpdateAsync(s => s.SetProperty(f => f.UpdatedAt, at));
        }

        return ids;
    }

    [Fact]
    public async Task Keyset_RowModifiedBetweenPages_DoesNotSkipAnyRowAsync()
    {
        if (!_available)
        {
            return;
        }

        var ids = await SeedFoodsAsync();
        var seen = new HashSet<Guid>();
        string? cursor = null;
        var modified = false;
        var pages = 0;
        bool hasMore;
        do
        {
            await using var context = NewContext();
            var repository = new DrRepository(context);
            var parsed = SyncCursor.TryParse(cursor, out var c) ? c : (SyncCursor?)null;
            var (items, more, next) = await repository.GetSyncFoodsPageAsync(null, 0, parsed, pageSize: 2);
            hasMore = more;
            pages++;

            foreach (var item in items)
            {
                seen.Add(item.Id);
            }

            Assert.Equal(more, next is not null);

            if (!modified && items.Count > 0)
            {
                // Modifica concorrente dopo la prima pagina: la prima riga già letta torna in fondo all'ordine.
                // Con l'offset (Skip) le righe successive scalerebbero di una posizione e una andrebbe persa.
                var first = items[0].Id;
                await using var writer = NewContext();
                var food = await writer.Foods!.FirstAsync(f => f.Id == first);
                food.Name += " (modificato)";
                await writer.SaveChangesAsync();
                modified = true;
            }

            cursor = next;
        }
        while (hasMore && pages < 20);

        Assert.True(modified);
        Assert.Equal(ids.Order(), seen.Order());
    }

    [Fact]
    public async Task Keyset_TiedUpdatedAt_AreOrderedByIdAndNeverRepeatedAsync()
    {
        if (!_available)
        {
            return;
        }

        var ids = await SeedFoodsAsync();
        var collected = new List<Guid>();
        string? cursor = null;
        bool hasMore;
        do
        {
            await using var context = NewContext();
            var repository = new DrRepository(context);
            var parsed = SyncCursor.TryParse(cursor, out var c) ? c : (SyncCursor?)null;
            var (items, more, next) = await repository.GetSyncFoodsPageAsync(null, 0, parsed, pageSize: 1);
            collected.AddRange(items.Select(i => i.Id));
            hasMore = more;
            cursor = next;
        }
        while (hasMore && collected.Count < 20);

        Assert.Equal(ids.Count, collected.Count);
        Assert.Equal(ids.Order(), collected.Order());
        Assert.Equal(collected.Count, collected.Distinct().Count());
    }

    [Fact]
    public async Task Keyset_GuidComparisonIsTranslatedToSqlAsync()
    {
        if (!_available)
        {
            return;
        }

        await SeedFoodsAsync();
        _sql.Clear();
        await using var context = NewContext();
        var repository = new DrRepository(context);
        var cursor = new SyncCursor(_t0, Guid.NewGuid());

        await repository.GetSyncFoodsPageAsync(null, 0, cursor, pageSize: 2);

        // Il confronto sull'Id è nel WHERE inviato a SQL Server, non valutato lato client
        Assert.Contains(_sql, line => line.Contains("[f].[Id] >", StringComparison.Ordinal) && line.Contains("[f].[UpdatedAt] >", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Keyset_NextCursor_IsNullOnLastPageAndFormattedOtherwiseAsync()
    {
        if (!_available)
        {
            return;
        }

        await SeedFoodsAsync();
        await using var context = NewContext();
        var repository = new DrRepository(context);

        var (_, hasMore, next) = await repository.GetSyncFoodsPageAsync(null, 0, null, pageSize: 2);
        Assert.True(hasMore);
        Assert.True(SyncCursor.TryParse(next, out _));

        var (_, lastHasMore, lastNext) = await repository.GetSyncFoodsPageAsync(null, 0, null);
        Assert.False(lastHasMore);
        Assert.Null(lastNext);
    }

    [Fact]
    public async Task PullServerTime_IsNowMinusMarginAsync()
    {
        if (!_available)
        {
            return;
        }

        var now = new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
        await using var context = NewContext();
        var service = new SyncService(new DrRepository(context), null!, null!, null!, null!, null!, new FixedTimeProvider(now), NullLogger<SyncService>.Instance);

        var page = await service.GetFoodsAsync(Guid.NewGuid(), null, 0, null, CancellationToken.None);

        Assert.Equal(now.UtcDateTime.AddSeconds(-SyncLimits.ServerTimeMarginSeconds), page.ServerTime);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
