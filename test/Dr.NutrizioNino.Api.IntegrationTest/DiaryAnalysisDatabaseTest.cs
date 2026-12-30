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
/// Dashboard e analisi del diario (GET diary/days e diary/analysis) su SQL Server reale: database temporaneo creato da
/// EnsureCreated ed eliminato a fine test. Senza SQL Server locale i test escono verdi e scrivono il motivo nell'output.
/// </summary>
public sealed class DiaryAnalysisDatabaseTest(ITestOutputHelper output) : IAsyncLifetime
{
    private const string ServerConnection = "Server=localhost;Integrated Security=true;TrustServerCertificate=true;Encrypt=true;Connect Timeout=5";
    private static readonly DateOnly _day1 = new(2026, 12, 1);
    private static readonly DateOnly _day2 = new(2026, 12, 2);
    private static readonly DateOnly _emptyDay = new(2026, 12, 3);

    private readonly string _databaseName = $"DrNutrizioNino_DiaryAnalysisTest_{Guid.NewGuid():N}";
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
    public async Task Days_ReturnsOnlyDaysWithEntries_MostRecentFirst_WithSummedSnapshotsAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        await AddAsync(context, seed.UserId, seed.FoodId, _day1, 8, 100m, seed.BreakfastId);
        await AddAsync(context, seed.UserId, seed.FoodId, _day1, 13, 200m, seed.LunchId);
        await AddAsync(context, seed.UserId, seed.FoodId, _day1, 14, 50m, seed.LunchId);
        await AddAsync(context, seed.UserId, null, _day1, 20, 80m, null, "Gelato fuori casa");
        await AddAsync(context, seed.UserId, seed.FoodId, _day2, 8, 100m, seed.BreakfastId);

        var result = await NewDiary(context).GetDaySummariesAsync(seed.UserId, new DiaryDaysQuery(_day1.AddDays(-5), _day1.AddDays(5)), CancellationToken.None);

