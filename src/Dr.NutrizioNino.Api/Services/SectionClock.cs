using Dr.NutrizioNino.Models.Dto;

namespace Dr.NutrizioNino.Api.Services;

/// <summary>
/// Regola unica per dedurre la sezione di un pasto dall'ora locale (stessa regola dell'app Android, SectionPicker):
/// fra le sezioni attive con orario di inizio, quella con l'orario più alto &lt;= ora del pasto; se l'ora precede
/// la prima sezione, quella con l'orario più alto in assoluto (giro di mezzanotte). Nessuna sezione con orario → null.
/// </summary>
public static class SectionClock
{
    /// <summary>Sezione per l'ora locale <paramref name="localTime"/>, oppure null se nessuna sezione attiva ha un orario.</summary>
    public static SimulationSectionDto? Pick(IEnumerable<SimulationSectionDto> sections, TimeOnly localTime)
    {
        // A parità di orario (vietata dagli endpoint) decide l'ordine di visualizzazione
        var timed = sections
            .Where(s => s.IsActive && s.StartTime.HasValue)
            .OrderBy(s => s.StartTime)
            .ThenByDescending(s => s.DisplayOrder)
            .ToList();
        if (timed.Count == 0)
        {
            return null;
        }

        return timed.LastOrDefault(s => s.StartTime!.Value <= localTime) ?? timed[^1];
    }
}
