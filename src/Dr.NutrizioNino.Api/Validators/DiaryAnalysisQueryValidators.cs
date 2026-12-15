using Dr.NutrizioNino.Api.Models;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>Valida l'intervallo di GET diary/days: <c>from</c> &le; <c>to</c> e al massimo <see cref="MaxRangeDays"/> giorni (estremi inclusi).</summary>
public sealed class DiaryDaysQueryValidator : IValidator<DiaryDaysQuery>
{
    /// <summary>Giorni massimi dell'intervallo, estremi inclusi.</summary>
    public const int MaxRangeDays = 366;

    /// <summary>Errore su <c>from</c> se successivo a <c>to</c>, su <c>to</c> se l'intervallo supera <see cref="MaxRangeDays"/>.</summary>
    public ValidationResult Validate(DiaryDaysQuery input)
    {
        var errors = new Dictionary<string, string[]>();

        if (input.From > input.To)
        {
            errors["from"] = ["from must be less than or equal to to."];
        }
        else if (input.To.DayNumber - input.From.DayNumber + 1 > MaxRangeDays)
        {
            errors["to"] = [$"The range cannot exceed {MaxRangeDays} days."];
        }

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }
}

/// <summary>Valida le date di GET diary/analysis: da 1 a <see cref="MaxDays"/> giorni, tutti distinti.</summary>
public sealed class DiaryAnalysisQueryValidator : IValidator<DiaryAnalysisQuery>
{
    /// <summary>Giorni massimi confrontabili in una richiesta.</summary>
    public const int MaxDays = 8;

    /// <summary>Errore su <c>days</c> se assente, oltre <see cref="MaxDays"/> date o con date ripetute.</summary>
    public ValidationResult Validate(DiaryAnalysisQuery input)
    {
        var errors = new Dictionary<string, string[]>();
        var days = input.Days ?? [];

        if (days.Count == 0)
        {
            errors["days"] = ["days is required: pass from 1 to " + MaxDays + " dates (days=YYYY-MM-DD)."];
        }
        else if (days.Count > MaxDays)
        {
            errors["days"] = [$"At most {MaxDays} days can be compared."];
        }
        else if (days.Distinct().Count() != days.Count)
        {
            errors["days"] = ["days must be distinct."];
        }

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }
}
