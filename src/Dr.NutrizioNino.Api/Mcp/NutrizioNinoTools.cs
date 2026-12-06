using System.ComponentModel;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Api.Validators;
using Dr.NutrizioNino.Models.Dto;
using Microsoft.Extensions.Options;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace Dr.NutrizioNino.Api.Mcp;

/// <summary>
/// Tool MCP per creare e correggere alimenti a partire dalle etichette nutrizionali e per comporre ricette da alimenti esistenti.
/// Chiamano i Service (mai il DbContext) e validano gli argomenti con un validatore esplicito.
/// </summary>
[McpServerToolType]
public sealed class NutrizioNinoTools(
    FoodDraftService drafts,
    FoodService foods,
    RecipeService recipes,
    IOptions<McpOptions> mcpOptions,
    IValidator<FoodDraft> draftValidator,
    IValidator<ReportFoodIssueRequest> issueValidator,
    IValidator<McpCreateRecipeRequest> recipeValidator)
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
        "Create a missing brand with quick_add_brand and a missing store (supermarket) with quick_add_supermarket, only if the user agrees; " +
        "pass the supermarket id in the supermarketIds of the draft. Values are stored per 100 g or 100 ml. " +
        "When you process several photos together, give every create_food/update_food the same batchId (a new guid) and, for the batch, " +
        "show one compact numbered list (name, brand, store, kcal, number of warnings) and ask a single cumulative confirmation; " +
        "items with warnings or uncertain values stay out until the user confirms them. " +
        "Problems are recorded, not blocking: the warnings of every saved food are stored as issues (visible in the web app, page Problemi), " +
        "and anything you only see on the photo (unreadable value, ambiguous photo, missing store) goes to report_food_issue. " +
        "Issues are for the backoffice only: never show them on the phone and never send them back to the photo app. " +
        "After saving, re-read each food with get_food and compare it with the label: the 7 mandatory EU nutrients are always listed, a 0 means declared 0 or not declared, " +
        "and a nutrient missing from a read is 0. list_food_issues (by batchId) gives the list for the final summary. " +
        "Recipes combine existing foods (grams of each): call find_similar_recipes first, show the user the ingredient list with grams and ask for explicit confirmation, " +
        "then call create_recipe; the server computes weight and nutrients from the foods. Pass cookedWeightGrams when the final weight differs from the sum of the ingredients " +
        "(e.g. water lost in cooking): total nutrients stay the same, values per 100 g change. Re-read with get_recipe.";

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
    [Description("Current data of an existing food: name, brand, barcode, categories, supermarkets and nutrients per 100. The 7 mandatory EU nutrients (energy, fat, saturated fat, carbohydrates, sugars, protein, salt) are always listed, even at 0; the other nutrients only when not 0. openIssues lists the problems still open on this food.")]
    public Task<FoodDraftPreview> GetFood(
        [Description("Food id, as returned by find_similar_foods.")] Guid foodId,
        CancellationToken ct = default) =>
        McpGuard.RunAsync(() => drafts.GetFoodAsync(foodId, ct));

    [McpServerTool(Name = "preview_food", ReadOnly = true)]
    [Description("Validate a food draft without saving: resolves nutrient names and aliases, converts units and serving values to per 100 g/ml, checks coherence (kcal vs macros, salt vs sodium, sums) and duplicates. Returns the summary to show the user and the confirmationToken required by create_food / update_food. Warnings come as 'issues' [{code, nutrient?, message}] and, for compatibility, as plain 'warnings' strings.")]
    public Task<FoodDraftPreview> PreviewFood(
        [Description("The food draft read from the label.")] FoodDraft draft,
        [Description("Existing food id when previewing an update; omit for a new food.")] Guid? foodId = null,
        CancellationToken ct = default)
    {
        McpGuard.Validate(draftValidator, draft);
        return McpGuard.RunAsync(() => drafts.PreviewAsync(draft, foodId, ct));
    }

    [McpServerTool(Name = "create_food", Destructive = false, Idempotent = false)]
    [Description("Save a new food. Call it only after the user explicitly confirmed the preview_food summary, passing the same draft and its confirmationToken; any change to the draft requires a new preview. The warnings of the preview are stored as issues (source mcp, tagged with batchId); the result lists them in 'issues'.")]
    public Task<FoodSaveResult> CreateFood(
        [Description("The same draft passed to preview_food.")] FoodDraft draft,
        [Description("confirmationToken returned by preview_food.")] string confirmationToken,
        [Description("Optional guid shared by all foods of the same photo batch; lets the backoffice filter its issues.")] Guid? batchId = null,
        CancellationToken ct = default)
    {
        McpGuard.Validate(draftValidator, draft);
        EnsureBatchId(batchId);
        return McpGuard.RunAsync(() => drafts.CreateAsync(draft, confirmationToken, batchId, ct));
    }

    [McpServerTool(Name = "update_food", Destructive = true, Idempotent = true)]
    [Description("Correct an existing food. Null draft fields keep the current value; listed nutrients replace their value, the others stay unchanged. Requires the confirmationToken of a preview_food called with the same foodId and draft, after the user confirmed. Open issues of source mcp that no longer appear among the warnings are closed automatically; new warnings are stored (tagged with batchId).")]
    public Task<FoodSaveResult> UpdateFood(
        [Description("Food id to update.")] Guid foodId,
        [Description("Fields to change.")] FoodDraft draft,
        [Description("confirmationToken returned by preview_food for this foodId and draft.")] string confirmationToken,
        [Description("Optional guid shared by all foods of the same photo batch.")] Guid? batchId = null,
        CancellationToken ct = default)
    {
        McpGuard.Validate(draftValidator, draft);
        EnsureBatchId(batchId);
        return McpGuard.RunAsync(() => drafts.UpdateAsync(foodId, draft, confirmationToken, batchId, ct));
    }

    [McpServerTool(Name = "quick_add_brand", Idempotent = true)]
    [Description("Return the brand with this name (case-insensitive) or create it if missing. Use it only after the user agreed to the brand name.")]
    public Task<QuickBrandResult> QuickAddBrand(
        [Description("Brand name as printed on the package, max 50 characters.")] string name,
        CancellationToken ct = default) =>
        McpGuard.RunAsync(() => drafts.QuickAddBrandAsync(name, ct));

    [McpServerTool(Name = "quick_add_supermarket", Idempotent = true)]
    [Description("Return the supermarket (store) with this name, ignoring case and accents, or create it if missing. Result: id, name, created. Pass the id in supermarketIds of the food draft.")]
    public Task<QuickSupermarketResult> QuickAddSupermarket(
        [Description("Store name as given by the user or printed on the receipt or package, max 50 characters.")] string name,
        CancellationToken ct = default) =>
        McpGuard.RunAsync(() => drafts.QuickAddSupermarketAsync(name, ct));

    [McpServerTool(Name = "report_food_issue", Idempotent = true)]
    [Description("Record a problem visible only on the photo (unreadable value, ambiguous photo, missing store) against a saved food. Not blocking and never shown on the phone: it appears in the web app, page Problemi. Idempotent: if an open issue with the same foodId, code and nutrient exists, that one is returned. Result: id, created.")]
    public Task<FoodIssueReportResult> ReportFoodIssue(
        [Description("Food id the problem refers to.")] Guid foodId,
        [Description("Stable upper snake case code, e.g. UNREADABLE_VALUE, PHOTO_AMBIGUOUS, STORE_MISSING.")] string code,
        [Description("Explanation for the backoffice, max 400 characters.")] string message,
        [Description("'info', 'warning' (default) or 'error'.")] string severity = "warning",
        [Description("Nutrient name, alias or id the problem refers to, if any.")] string? nutrient = null,
        [Description("Photo batch guid, if any.")] Guid? batchId = null,
        CancellationToken ct = default)
    {
        var request = new ReportFoodIssueRequest
        {
            FoodId = foodId,
            Code = code,
            Message = message,
            Severity = severity,
            Nutrient = nutrient,
            BatchId = batchId,
        };
        McpGuard.Validate(issueValidator, request);
        return McpGuard.RunAsync(() => drafts.ReportFoodIssueAsync(request, ct));
    }

    [McpServerTool(Name = "list_food_issues", ReadOnly = true)]
    [Description("Problems recorded on foods, newest first (max 200). Filter by food and/or batchId; status is 'open' (default), 'resolved' or 'all'.")]
    public Task<IList<FoodIssueDto>> ListFoodIssues(
        [Description("Only this food.")] Guid? foodId = null,
        [Description("Only issues tagged with this batch.")] Guid? batchId = null,
        [Description("'open' (default), 'resolved' or 'all'.")] string status = "open",
        CancellationToken ct = default) =>
        McpGuard.RunAsync(() => drafts.ListFoodIssuesAsync(foodId, batchId, status, ct));

    [McpServerTool(Name = "find_similar_recipes", ReadOnly = true)]
    [Description("Up to 8 existing recipes whose name is similar to the query (at least 2 characters): id, name, weightGrams. Use it before creating a recipe to avoid duplicates.")]
    public Task<IList<RecipeSuggestionDto>> FindSimilarRecipes(
        [Description("Recipe name or part of it.")] string query,
        CancellationToken ct = default) =>
        recipes.FindSimilarNamesAsync(query, ct);

    [McpServerTool(Name = "get_recipe", ReadOnly = true)]
    [Description("Current data of an existing recipe: name, weightGrams, ingredients (foodId, foodName, quantityGrams) and total nutrients of the whole recipe (divide by weightGrams and multiply by 100 for values per 100 g).")]
    public async Task<RecipeDetailDto> GetRecipeAsync(
        [Description("Recipe id, as returned by find_similar_recipes or create_recipe.")] Guid recipeId,
        CancellationToken ct = default) =>
        await recipes.GetRecipeDetailAsync(recipeId, ct) ?? throw new McpException($"Recipe {recipeId} not found.");

    [McpServerTool(Name = "create_recipe", Destructive = false, Idempotent = false)]
    [Description("Create a recipe from existing foods. Call it only after the user explicitly confirmed the ingredient list. The server computes weight and nutrients from the foods (values per 100 of each food times grams / 100); with cookedWeightGrams the weight is then set to that value keeping the total nutrients. The recipe belongs to the MCP owner. Result: the recipe detail as in get_recipe.")]
    public async Task<RecipeDetailDto> CreateRecipeAsync(
        [Description("Recipe name, 1-50 characters, unique among recipes.")] string name,
        [Description("Ingredients: foodId (from find_similar_foods or create_food) and quantityGrams (> 0, max 9999.99); 1-100 items, each food once.")] IList<RecipeIngredientDto> ingredients,
        [Description("Optional final weight in grams (e.g. after cooking). Omit to keep the sum of the ingredients.")] decimal? cookedWeightGrams = null,
        CancellationToken ct = default)
    {
        var request = new McpCreateRecipeRequest(name, ingredients, cookedWeightGrams);
        McpGuard.Validate(recipeValidator, request);

        var recipeName = name.Trim();
        if (await recipes.IsRecipeNameTakenAsync(recipeName, ct))
        {
            throw new McpException($"A recipe named \"{recipeName}\" already exists: choose another name.");
        }

        var (detail, error) = await recipes.CreateRecipeAsync(new CreateRecipeDto(recipeName, ingredients), mcpOptions.Value.OwnerId, ct);
        if (error is not null || detail is null)
        {
            throw new McpException(error ?? "Recipe not created.");
        }

        if (cookedWeightGrams is not { } weight || weight == detail.WeightGrams)
        {
            return detail;
        }

        var (found, rescaleError) = await recipes.UpdateWeightAsync(detail.Id, weight, recalculate: false, ct);
        if (!found || rescaleError is not null)
        {
            throw new McpException($"Recipe {detail.Id} created, but its weight was not updated: {rescaleError ?? "recipe not found"}.");
        }

        return await recipes.GetRecipeDetailAsync(detail.Id, ct) ?? detail;
    }

    /// <summary>Un batchId vuoto (tutti zeri) è quasi sempre un errore del modello: lo rifiuto invece di raggruppare per errore.</summary>
    private static void EnsureBatchId(Guid? batchId)
    {
        if (batchId == Guid.Empty)
        {
            throw new McpException("Invalid input: batchId must be a valid guid or omitted.");
        }
    }
}
