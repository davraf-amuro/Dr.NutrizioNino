using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Models.Dto;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Dr.NutrizioNino.Api.Services;

public class DailySimulationSectionService(DrRepository drRepository)
{
    /// <summary>Nome dell'indice univoco filtrato sull'orario delle sezioni attive (schema-migrations/2026-12-05_section-start-time-unique.sql).</summary>
    public const string StartTimeUniqueIndexName = "UX_DailySimulationSections_StartTime";

    // Numeri SQL Server di violazione di indice univoco / vincolo UNIQUE
    private const int SqlUniqueIndexViolation = 2601;
    private const int SqlUniqueConstraintViolation = 2627;

    /// <summary>True se l'eccezione di salvataggio è la violazione dell'indice univoco sull'orario di inizio (race fra due richieste).</summary>
    public static bool IsStartTimeConflict(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: SqlUniqueIndexViolation or SqlUniqueConstraintViolation } sql
        && sql.Message.Contains(StartTimeUniqueIndexName, StringComparison.OrdinalIgnoreCase);

    public async Task<IList<SimulationSectionDto>> GetAllAsync(CancellationToken ct = default) =>
        await drRepository.GetSectionsAsync(ct).ConfigureAwait(false);

    public async Task<IList<SimulationSectionDto>> GetActiveAsync(CancellationToken ct = default) =>
        await drRepository.GetActiveSectionsAsync(ct).ConfigureAwait(false);

    /// <summary>
    /// True se un'altra sezione attiva (diversa da <paramref name="excludeId"/>) ha già lo stesso orario di inizio:
    /// due sezioni con lo stesso orario renderebbero ambigua la deduzione dall'ora (SectionClock).
    /// </summary>
    public async Task<bool> HasStartTimeConflictAsync(TimeOnly? startTime, Guid? excludeId, CancellationToken ct = default)
    {
        if (startTime is null)
        {
            return false;
        }

        // Le sezioni attive sono poche: il confronto in memoria è sufficiente
        var active = await drRepository.GetActiveSectionsAsync(ct).ConfigureAwait(false);
        return active.Any(s => s.Id != excludeId && s.StartTime == startTime);
    }

    public async Task<Guid> CreateAsync(string name, TimeOnly? startTime, CancellationToken ct = default)
    {
        var maxOrder = await drRepository.GetSectionsAsync(ct).ConfigureAwait(false);
        var nextOrder = maxOrder.Count > 0 ? maxOrder.Max(s => s.DisplayOrder) + 1 : 1;

        var section = new DailySimulationSection
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            DisplayOrder = nextOrder,
            IsActive = true,
            StartTime = startTime
        };
        return await drRepository.CreateSectionAsync(section, ct).ConfigureAwait(false);
    }

    public async Task<bool> UpdateAsync(Guid id, string name, TimeOnly? startTime, CancellationToken ct = default) =>
        await drRepository.UpdateSectionAsync(id, name.Trim(), startTime, ct).ConfigureAwait(false);

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        await drRepository.SoftDeleteSectionAsync(id, ct).ConfigureAwait(false);

    public async Task ReorderAsync(IList<SimulationSectionReorderItem> items, CancellationToken ct = default) =>
        await drRepository.ReorderSectionsAsync(items, ct).ConfigureAwait(false);
}
