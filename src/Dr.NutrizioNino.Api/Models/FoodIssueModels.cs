using System.ComponentModel;

namespace Dr.NutrizioNino.Api.Models;

/// <summary>Codici stabili dei problemi sui nutrienti: sono il contratto con la skill e con la pagina Problemi.</summary>
public static class FoodIssueCodes
{
    public const string SaturatedGreaterThanFat = "SAT_GT_FAT";
    public const string SugarsGreaterThanCarbohydrates = "SUGAR_GT_CARB";
    public const string MacroSumOver100 = "MACRO_GT_100";
    public const string EnergyMismatch = "KCAL_MISMATCH";
    public const string SaltSodiumMismatch = "SALT_SODIUM_MISMATCH";
    public const string UncertainValue = "UNCERTAIN_VALUE";
    public const string DuplicateName = "DUPLICATE_NAME";
    public const string ServingConverted = "SERVING_CONVERTED";

    // Codici che la skill registra con report_food_issue (cose che si vedono solo sulla foto).
    public const string UnreadableValue = "UNREADABLE_VALUE";
    public const string PhotoAmbiguous = "PHOTO_AMBIGUOUS";
    public const string StoreMissing = "STORE_MISSING";

    /// <summary>Gravità di un codice: la conversione da porzione è solo informativa, il resto è un avviso.</summary>
    public static string SeverityOf(string code) =>
        code == ServingConverted ? FoodIssueSeverity.Info : FoodIssueSeverity.Warning;
}

/// <summary>Avviso strutturato su una bozza: codice stabile, nutriente coinvolto (nome di catalogo) e testo per l'utente.</summary>
public sealed record FoodWarning(string Code, string? Nutrient, string Message);

/// <summary>Problema aperto in forma compatta, per get_food e per la risposta dei salvataggi.</summary>
public sealed record FoodIssueSummary(string Code, string Message);

/// <summary>Problema di un alimento come lo vede il backoffice.</summary>
public sealed record FoodIssueDto(
    Guid Id,
    Guid FoodId,
    string FoodName,
    string Code,
    Guid? NutrientId,
    string? NutrientName,
    string Message,
    string Severity,
    string Source,
    Guid? BatchId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ResolvedAt,
    string? ResolvedBy);

/// <summary>Numero di problemi aperti di un alimento, per il badge nella lista alimenti.</summary>
public sealed record FoodIssueOpenCountDto(Guid FoodId, int OpenCount);

/// <summary>Esito di report_food_issue.</summary>
public sealed record FoodIssueReportResult(Guid Id, bool Created);

/// <summary>Filtro di stato dell'elenco problemi.</summary>
public static class FoodIssueStatusFilter
{
    public const string Open = "open";
    public const string Resolved = "resolved";
    public const string All = "all";

    public static bool IsValid(string? status) => status is Open or Resolved or All;
}

/// <summary>Esito della chiusura manuale di un problema.</summary>
public enum ResolveIssueOutcome
{
    Resolved,
    NotFound,
    AlreadyResolved,
}

/// <summary>Richiesta di report_food_issue, validata prima di toccare i dati.</summary>
public sealed class ReportFoodIssueRequest
{
    [Description("Food id the problem refers to.")]
    public Guid FoodId { get; init; }

    [Description("Stable code, upper snake case (e.g. UNREADABLE_VALUE, PHOTO_AMBIGUOUS, STORE_MISSING).")]
    public string Code { get; init; } = string.Empty;

    [Description("Explanation shown in the backoffice, max 400 characters.")]
    public string Message { get; init; } = string.Empty;

    [Description("'info', 'warning' (default) or 'error'.")]
    public string Severity { get; init; } = FoodIssueSeverity.Warning;

    [Description("Nutrient name, alias or id the problem refers to, if any.")]
    public string? Nutrient { get; init; }

    [Description("Batch id of the photo batch being processed, if any.")]
    public Guid? BatchId { get; init; }
}

/// <summary>Avviso della bozza abbinato al nutriente di catalogo, pronto per essere salvato come problema.</summary>
public sealed record DraftWarning(FoodWarning Warning, Guid? NutrientId);

/// <summary>Problema da salvare per un alimento (uso interno dei servizi).</summary>
public sealed record NewFoodIssue(string Code, Guid? NutrientId, string Message, string Severity);
