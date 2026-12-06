using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace Dr.NutrizioNino.Api.IntegrationTest;

/// <summary>
/// Indice univoco filtrato UX_DailySimulationSections_StartTime su SQL Server reale: database temporaneo creato da
/// EnsureCreated (quindi dalla configurazione EF) ed eliminato a fine test. Senza SQL Server locale il test esce con
/// esito verde e scrive il motivo nell'output (xUnit 2.9 non ha lo skip dinamico). Non tocca il database applicativo.
/// </summary>
public sealed class SectionStartTimeUniqueIndexTest(ITestOutputHelper output) : IAsyncLifetime
{
    private const string ServerConnection = "Server=localhost;Integrated Security=true;TrustServerCertificate=true;Encrypt=true;Connect Timeout=5";

    private readonly string _databaseName = $"DrNutrizioNino_StartTimeIndexTest_{Guid.NewGuid():N}";
    private bool _available;

    private string DatabaseConnection => $"{ServerConnection};Database={_databaseName}";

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

    private static DailySimulationSection Section(string name, TimeOnly? startTime) =>
        new() { Id = Guid.NewGuid(), Name = name, StartTime = startTime };

    [Fact]
    public async Task TwoActiveSectionsWithSameStartTime_ViolateIndex_AndAreRecognizedAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        var time = new TimeOnly(8, 0);
        await using var context = NewContext();
        context.DailySimulationSections!.Add(Section("Colazione", time));
        context.DailySimulationSections!.Add(Section("Spuntino", time));

        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());

        var sql = Assert.IsType<SqlException>(ex.InnerException);
        Assert.Contains(sql.Number, new[] { 2601, 2627 });
        Assert.True(DailySimulationSectionService.IsStartTimeConflict(ex));
    }

    [Fact]
    public async Task InactiveSectionOrNullStartTime_AreAllowedAsync()
    {
        if (IsUnavailable())
        {
            return;
        }

        var time = new TimeOnly(12, 30);
        await using var context = NewContext();
        var oldId = Guid.NewGuid();
        context.DailySimulationSections!.Add(new DailySimulationSection { Id = oldId, Name = "Pranzo vecchio", StartTime = time });
        await context.SaveChangesAsync();

        // Disattivata dopo l'inserimento: con il default true di IsActive, EF ometterebbe un false sull'insert.
        await context.DailySimulationSections!.Where(x => x.Id == oldId).ExecuteUpdateAsync(x => x.SetProperty(y => y.IsActive, false));

        context.DailySimulationSections!.Add(Section("Pranzo", time));
        context.DailySimulationSections!.Add(Section("Libera 1", null));
        context.DailySimulationSections!.Add(Section("Libera 2", null));
        await context.SaveChangesAsync();

        Assert.Equal(4, await context.DailySimulationSections!.CountAsync());
    }
}