        Assert.Equal([_day2, _day1], result.Days.Select(d => d.Day));
        var first = result.Days[1];
        Assert.Equal(4, first.EntryCount);
        Assert.Equal(3, first.MealCount); // colazione, pranzo, senza sezione
        Assert.Equal(1, first.UnresolvedCount);
        Assert.Equal(700m, first.Kcal); // (100 + 200 + 50) g x 2 kcal
        Assert.Equal(35m, first.Protein);
        Assert.Equal(0m, first.Fat);
        Assert.Equal(0m, first.Salt);
    }

    [Fact]
    public async Task Days_TotalsMatchTheDailyTotalsOfTheDayAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        await AddAsync(context, seed.UserId, seed.FoodId, _day1, 8, 120m, seed.BreakfastId);
        await AddAsync(context, seed.UserId, seed.FoodId, _day1, 21, 70m, seed.LunchId);
        var diary = NewDiary(context);

        var days = await diary.GetDaySummariesAsync(seed.UserId, new DiaryDaysQuery(_day1, _day1), CancellationToken.None);
        var totals = await diary.GetTotalsAsync(seed.UserId, _day1, CancellationToken.None);

        Assert.Equal(totals.Totals.Single(t => t.Name == FoodDraftCalculator.NutrientNames.Energy).Total, Assert.Single(days.Days).Kcal);
        Assert.Equal(totals.Totals.Single(t => t.Name == FoodDraftCalculator.NutrientNames.Protein).Total, days.Days[0].Protein);
    }

    [Fact]
    public async Task Days_ExcludeOtherUsersDeletedEntriesAndDaysOutsideTheRangeAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        await AddAsync(context, seed.UserId, seed.FoodId, _day1, 8, 100m, seed.BreakfastId);
        await AddAsync(context, seed.OtherUserId, seed.FoodId, _day1, 8, 500m, seed.BreakfastId);
        await AddAsync(context, seed.OtherUserId, seed.FoodId, _day2, 8, 500m, seed.BreakfastId);
        var deleted = await AddAsync(context, seed.UserId, seed.FoodId, _day2, 8, 300m, seed.BreakfastId);
        await AddAsync(context, seed.UserId, seed.FoodId, _day2.AddDays(10), 8, 100m, seed.BreakfastId);
        Assert.True(await NewDiary(context).DeleteEntryAsync(deleted, seed.UserId, CancellationToken.None));

        var result = await NewDiary(context).GetDaySummariesAsync(seed.UserId, new DiaryDaysQuery(_day1, _day2), CancellationToken.None);

        var only = Assert.Single(result.Days);
        Assert.Equal(_day1, only.Day);
        Assert.Equal(1, only.EntryCount);
        Assert.Equal(200m, only.Kcal);
    }

    [Fact]
    public async Task Analysis_SectionsSumToTheDayTotal_AndAreOrderedByDisplayOrderAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        await AddAsync(context, seed.UserId, seed.FoodId, _day1, 13, 200m, seed.LunchId);
        await AddAsync(context, seed.UserId, seed.FoodId, _day1, 8, 100m, seed.BreakfastId);
        await AddAsync(context, seed.UserId, seed.FoodId, _day1, 9, 33.3m, seed.BreakfastId);
        await AddAsync(context, seed.UserId, seed.FoodId, _day1, 22, 40m, null, "Pane");
        await AddAsync(context, seed.UserId, seed.FoodId, _day1, 23, 60m, null);

        var result = await NewDiary(context).GetAnalysisAsync(seed.UserId, new DiaryAnalysisQuery([_day1]), CancellationToken.None);

        Assert.Equal([FoodDraftCalculator.NutrientNames.Energy, FoodDraftCalculator.NutrientNames.Protein], result.Nutrients.Select(n => n.Name));
        Assert.Equal([10, 20], result.Nutrients.Select(n => n.Order));
        Assert.All(result.Nutrients, n => Assert.Equal("g", n.Unit));

        var day = Assert.Single(result.Days);
        Assert.Equal(5, day.EntryCount);
        Assert.Equal(["Colazione", "Pranzo"], day.Sections.Where(s => s.SectionId is not null).Select(s => s.SectionName));
        Assert.Equal(day.Sections.OrderBy(s => s.Order).Select(s => s.SectionId), day.Sections.Select(s => s.SectionId));
        Assert.Null(day.Sections[^1].SectionId); // senza sezione per ultima

        foreach (var nutrient in result.Nutrients)
        {
            var sum = day.Sections.Sum(s => s.Values.Single(v => v.NutrientId == nutrient.NutrientId).Total);
            Assert.Equal(sum, day.Totals.Single(v => v.NutrientId == nutrient.NutrientId).Total);
        }

        Assert.Equal(2m * (200m + 100m + 33.3m + 40m + 60m), day.Totals.Single(v => v.NutrientId == seed.KcalId).Total);
    }

    [Fact]
    public async Task Analysis_ReturnsEveryRequestedDayChronologically_EmptyOnesIncluded_AndIgnoresOtherUsersAndDeletedAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        await using var context = NewContext();
        var seed = await SeedAsync(context);
        await AddAsync(context, seed.UserId, seed.FoodId, _day1, 8, 100m, seed.BreakfastId);
        await AddAsync(context, seed.UserId, null, _day2, 8, 100m, seed.BreakfastId, "Provvisoria");
        await AddAsync(context, seed.OtherUserId, seed.FoodId, _emptyDay, 8, 900m, seed.BreakfastId);
        var deleted = await AddAsync(context, seed.UserId, seed.FoodId, _emptyDay, 9, 900m, seed.LunchId);
        Assert.True(await NewDiary(context).DeleteEntryAsync(deleted, seed.UserId, CancellationToken.None));

        var result = await NewDiary(context).GetAnalysisAsync(seed.UserId, new DiaryAnalysisQuery([_emptyDay, _day2, _day1]), CancellationToken.None);

        Assert.Equal([_day1, _day2, _emptyDay], result.Days.Select(d => d.Day));
        Assert.Equal(1, result.Days[0].EntryCount);
        Assert.Equal(200m, result.Days[0].Totals.Single(v => v.NutrientId == seed.KcalId).Total);

        // Solo una voce provvisoria: esiste il pasto, ma senza nutrienti (0) e segnalata come non risolta
        Assert.Equal(1, result.Days[1].UnresolvedCount);
        Assert.All(result.Days[1].Totals, v => Assert.Equal(0m, v.Total));

        var empty = result.Days[2];
        Assert.Equal(0, empty.EntryCount);
        Assert.Empty(empty.Sections);
        Assert.Empty(empty.Totals);
    }
}
