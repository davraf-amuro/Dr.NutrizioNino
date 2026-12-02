namespace Dr.NutrizioNino.Api.Models;

/// <summary>
/// Problema rilevato sui nutrienti di un alimento (warning di coerenza della preview MCP o valore
/// illeggibile visto sulla foto). Visibile solo nel backoffice, pagina Problemi.
/// </summary>
public class FoodIssue
{
    public Guid Id { get; set; }
    public Guid FoodId { get; set; }
    public string Code { get; set; } = null!;
    public Guid? NutrientId { get; set; }
    public string Message { get; set; } = null!;
    public string Severity { get; set; } = FoodIssueSeverity.Warning;
    public string Source { get; set; } = null!;
    public Guid? BatchId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? ResolvedBy { get; set; }

    public virtual Food Food { get; set; } = null!;
    public virtual Nutrient? Nutrient { get; set; }
}

/// <summary>Valori ammessi per <see cref="FoodIssue.Severity"/> (CHECK CK_FoodIssues_Severity).</summary>
public static class FoodIssueSeverity
{
    public const string Info = "info";
    public const string Warning = "warning";
    public const string Error = "error";
}

/// <summary>Valori ammessi per <see cref="FoodIssue.Source"/> (CHECK CK_FoodIssues_Source).</summary>
public static class FoodIssueSource
{
    public const string Mcp = "mcp";
    public const string Skill = "skill";
    public const string Manual = "manual";
}
