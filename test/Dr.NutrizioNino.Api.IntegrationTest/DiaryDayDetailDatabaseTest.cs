using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace Dr.NutrizioNino.Api.IntegrationTest;

/// <summary>
/// Dettaglio del giorno del diario (GET diary/day) su SQL Server reale: database temporaneo creato da
/// EnsureCreated ed eliminato a fine test. Senza SQL Server locale i test escono verdi e scrivono il motivo nell'output.
/// </summary>
public sealed class DiaryDayDetailDatabaseTest(ITestOutputHelper output) : IAsyncLifetime
{
    private const string ServerConnection = "Server=localhost;Integrated Security=true;TrustServerCertificate=true;Encrypt=true;Connect Timeout=5";
    private static readonly DateOnly _day1 = new(2026, 12, 1);
    private static readonly DateOnly _emptyDay = new(2026, 12, 3);

    private readonly string _databaseName = $"DrNutrizioNino_DiaryDayDetailTest_{Guid.NewGuid():N}";
    private bool _available;

    private string DatabaseConnection => $"{ServerConnection};Database={_databaseName}";

    async Task IAsyncLifetime.InitializeAsync()
    {
        try
        {
            await using var context = NewContext();
            await context.Database.EnsureCreatedAsync();

            // EnsureCreated non crea la vista: stessa definizione dello script schema-migrations/2026-12-10_portion-measures-diary-snapshot.sql
            await context.Database.ExecuteSqlRawAsync(
                """
                CREATE VIEW vw_DiaryDailyTotals AS
                SELECT d.UserId, CAST(d.EatenAt AS DATE) AS [Day], n.NutrientId, SUM(n.Quantity) AS Total
                FROM FoodDiaryEntries d
                JOIN DiaryEntryNutrients n ON n.EntryId = d.Id
                WHERE d.IsDeleted = 0
                GROUP BY d.UserId, CAST(d.EatenAt AS DATE), n.NutrientId
                """);
            _available = true;
        }
        catch (SqlException)
        {
            _available = false;
        }
    }

