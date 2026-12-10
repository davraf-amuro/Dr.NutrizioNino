using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Infrastructure.Models;
using Dr.NutrizioNino.Api.Mcp;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Models.Dto;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Dr.NutrizioNino.Api.Services;

/// <summary>
/// Bozze di alimenti lette dalle etichette (tool MCP): risolve nutrienti e unità, normalizza a 100 g/ml,
/// produce il riepilogo con il token di conferma e salva solo con il token corrispondente.
/// Le letture sono in serie: DrRepository usa un solo DbContext per scope, che non ammette query concorrenti.
/// </summary>
public partial class FoodDraftService(
    FoodService foods,
    BrandService brands,
    CategoryService categories,
    SupermarketService supermarkets,
    FoodIssueService issues,
    UnitsOfMeasureService units,
    UnitConversionService conversions,
    PortionMeasureService measures,
    DrRepository repository,
    IOptions<McpOptions> mcpOptions,
    ILogger<FoodDraftService> logger)
{
    private const string TokenKeyPurpose = "nutrizionino-food-draft:";
    private const string GramsAbbreviation = "gr";
    private const string MillilitersAbbreviation = "ml";
    private const int MaxBrandNameLength = 50;

    // Supermarkets.Name è nvarchar(50).
    private const int MaxSupermarketNameLength = 50;

    private sealed record DraftContext(
        IList<UnitOfMeasureDto> Units,
        Dictionary<string, NutrientAlias> Aliases,
        IList<CategoryDto> Categories,
        IList<SupermarketDto> Supermarkets);

    private sealed record BuiltDraft(
        FoodInfo Food,
        FoodDraftPreview Preview,
        IReadOnlyList<DraftWarning> Warnings,
        IList<PlannedMeasure> Measures,
        IList<PortionMeasureDto> SavedMeasures);

    public async Task<FoodCatalogs> GetCatalogsAsync(CancellationToken ct)
    {
        var template = await foods.GetFullFoodAsync(null, ct).ConfigureAwait(false)
            ?? throw new FoodDraftException("Nutrient catalog not available.");
        var context = await LoadContextAsync(ct).ConfigureAwait(false);
        var brandList = await brands.GetBrandsAsync(ct).ConfigureAwait(false);

        var aliasesByNutrient = context.Aliases.Values.ToLookup(a => a.NutrientId, a => a.AiName);
        var nutrients = template.Nutrients
            .OrderBy(n => n.PositionOrder)
            .Select(n => new CatalogNutrient(
                n.NutrientId,
                n.Name ?? string.Empty,
                DisplayUnit(UnitAbbreviation(context, n.UnitOfMeasureId)),
                aliasesByNutrient[n.NutrientId].ToList()))
            .ToList();

        return new FoodCatalogs(nutrients, context.Units, brandList, context.Categories, context.Supermarkets);
    }

    public async Task<FoodDraftPreview> GetFoodAsync(Guid foodId, CancellationToken ct)
    {
        // Anche i nutrienti obbligatori a 0 vengono mostrati: "non dichiarato" e "assente" si leggono come 0.
        var built = await BuildAsync(new FoodDraft(), foodId, ct, showMandatoryZeros: true).ConfigureAwait(false);
        var open = await issues.GetOpenSummariesAsync(foodId, ct).ConfigureAwait(false);
        var savedLines = built.SavedMeasures
            .Select(m => new FoodDraftMeasureLine(m.Name, m.Grams, FoodDraftCalculator.MeasureOriginSaved))
            .ToList();
        return built.Preview with { OpenIssues = open, Measures = savedLines };
    }

    public async Task<FoodDraftPreview> PreviewAsync(FoodDraft draft, Guid? foodId, CancellationToken ct)
    {
        var built = await BuildAsync(draft, foodId, ct).ConfigureAwait(false);
        var name = built.Food.Name;

        var structured = built.Preview.Issues!.ToList();
        if (await foods.IsFoodNameTakenAsync(name, foodId, ct).ConfigureAwait(false))
        {
            structured.Insert(0, new FoodWarning(
                FoodIssueCodes.DuplicateName,
                null,
                $"Esiste già un alimento chiamato \"{name}\": cambia nome oppure aggiorna quello esistente con update_food."));
        }

        var similar = (await foods.FindSimilarNamesAsync(name, ct).ConfigureAwait(false))
            .Where(s => s.Id != foodId)
            .ToList();

        logger.LogInformation("Food draft previewed: {FoodName} (FoodId {FoodId}, {WarningCount} warnings)", name, foodId, structured.Count);
        return built.Preview with
        {
            Warnings = structured.Select(w => w.Message).ToList(),
            Issues = structured,
            SimilarFoods = similar,
            ConfirmationToken = FoodDraftCalculator.ComputeToken(built.Food, foodId, TokenKey(), built.Measures),
        };
    }

    public async Task<FoodSaveResult> CreateAsync(FoodDraft draft, string confirmationToken, Guid? batchId, CancellationToken ct)
    {
        var built = await BuildAsync(draft, null, ct).ConfigureAwait(false);
        EnsureConfirmed(built, null, confirmationToken);

        var name = built.Food.Name;
        if (await foods.IsFoodNameTakenAsync(name, ct: ct).ConfigureAwait(false))
        {
            throw new FoodDraftException($"A food named \"{name}\" already exists: choose another name or use update_food.");
        }

        var id = await foods.InsertFullFoodAsync(built.Food, mcpOptions.Value.OwnerId, ct).ConfigureAwait(false);
        logger.LogInformation("Food created via MCP: {FoodName} (FoodId {FoodId}, BatchId {BatchId})", name, id, batchId);

        var (saved, message) = await SaveIssuesAsync(id, built, batchId, closeMissing: false, "Food created. It is visible in the web app under Alimenti.", ct).ConfigureAwait(false);
        var (created, measureWarnings) = await CreateMeasuresAsync(id, built.Measures, mcpOptions.Value.OwnerId ?? Guid.Empty, ct).ConfigureAwait(false);
        return new FoodSaveResult(id, name, message, saved, created, measureWarnings);
    }

    public async Task<FoodSaveResult> UpdateAsync(Guid foodId, FoodDraft draft, string confirmationToken, Guid? batchId, CancellationToken ct)
    {
        var ownerId = await foods.GetOwnerIdAsync(foodId, ct).ConfigureAwait(false);
        if (ownerId.HasValue && ownerId != mcpOptions.Value.OwnerId)
        {
            throw new FoodDraftException("This food belongs to another user and cannot be updated.");
        }

        var built = await BuildAsync(draft, foodId, ct).ConfigureAwait(false);
        EnsureConfirmed(built, foodId, confirmationToken);

        var name = built.Food.Name;
        if (await foods.IsFoodNameTakenAsync(name, foodId, ct).ConfigureAwait(false))
        {
            throw new FoodDraftException($"Another food named \"{name}\" already exists.");
        }

        if (!await foods.UpdateFullFoodAsync(built.Food, ct).ConfigureAwait(false))
        {
            throw new FoodDraftException($"Food {foodId} not found.");
        }

        logger.LogInformation("Food updated via MCP: {FoodName} (FoodId {FoodId}, BatchId {BatchId})", name, foodId, batchId);

        var (saved, message) = await SaveIssuesAsync(foodId, built, batchId, closeMissing: true, "Food updated.", ct).ConfigureAwait(false);
        var (created, measureWarnings) = await CreateMeasuresAsync(foodId, built.Measures, mcpOptions.Value.OwnerId ?? Guid.Empty, ct).ConfigureAwait(false);
        return new FoodSaveResult(foodId, name, message, saved, created, measureWarnings);
    }

    public async Task<QuickSupermarketResult> QuickAddSupermarketAsync(string name, CancellationToken ct)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length is 0 or > MaxSupermarketNameLength)
        {
            throw new FoodDraftException($"Supermarket name must be 1-{MaxSupermarketNameLength} characters.");
        }

        // Il confronto lo fa il DB (collation CI_AI): "Pam", "PAM" e "pàm" sono lo stesso negozio.
        var existing = await supermarkets.FindSupermarketByNameAsync(trimmed, ct).ConfigureAwait(false);
        if (existing is not null)
        {
            return new QuickSupermarketResult(existing.Id, existing.Name, Created: false);
        }

        var created = await supermarkets.CreateSupermarketAsync(new CreateSupermarketDto(trimmed), ct).ConfigureAwait(false);
        logger.LogInformation("Supermarket created via MCP: {SupermarketName} (SupermarketId {SupermarketId})", created.Name, created.Id);
        return new QuickSupermarketResult(created.Id, created.Name, Created: true);
    }

    /// <summary>Registra un problema visto solo sulla foto (valore illeggibile, negozio mancante...). Non blocca nulla.</summary>
    public async Task<FoodIssueReportResult> ReportFoodIssueAsync(ReportFoodIssueRequest request, CancellationToken ct)
    {
        Guid? nutrientId = null;
        if (!string.IsNullOrWhiteSpace(request.Nutrient))
        {
            var template = await foods.GetFullFoodAsync(null, ct).ConfigureAwait(false)
                ?? throw new FoodDraftException("Nutrient catalog not available.");
            var aliases = await repository.GetAllAliasesAsync(ct).ConfigureAwait(false);
            var row = ResolveNutrient(request.Nutrient, template.Nutrients, aliases)
                ?? throw new FoodDraftException($"Unknown nutrient '{request.Nutrient}'. Check names with get_catalogs.");
            nutrientId = row.NutrientId;
        }

        return await issues
            .ReportAsync(request.FoodId, request.Code.Trim(), request.Message.Trim(), request.Severity, nutrientId, request.BatchId, ct)
            .ConfigureAwait(false);
    }

    /// <summary>Elenco dei problemi per i tool MCP.</summary>
    public async Task<IList<FoodIssueDto>> ListFoodIssuesAsync(Guid? foodId, Guid? batchId, string status, CancellationToken ct)
    {
        if (!FoodIssueStatusFilter.IsValid(status))
        {
            throw new FoodDraftException($"status must be '{FoodIssueStatusFilter.Open}', '{FoodIssueStatusFilter.Resolved}' or '{FoodIssueStatusFilter.All}'.");
        }

        return await issues.ListForMcpAsync(status, batchId, foodId, ct).ConfigureAwait(false);
    }

    public async Task<QuickBrandResult> QuickAddBrandAsync(string name, CancellationToken ct)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length is 0 or > MaxBrandNameLength)
        {
            throw new FoodDraftException($"Brand name must be 1-{MaxBrandNameLength} characters.");
        }

        var existing = (await brands.GetBrandsAsync(ct).ConfigureAwait(false))
            .FirstOrDefault(b => string.Equals(b.Name.Trim(), trimmed, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            return new QuickBrandResult(existing.Id, existing.Name, Created: false);
        }

        var created = await brands.CreateBrandAsync(new CreateBrandDto(trimmed), mcpOptions.Value.OwnerId, ct).ConfigureAwait(false);
        logger.LogInformation("Brand created via MCP: {BrandName} (BrandId {BrandId})", created.Name, created.Id);
        return new QuickBrandResult(created.Id, created.Name, Created: true);
    }

    /// <summary>
    /// Crea le misure della bozza dopo il salvataggio dell'alimento. Un errore su una misura (nome duplicato, scrittura
    /// fallita) diventa un avviso: l'alimento è già salvato e non va ripetuto.
    /// </summary>
    private async Task<(IList<PortionMeasureDto> Created, IList<string> Warnings)> CreateMeasuresAsync(
        Guid foodId, IList<PlannedMeasure> planned, Guid callerId, CancellationToken ct)
    {
        var created = new List<PortionMeasureDto>();
        var warnings = new List<string>();
        var order = 0;
        foreach (var m in planned)
        {
            if (m.Exists)
            {
                warnings.Add($"Measure '{m.Name}' already exists on this food: kept as is.");
                continue;
            }

            try
            {
                var result = await measures
                    .CreateForFoodAsync(foodId, new PortionMeasureRequest(m.Name, m.Grams, order++), callerId, ct)
                    .ConfigureAwait(false);
                if (result.Status == PortionMeasureStatus.Ok && result.Measure is not null)
                {
                    created.Add(result.Measure);
                }
                else
                {
                    warnings.Add($"Measure '{m.Name}' not created ({result.Status}).");
                }
            }
            catch (DbUpdateException ex)
            {
                logger.LogError(ex, "Measure not created: {MeasureName} (FoodId {FoodId})", m.Name, foodId);
                warnings.Add($"Measure '{m.Name}' could not be saved.");
            }
        }

        if (warnings.Count > 0)
        {
            logger.LogWarning("Food saved with measure warnings: {WarningCount} (FoodId {FoodId})", warnings.Count, foodId);
        }

        return (created, warnings);
    }

    /// <summary>
    /// Salva i warning del salvataggio come problemi dell'alimento. Il salvataggio dell'alimento è già avvenuto:
    /// se i problemi non si scrivono lo dice il messaggio, senza far ripetere un create che troverebbe il nome occupato.
    /// </summary>
    private async Task<(IList<FoodIssueSummary> Saved, string Message)> SaveIssuesAsync(
        Guid foodId, BuiltDraft built, Guid? batchId, bool closeMissing, string message, CancellationToken ct)
    {
        try
        {
            var saved = await issues.SyncFromDraftAsync(foodId, built.Warnings, batchId, closeMissing, ct).ConfigureAwait(false);
            return (saved, message);
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Food saved but issues could not be stored (FoodId {FoodId})", foodId);
            var unsaved = built.Warnings.Select(w => new FoodIssueSummary(w.Warning.Code, w.Warning.Message)).ToList();
            return (unsaved, message + " The food was saved, but its warnings could not be stored as issues.");
        }
    }

    private async Task<BuiltDraft> BuildAsync(FoodDraft draft, Guid? foodId, CancellationToken ct, bool showMandatoryZeros = false)
    {
        var current = await foods.GetFullFoodAsync(foodId, ct).ConfigureAwait(false)
            ?? throw new FoodDraftException($"Food {foodId} not found.");
        var context = await LoadContextAsync(ct).ConfigureAwait(false);
        var savedMeasures = foodId is { } measuresFoodId
            ? await measures.GetForFoodAsync(measuresFoodId, ct).ConfigureAwait(false) ?? []
            : [];
        var plannedMeasures = FoodDraftCalculator.ResolveMeasures(draft, savedMeasures);
        var errors = new List<string>();
        var warnings = new List<DraftWarning>();
        var nutrientsGiven = draft.Nutrients is { Count: > 0 };

        var name = draft.Name?.Trim() ?? current.Name;
        if (string.IsNullOrWhiteSpace(name))
        {
            errors.Add("Name is required for a new food.");
        }

        var unitId = current.UnitOfMeasureId;
        if (draft.ReferenceUnit is { } referenceUnit)
        {
            var abbreviation = referenceUnit == FoodReferenceUnit.Milliliters ? MillilitersAbbreviation : GramsAbbreviation;
            var unit = context.Units.FirstOrDefault(u => u.Abbreviation == abbreviation);
            if (unit is null)
            {
                errors.Add($"Unit '{abbreviation}' missing from the catalog.");
            }
            else
            {
                unitId = unit.Id;
            }
        }

        // I valori arrivano per 100: un alimento esistente salvato su un'altra quantità non si corregge da qui.
        var quantity = foodId is null ? FoodDraftCalculator.ReferenceQuantity : current.Quantity;
        if (nutrientsGiven && quantity != FoodDraftCalculator.ReferenceQuantity)
        {
            errors.Add($"This food is stored per {quantity:0.##}, not per 100: update its nutrients in the web app.");
        }

        var barcode = draft.Barcode is null ? current.Barcode : NullIfEmpty(draft.Barcode.Trim());

        var brandId = draft.BrandId ?? (current.BrandId == Guid.Empty ? null : current.BrandId);
        string? brandName = null;
        if (brandId is { } id)
        {
            brandName = (await brands.GetBrandAsync(id, ct).ConfigureAwait(false))?.Name;
            if (brandName is null)
            {
                errors.Add($"Brand {id} not found: use get_catalogs or quick_add_brand.");
            }
        }

        var categoryIds = (draft.CategoryIds ?? current.CategoryIds ?? []).Distinct().ToList();
        var categoryNames = ResolveNames(categoryIds, context.Categories.ToDictionary(c => c.Id, c => c.Name), "Category", errors);
        var supermarketIds = (draft.SupermarketIds ?? current.SupermarketIds ?? []).Distinct().ToList();
        var supermarketNames = ResolveNames(supermarketIds, context.Supermarkets.ToDictionary(s => s.Id, s => s.Name), "Supermarket", errors);

        var rows = current.Nutrients
            .Select(n => new NutrientsGetForFoodCreatingInfo
            {
                NutrientId = n.NutrientId,
                Name = n.Name,
                PositionOrder = n.PositionOrder,
                UnitOfMeasureId = n.UnitOfMeasureId,
                Quantity = n.Quantity,
            })
            .ToList();

        var fromLabel = new Dictionary<Guid, (string Label, bool Uncertain)>();
        var basisSuffix = draft.Basis == NutrientBasis.PerServing
            ? $" per porzione da {draft.ServingSize:0.##}"
            : " per 100";

        foreach (var item in draft.Nutrients ?? [])
        {
            var row = ResolveNutrient(item.Nutrient, rows, context.Aliases);
            if (row is null)
            {
                errors.Add($"Unknown nutrient '{item.Nutrient}'.");
                continue;
            }

            if (fromLabel.ContainsKey(row.NutrientId))
            {
                errors.Add($"Nutrient '{row.Name}' given twice.");
                continue;
            }

            var targetUnit = UnitAbbreviation(context, row.UnitOfMeasureId);
            decimal converted;
            try
            {
                converted = await conversions.ConvertAsync(item.Value, FoodDraftCalculator.NormalizeUnit(item.Unit), targetUnit).ConfigureAwait(false);
            }
            catch (NotSupportedException)
            {
                errors.Add($"'{row.Name}': cannot convert '{item.Unit}' to '{DisplayUnit(targetUnit)}'.");
                continue;
            }

            var per100 = FoodDraftCalculator.RoundForStorage(FoodDraftCalculator.ToPer100(converted, draft.Basis!, draft.ServingSize));
            if (per100 > FoodDraftCalculator.MaxStoredValue)
            {
                errors.Add($"'{row.Name}': {per100} {DisplayUnit(targetUnit)} per 100 exceeds the storable maximum.");
                continue;
            }

            row.Quantity = per100;
            fromLabel[row.NutrientId] = ($"{item.Value:0.###} {item.Unit.Trim()}{basisSuffix}", item.Uncertain);
        }

        if (errors.Count > 0)
        {
            throw new FoodDraftException(string.Join(" ", errors) + " Check names and ids with get_catalogs.");
        }

        var shown = rows
            .Where(r => r.Quantity != 0 || fromLabel.ContainsKey(r.NutrientId))
            .OrderBy(r => r.PositionOrder)
            .ToList();

        // Le righe elencate: con showMandatoryZeros anche i 7 nutrienti obbligatori UE a 0. I controlli di
        // coerenza restano sui soli valori presenti (`shown`): uno zero "non dichiarato" non è un dato.
        var listed = showMandatoryZeros
            ? rows
                .Where(r => r.Quantity != 0
                    || fromLabel.ContainsKey(r.NutrientId)
                    || (r.Name is not null && FoodDraftCalculator.MandatoryNutrientNames.Contains(r.Name, StringComparer.OrdinalIgnoreCase)))
                .OrderBy(r => r.PositionOrder)
                .ToList()
            : shown;

        var per100ByName = shown
            .Where(r => r.Name is not null)
            .ToDictionary(r => r.Name!, r => r.Quantity, StringComparer.OrdinalIgnoreCase);
        var referenceLabel = UnitAbbreviation(context, unitId) == MillilitersAbbreviation ? FoodReferenceUnit.Milliliters : FoodReferenceUnit.Grams;
        warnings.AddRange(FoodDraftCalculator.CheckCoherence(per100ByName, referenceLabel).Select(w => new DraftWarning(w, null)));

        if (draft.Basis == NutrientBasis.PerServing && nutrientsGiven)
        {
            warnings.Add(new DraftWarning(
                new FoodWarning(
                    FoodIssueCodes.ServingConverted,
                    null,
                    $"Valori convertiti dalla porzione di {draft.ServingSize:0.##} {referenceLabel} a 100 {referenceLabel}."),
                null));
        }

        warnings.AddRange(shown
            .Where(r => fromLabel.TryGetValue(r.NutrientId, out var info) && info.Uncertain)
            .Select(r => new DraftWarning(
                new FoodWarning(FoodIssueCodes.UncertainValue, r.Name, $"Valore incerto da verificare: {r.Name}."),
                r.NutrientId)));

        var food = new FoodInfo(foodId ?? Guid.Empty, name, quantity, barcode, brandId, unitId, rows, supermarketIds, categoryIds);
        var lines = listed
            .Select(r => new FoodDraftNutrientLine(
                r.Name ?? string.Empty,
                r.Quantity,
                DisplayUnit(UnitAbbreviation(context, r.UnitOfMeasureId)),
                fromLabel.TryGetValue(r.NutrientId, out var info) ? info.Label : null,
                fromLabel.TryGetValue(r.NutrientId, out var flag) && flag.Uncertain))
            .ToList();

        var structured = warnings.Select(w => w.Warning).ToList();
        var preview = new FoodDraftPreview(
            foodId, name, $"{quantity:0.##} {referenceLabel}", brandName, barcode,
            categoryNames, supermarketNames, lines, structured.Select(w => w.Message).ToList(), [], ConfirmationToken: null,
            Issues: structured,
            Measures: plannedMeasures
                .Select(m => new FoodDraftMeasureLine(
                    m.Name,
                    m.Grams,
                    m.Origin,
                    m.Exists ? "Already on this food: will be kept as is, not created." : null))
                .ToList());

        return new BuiltDraft(food, preview, warnings, plannedMeasures, savedMeasures);
    }

    private async Task<DraftContext> LoadContextAsync(CancellationToken ct)
    {
        var unitList = await units.GetUnitsOfMeasuresAsync(ct).ConfigureAwait(false);
        var aliases = await repository.GetAllAliasesAsync(ct).ConfigureAwait(false);
        var categoryList = await categories.GetCategoriesAsync(ct).ConfigureAwait(false);
        var supermarketList = await supermarkets.GetSupermarketsAsync(ct).ConfigureAwait(false);
        return new DraftContext(unitList, aliases, categoryList, supermarketList);
    }

    private void EnsureConfirmed(BuiltDraft built, Guid? foodId, string confirmationToken)
    {
        var expected = FoodDraftCalculator.ComputeToken(built.Food, foodId, TokenKey(), built.Measures);
        if (!FoodDraftCalculator.TokensMatch(expected, confirmationToken))
        {
            throw new FoodDraftException("Confirmation token missing or not matching this data: call preview_food with the final values, show the summary to the user and use the new token only after the user confirms.");
        }
    }

    private byte[] TokenKey()
    {
        var apiKey = mcpOptions.Value.ApiKey;
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new FoodDraftException("MCP is not configured.");
        }

        return SHA256.HashData(Encoding.UTF8.GetBytes(TokenKeyPurpose + apiKey));
    }

    private static NutrientsGetForFoodCreatingInfo? ResolveNutrient(
        string text, IList<NutrientsGetForFoodCreatingInfo> rows, Dictionary<string, NutrientAlias> aliases)
    {
        var trimmed = text.Trim();
        if (Guid.TryParse(trimmed, out var id))
        {
            return rows.FirstOrDefault(r => r.NutrientId == id);
        }

        return MatchNameOrAlias(trimmed, rows, aliases)
            ?? MatchNameOrAlias(SimplifyLabel(trimmed), rows, aliases);
    }

    private static NutrientsGetForFoodCreatingInfo? MatchNameOrAlias(
        string text, IList<NutrientsGetForFoodCreatingInfo> rows, Dictionary<string, NutrientAlias> aliases)
    {
        var byName = rows.FirstOrDefault(r => string.Equals(r.Name?.Trim(), text, StringComparison.OrdinalIgnoreCase));
        if (byName is not null)
        {
            return byName;
        }

        return aliases.TryGetValue(text, out var alias)
            ? rows.FirstOrDefault(r => r.NutrientId == alias.NutrientId)
            : null;
    }

    /// <summary>Toglie "di cui" iniziale e le parentesi: "di cui zuccheri" → "zuccheri", "Sodio (Na)" → "Sodio".</summary>
    private static string SimplifyLabel(string text) =>
        ParenthesesRegex().Replace(LeadingOfWhichRegex().Replace(text, string.Empty), string.Empty).Trim();

    private static List<string> ResolveNames(IList<Guid> ids, Dictionary<Guid, string> catalog, string kind, List<string> errors)
    {
        var names = new List<string>();
        foreach (var id in ids)
        {
            if (catalog.TryGetValue(id, out var name))
            {
                names.Add(name);
            }
            else
            {
                errors.Add($"{kind} {id} not found.");
            }
        }

        return names;
    }

    private static string UnitAbbreviation(DraftContext context, Guid unitId) =>
        context.Units.FirstOrDefault(u => u.Id == unitId)?.Abbreviation ?? string.Empty;

    private static string DisplayUnit(string abbreviation) =>
        abbreviation == GramsAbbreviation ? FoodReferenceUnit.Grams : abbreviation;

    private static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;

    [GeneratedRegex(@"^di\s+cui\s+", RegexOptions.IgnoreCase)]
    private static partial Regex LeadingOfWhichRegex();

    [GeneratedRegex(@"\s*\([^)]*\)")]
    private static partial Regex ParenthesesRegex();
}
