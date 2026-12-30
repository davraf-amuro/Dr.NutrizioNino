using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Models.Dto;
using Dr.NutrizioNino.Models.Dto.Auth;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace Dr.NutrizioNino.Api.IntegrationTest;

/// <summary>
/// Scheda energetica, pesata rapida e storico dell'obiettivo su SQL Server reale: database temporaneo creato da
/// EnsureCreated ed eliminato a fine test. Senza SQL Server locale i test escono verdi e scrivono il motivo nell'output.
/// </summary>
public sealed class EnergyCardDatabaseTest(ITestOutputHelper output) : IAsyncLifetime
{
    private const string ServerConnection = "Server=localhost;Integrated Security=true;TrustServerCertificate=true;Encrypt=true;Connect Timeout=5";
    private static readonly DateTimeOffset _firstDay = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    // 23:30 UTC del 9 dicembre = 00:30 del 10 dicembre per l'utente
    private static readonly DateTimeOffset _secondDay = new(2026, 12, 9, 23, 30, 0, TimeSpan.Zero);

    private readonly string _databaseName = $"DrNutrizioNino_EnergyCardTest_{Guid.NewGuid():N}";
    private bool _available;

    async Task IAsyncLifetime.InitializeAsync()
    {
        try
        {
            await using var context = NewContext();
            await context.Database.EnsureCreatedAsync();
            _available = true;
        }
        catch (SqlException)
        {
            output.WriteLine("SALTATO: SQL Server locale non raggiungibile, il test non ha verificato nulla.");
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

    private DrNutrizioNinoContext NewContext() =>
        new(new DbContextOptionsBuilder<DrNutrizioNinoContext>()
            .UseSqlServer($"{ServerConnection};Database={_databaseName}")
            .AddInterceptors(new SyncTimestampInterceptor())
            .Options, NullLoggerFactory.Instance);

    private static NutritionalTargetService Targets(DrNutrizioNinoContext context, DateTimeOffset now) =>
        new(context, new FixedTimeProvider(now), NullLogger<NutritionalTargetService>.Instance);

    private static EnergyCardService Energy(DrNutrizioNinoContext context) =>
        new(context, new NutritionalTargetService(context, TimeProvider.System, NullLogger<NutritionalTargetService>.Instance),
            TimeProvider.System, NullLogger<EnergyCardService>.Instance);

    private static UserProfileService Profile(DrNutrizioNinoContext context) =>
        new(context, new SciaudoneCardService(context, NullLogger<SciaudoneCardService>.Instance), Energy(context),
            new NutritionalTargetService(context, TimeProvider.System, NullLogger<NutritionalTargetService>.Instance));

    private static async Task<Guid> AddUserAsync(DrNutrizioNinoContext context, DateOnly birthDate = default)
    {
        var id = Guid.NewGuid();
        context.Users.Add(new ApplicationUser { Id = id, UserName = $"u{id:N}", NormalizedUserName = $"U{id:N}", Email = $"u{id:N}@example.test", DateOfBirth = birthDate });
        await context.SaveChangesAsync();
        return id;
    }

    [Fact]
    public async Task ChangingTheTarget_KeepsPastDaysAsync()
    {
        if (!_available)
        {
            return;
        }

        await using var context = NewContext();
        var userId = await AddUserAsync(context);
        await Targets(context, _firstDay).UpsertAsync(userId, new SetNutritionalTargetDto(1700m, null, null, null, null));
        await Targets(context, _secondDay).UpsertAsync(userId, new SetNutritionalTargetDto(1900m, null, null, null, null));
        await Targets(context, _secondDay).UpsertAsync(userId, new SetNutritionalTargetDto(2000m, null, null, null, null));

        DateOnly before = new(2026, 11, 30), past = new(2026, 12, 9), changed = new(2026, 12, 10);
        var byDay = await Targets(context, _secondDay).GetForDaysAsync(userId, [before, past, changed]);

        Assert.False(byDay.ContainsKey(before));
        Assert.Equal(1700m, byDay[past].KcalTarget);
        Assert.Equal(2000m, byDay[changed].KcalTarget);
        Assert.Equal(2, await context.NutritionalTargets!.CountAsync(t => t.UserId == userId));
    }

    [Fact]
    public async Task WithoutBirthDate_NoCardAndMissingIsReportedAsync()
    {
        if (!_available)
        {
            return;
        }

        await using var context = NewContext();
        var userId = await AddUserAsync(context);
        await Profile(context).AddEntryAsync(userId, new AddProfileEntryRequest(85m, 80m, 179m, "M", "moderato"));

        var state = await Energy(context).GetStateAsync(userId);

        Assert.Null(state.Card);
        Assert.Equal([EnergyCardMissing.BirthDate], state.Missing);
        Assert.Equal(1, await context.SciaudoneCards!.CountAsync(c => c.UserId == userId));
    }

    [Fact]
    public async Task BirthDateAfterTheMeasurement_PaceCreatesCardAndFirstTargetAsync()
    {
        if (!_available)
        {
            return;
        }

        await using var context = NewContext();
        var userId = await AddUserAsync(context);
        await Profile(context).AddEntryAsync(userId, new AddProfileEntryRequest(85m, 80m, 179m, "M", "moderato"));
        await context.Users.Where(u => u.Id == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.DateOfBirth, new DateOnly(1986, 1, 1)));

        var first = await Energy(context).SetPaceAsync(userId, EnergyPace.Standard);
        var second = await Energy(context).SetPaceAsync(userId, EnergyPace.Fast);

        // L'obiettivo nasce dalla prima scheda; il cambio di ritmo successivo non lo tocca
        var target = await context.NutritionalTargets!.AsNoTracking().SingleAsync(t => t.UserId == userId);
        Assert.Equal(first.Card!.Id, target.SourceEnergyCardId);
        Assert.Equal(first.Card.Kcal, target.KcalTarget);
        Assert.NotEqual(first.Card.Kcal, second.Card!.Kcal);
        Assert.Equal(1, await context.UserProfileEntries!.CountAsync(e => e.UserId == userId));

        // Le FK senza cascata non impediscono di cancellare l'utente
        Assert.Equal(1, await context.Users.Where(u => u.Id == userId).ExecuteDeleteAsync());
        Assert.False(await context.EnergyCards!.AnyAsync(c => c.UserId == userId));
    }

    [Fact]
    public async Task QuickWeight_CopiesProfile_RecalculatesCard_KeepsTargetAsync()
    {
        if (!_available)
        {
            return;
        }

        await using var context = NewContext();
        var userId = await AddUserAsync(context, new DateOnly(1986, 1, 1));
        var profile = Profile(context);
        await profile.AddEntryAsync(userId, new AddProfileEntryRequest(85m, 80m, 179m, "M", "moderato"));
        await Energy(context).SetPaceAsync(userId, EnergyPace.Slow);
        var target = await context.NutritionalTargets!.AsNoTracking().SingleAsync(t => t.UserId == userId);

        var entry = await profile.AddWeightAsync(userId, 84m);

        Assert.Equal((84m, 80m, 179m, "M", "moderato"), (entry!.WeightKg, entry.IdealWeightKg, entry.HeightCm, entry.Sex, entry.Job));
        var state = await Energy(context).GetStateAsync(userId);
        Assert.Equal(84m, state.Card!.WeightKg);
        Assert.Equal(EnergyPace.Slow, state.Card.Pace);
        Assert.NotNull(state.Card.Forecast);
        var after = await context.NutritionalTargets!.AsNoTracking().SingleAsync(t => t.UserId == userId);
        Assert.Equal(NutritionalTargetSource.Energy, after.Source);
        Assert.Equal((target.KcalTarget, target.SourceEnergyCardId), (after.KcalTarget, after.SourceEnergyCardId));
    }

    [Fact]
    public async Task QuickWeight_WithoutConfirmedActivity_DoesNotCreateACardAsync()
    {
        if (!_available)
        {
            return;
        }

        await using var context = NewContext();
        var userId = await AddUserAsync(context, new DateOnly(1986, 1, 1));
        context.UserProfileEntries!.Add(new UserProfileEntry { Id = Guid.NewGuid(), UserId = userId, RecordedAt = DateTime.UtcNow.AddDays(-1), WeightKg = 85m, IdealWeightKg = 80m, HeightCm = 179m, Sex = "M", Job = "moderato" });
        await context.SaveChangesAsync();

        Assert.Null(await Profile(context).AddWeightAsync(Guid.NewGuid(), 84m));
        Assert.NotNull(await Profile(context).AddWeightAsync(userId, 84m));

        Assert.Null((await Energy(context).GetStateAsync(userId)).Card);
    }
}