    async Task IAsyncLifetime.DisposeAsync()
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
            .Options;
        return new DrNutrizioNinoContext(options, NullLoggerFactory.Instance);
    }

    private bool IsUnavailable()
    {
        if (!_available)
        {
            output.WriteLine("SALTATO: SQL Server locale non raggiungibile, il test non ha verificato nulla.");
        }

        return !_available;
    }

    private static DiaryService NewDiary(DrNutrizioNinoContext context)
    {
        var repository = new DrRepository(context);
        return new DiaryService(
            repository,
            new RecipeService(repository, NullLogger<RecipeService>.Instance),
            new DailySimulationSectionService(repository),
            new NutritionalTargetService(context, TimeProvider.System, NullLogger<NutritionalTargetService>.Instance),
            TimeProvider.System,
            NullLogger<DiaryService>.Instance);
    }

    private sealed record Seed(Guid UserId, Guid OtherUserId, Guid KcalId, Guid ProteinId, Guid FoodId, Guid BreakfastId, Guid LunchId);

    // Alimento: 200 kcal e 10 g di proteine per 100 g. Colazione (ordine 1) e pranzo (ordine 2).
    private static async Task<Seed> SeedAsync(DrNutrizioNinoContext context)
    {
        var unitId = Constants.GetDefaultUnitOfMeasure();
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var kcalId = Guid.NewGuid();
        var proteinId = Guid.NewGuid();
        var foodId = Guid.NewGuid();
        var breakfastId = Guid.NewGuid();
        var lunchId = Guid.NewGuid();
        foreach (var id in new[] { userId, otherUserId })
        {
            context.Users.Add(new ApplicationUser { Id = id, UserName = $"u{id:N}", NormalizedUserName = $"U{id:N}", Email = $"u{id:N}@example.test" });
        }

        context.UnitsOfMeasures!.Add(new UnitOfMeasure { Id = unitId, Name = "grammo", Abbreviation = "g" });
        context.Nutrients!.Add(new Nutrient { Id = proteinId, Name = FoodDraftCalculator.NutrientNames.Protein, DefaultUnitOfMeasureId = unitId, PositionOrder = 20 });
        context.Nutrients!.Add(new Nutrient { Id = kcalId, Name = FoodDraftCalculator.NutrientNames.Energy, DefaultUnitOfMeasureId = unitId, PositionOrder = 10 });
        context.DailySimulationSections!.Add(new DailySimulationSection { Id = lunchId, Name = "Pranzo", DisplayOrder = 2 });
        context.DailySimulationSections!.Add(new DailySimulationSection { Id = breakfastId, Name = "Colazione", DisplayOrder = 1 });
        context.Foods!.Add(new Food { Id = foodId, Name = "Impasto", Barcode = string.Empty, Quantity = 100, UnitOfMeasureId = unitId });
        context.FoodsNutrients!.Add(new FoodNutrient { FoodId = foodId, NutrientId = kcalId, UnitOfMeasureId = unitId, Quantity = 200 });
        context.FoodsNutrients!.Add(new FoodNutrient { FoodId = foodId, NutrientId = proteinId, UnitOfMeasureId = unitId, Quantity = 10 });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        return new Seed(userId, otherUserId, kcalId, proteinId, foodId, breakfastId, lunchId);
    }

    private static DateTimeOffset At(DateOnly day, int hour) =>
        new(day.ToDateTime(new TimeOnly(hour, 0)), TimeSpan.FromHours(1));

    private static async Task<Guid> AddAsync(DrNutrizioNinoContext context, Guid userId, Guid? foodId, DateOnly day, int hour, decimal grams, Guid? sectionId, string? name = null)
    {
        var request = new DiaryEntryRequest(Guid.NewGuid(), At(day, hour), foodId, name, grams, sectionId);
        await NewDiary(context).AddEntryAsync(request, userId, FoodDiarySource.Web, CancellationToken.None);
        context.ChangeTracker.Clear();
        return request.Id!.Value;
    }

    [Fact]
    public async Task Day_ReturnsEntriesWithSnapshotValuesPerEntry_AndNutrientsInCardOrderAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var late = await AddAsync(context, seed.UserId, seed.FoodId, _day1, 13, 200m, seed.LunchId);
        var early = await AddAsync(context, seed.UserId, seed.FoodId, _day1, 8, 33.3m, seed.BreakfastId);

        var result = await NewDiary(context).GetDayDetailAsync(seed.UserId, _day1, CancellationToken.None);

        Assert.Equal(_day1, result.Day);
        Assert.Equal([early, late], result.Entries.Select(e => e.Id));
        Assert.Equal([FoodDraftCalculator.NutrientNames.Energy, FoodDraftCalculator.NutrientNames.Protein], result.Nutrients.Select(n => n.Name));
        Assert.Equal(4, result.Values.Count);
        Assert.Equal(400m, result.Values.Single(v => v.EntryId == late && v.NutrientId == seed.KcalId).Quantity);
        Assert.Equal(20m, result.Values.Single(v => v.EntryId == late && v.NutrientId == seed.ProteinId).Quantity);
        Assert.Equal(66.6m, result.Values.Single(v => v.EntryId == early && v.NutrientId == seed.KcalId).Quantity);
    }

    [Fact]
    public async Task Day_ProvisionalEntryHasNoValuesAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var resolved = await AddAsync(context, seed.UserId, seed.FoodId, _day1, 8, 100m, seed.BreakfastId);
        var provisional = await AddAsync(context, seed.UserId, null, _day1, 20, 80m, null, "Gelato fuori casa");

        var result = await NewDiary(context).GetDayDetailAsync(seed.UserId, _day1, CancellationToken.None);

        Assert.Equal(2, result.Entries.Count);
        Assert.DoesNotContain(result.Values, v => v.EntryId == provisional);
        Assert.Equal(2, result.Values.Count(v => v.EntryId == resolved));
    }

    [Fact]
    public async Task Day_ExcludesOtherUsersDeletedEntriesAndOtherDaysAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        var mine = await AddAsync(context, seed.UserId, seed.FoodId, _day1, 8, 100m, seed.BreakfastId);
        await AddAsync(context, seed.OtherUserId, seed.FoodId, _day1, 8, 500m, seed.BreakfastId);
        await AddAsync(context, seed.UserId, seed.FoodId, _day1.AddDays(1), 8, 100m, seed.BreakfastId);
        var deleted = await AddAsync(context, seed.UserId, seed.FoodId, _day1, 9, 300m, seed.BreakfastId);
        Assert.True(await NewDiary(context).DeleteEntryAsync(deleted, seed.UserId, CancellationToken.None));

        var result = await NewDiary(context).GetDayDetailAsync(seed.UserId, _day1, CancellationToken.None);

        Assert.Equal(mine, Assert.Single(result.Entries).Id);
        Assert.All(result.Values, v => Assert.Equal(mine, v.EntryId));
        Assert.Equal(2, result.Values.Count);
    }

    [Fact]
    public async Task Day_WithoutEntriesReturnsEmptyListsAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        await AddAsync(context, seed.UserId, seed.FoodId, _day1, 8, 100m, seed.BreakfastId);

        var result = await NewDiary(context).GetDayDetailAsync(seed.UserId, _emptyDay, CancellationToken.None);

        Assert.Equal(_emptyDay, result.Day);
        Assert.Empty(result.Entries);
        Assert.Empty(result.Nutrients);
        Assert.Empty(result.Values);
    }
}
