using System.ComponentModel;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Api.Validators;
using Dr.NutrizioNino.Models.Dto;
using ModelContextProtocol.Server;

namespace Dr.NutrizioNino.Api.Mcp;

/// <summary>
/// Tool MCP per creare e correggere alimenti a partire dalle etichette nutrizionali.
/// Chiamano i Service (mai il DbContext) e validano gli argomenti con un validatore esplicito.
/// </summary>
[McpServerToolType]
public sealed class NutrizioNinoTools(FoodDraftService drafts, FoodService foods, IValidator<FoodDraft> draftValidator)
{
    /// <summary>Flusso che il server dichiara al client MCP.</summary>
    public const string ServerInstructions =
        "Dr.NutrizioNino food database. To add a food from photos of its package: " +
        "1) read every photo (front, nutrition table, barcode); " +
        "2) call get_catalogs once and find_similar_foods with the product name; " +
        "3) call preview_food with values exactly as printed, the basis (per100, or perServing with servingSize) and the printed units; " +
        "mark unreadable or ambiguous values as uncertain instead of guessing, and ask the user about anything you cannot read; " +
        "4) show the user the summary (nutrients per 100, warnings, similar foods) and ask for explicit confirmation; " +
        "5) only after the user confirms, call create_food with the same draft and the confirmationToken (update_food for an existing food). " +
        "If a similar food already exists, ask whether to update it or create a new one. " +
        "Create a missing brand with quick_add_brand only if the user agrees. Values are stored per 100 g or 100 ml.";

    [McpServerTool(Name = "get_catalogs", ReadOnly = true)]
    [Description("All catalogs needed to fill a food draft, in one call: nutrients (id, name, storage unit, label aliases) in the order of the web food card, units of measure, brands, categories and supermarkets.")]
    public Task<FoodCatalogs> GetCatalogs(CancellationToken ct = default) =>
        McpGuard.RunAsync(() => drafts.GetCatalogsAsync(ct));

    [McpServerTool(Name = "find_similar_foods", ReadOnly = true)]
    [Description("Up to 8 existing foods whose name is similar to the query (at least 2 characters). Use it before creating a food to avoid duplicates.")]
    public Task<IList<FoodSuggestionDto>> FindSimilarFoods(
        [Description("Product name or part of it.")] string query,
        CancellationToken ct = default) =>
        McpGuard.RunAsync(() => foods.FindSimilarNamesAsync(query, ct));

    [McpServerTool(Name = "get_food", ReadOnly = true)]
    [Description("Current data of an existing food: name, brand, barcode, categories, supermarkets and nutrients per 100.")]
    public Task<FoodDraftPreview> GetFood(
        [Description("Food id, as returned by find_similar_foods.")] Guid foodId,
        CancellationToken ct = default) =>
        McpGuard.RunAsync(() => drafts.GetFoodAsync(foodId, ct));

    [McpServerTool(Name = "preview_food", ReadOnly = true)]
    [Description("Validate a food draft without saving: resolves nutrient names and aliases, converts units and serving values to per 100 g/ml, checks coherence (kcal vs macros, salt vs sodium, sums) and duplicates. Returns the summary to show the user and the confirmationToken required by create_food / update_food.")]
    public Task<FoodDraftPreview> PreviewFood(
        [Description("The food draft read from the label.")] FoodDraft draft,
        [Description("Existing food id when previewing an update; omit for a new food.")] Guid? foodId = null,
        CancellationToken ct = default)
    {
        McpGuard.Validate(draftValidator, draft);
        return McpGuard.RunAsync(() => drafts.PreviewAsync(draft, foodId, ct));
    }

    [McpServerTool(Name = "create_food", Destructive = false, Idempotent = false)]
    [Description("Save a new food. Call it only after the user explicitly confirmed the preview_food summary, passing the same draft and its confirmationToken; any change to the draft requires a new preview.")]
    public Task<FoodSaveResult> CreateFood(
        [Description("The same draft passed to preview_food.")] FoodDraft draft,
        [Description("confirmationToken returned by preview_food.")] string confirmationToken,
        CancellationToken ct = default)
    {
        McpGuard.Validate(draftValidator, draft);
        return McpGuard.RunAsync(() => drafts.CreateAsync(draft, confirmationToken, ct));
    }

    [McpServerTool(Name = "update_food", Destructive = true, Idempotent = true)]
    [Description("Correct an existing food. Null draft fields keep the current value; listed nutrients replace their value, the others stay unchanged. Requires the confirmationToken of a preview_food called with the same foodId and draft, after the user confirmed.")]
    public Task<FoodSaveResult> UpdateFood(
        [Description("Food id to update.")] Guid foodId,
        [Description("Fields to change.")] FoodDraft draft,
        [Description("confirmationToken returned by preview_food for this foodId and draft.")] string confirmationToken,
        CancellationToken ct = default)
    {
        McpGuard.Validate(draftValidator, draft);
        return McpGuard.RunAsync(() => drafts.UpdateAsync(foodId, draft, confirmationToken, ct));
    }

    [McpServerTool(Name = "quick_add_brand", Idempotent = true)]
    [Description("Return the brand with this name (case-insensitive) or create it if missing. Use it only after the user agreed to the brand name.")]
    public Task<QuickBrandResult> QuickAddBrand(
        [Description("Brand name as printed on the package, max 50 characters.")] string name,
        CancellationToken ct = default) =>
        McpGuard.RunAsync(() => drafts.QuickAddBrandAsync(name, ct));
}
