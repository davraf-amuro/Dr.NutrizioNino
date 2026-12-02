using System.Text.RegularExpressions;
using Dr.NutrizioNino.Api.Models;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>Valida la segnalazione di un problema (tool MCP report_food_issue) prima di toccare i dati.</summary>
public partial class ReportFoodIssueRequestValidator : IValidator<ReportFoodIssueRequest>
{
    // Limiti delle colonne FoodIssues.Code (nvarchar(40)) e Message (nvarchar(400)).
    private const int MaxCodeLength = 40;
    private const int MaxMessageLength = 400;
    private const int MaxNutrientLength = 100;

    private static readonly string[] _severities = [FoodIssueSeverity.Info, FoodIssueSeverity.Warning, FoodIssueSeverity.Error];

    public ValidationResult Validate(ReportFoodIssueRequest input)
    {
        var errors = new Dictionary<string, string[]>();

        if (input.FoodId == Guid.Empty)
        {
            errors["foodId"] = ["foodId is required."];
        }

        var code = input.Code?.Trim() ?? string.Empty;
        if (code.Length is 0 or > MaxCodeLength || !CodeRegex().IsMatch(code))
        {
            errors["code"] = [$"code must be upper snake case (A-Z, 0-9, _), 2-{MaxCodeLength} characters, e.g. UNREADABLE_VALUE."];
        }

        var message = input.Message?.Trim() ?? string.Empty;
        if (message.Length is 0 or > MaxMessageLength)
        {
            errors["message"] = [$"message must be 1-{MaxMessageLength} characters."];
        }

        if (!_severities.Contains(input.Severity))
        {
            errors["severity"] = [$"severity must be one of: {string.Join(", ", _severities)}."];
        }

        if (input.Nutrient is not null && input.Nutrient.Trim().Length > MaxNutrientLength)
        {
            errors["nutrient"] = [$"nutrient must be at most {MaxNutrientLength} characters."];
        }

        if (input.BatchId == Guid.Empty)
        {
            errors["batchId"] = ["batchId must be a valid guid or omitted."];
        }

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }

    [GeneratedRegex("^[A-Z][A-Z0-9_]+$")]
    private static partial Regex CodeRegex();
}
