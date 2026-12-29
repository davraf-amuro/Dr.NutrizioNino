using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Infrastructure.Models;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Validators;
using Dr.NutrizioNino.Models.Dto;

namespace Dr.NutrizioNino.Api.Services;

public class RecipeService(DrRepository drRepository, ILogger<RecipeService> logger)
{
    private const string CloneSuffix = " (copia)";
    private const int MaxCloneAttempts = 100;
    private const int MinSearchLength = 2;
    private const int MaxSuggestions = 8;

    public async Task<RecipeDetailDto?> GetRecipeDetailAsync(Guid id, CancellationToken ct = default) =>
        await drRepository.GetRecipeByIdAsync(id, ct).ConfigureAwait(false);

    public async Task<bool> IsRecipeNameTakenAsync(string name, CancellationToken ct = default) =>
        await drRepository.IsRecipeNameTakenAsync(name, ct).ConfigureAwait(false);

    /// <summary>Fino a 8 ricette con nome simile alla ricerca; lista vuota sotto i 2 caratteri.</summary>
    public async Task<IList<RecipeSuggestionDto>> FindSimilarNamesAsync(string? query, CancellationToken ct = default) =>
        string.IsNullOrWhiteSpace(query) || query.Trim().Length < MinSearchLength
            ? []
            : await drRepository.GetSimilarRecipeNamesAsync(query.Trim(), MaxSuggestions, ct).ConfigureAwait(false);

    public async Task<Guid?> GetOwnerIdAsync(Guid id, CancellationToken ct = default) =>
        await drRepository.GetRecipeOwnerIdAsync(id, ct).ConfigureAwait(false);

    public async Task<(RecipeDetailDto? Dto, string? Error)> CreateRecipeAsync(CreateRecipeDto dto, Guid? ownerId = null, CancellationToken ct = default) =>
        await CreateRecipeWithIdAsync(dto, ownerId, recipeId: null, ct).ConfigureAwait(false);

    /// <summary>
    /// Crea la ricetta con un id deciso dal chiamante (sync dal telefono: l'id generato offline rende il push idempotente).
    /// Con <paramref name="recipeId"/> nullo l'id è generato qui. Nutrienti e peso sono sempre ricalcolati dal server.
    /// Il peso cotto, se presente, diventa il peso effettivo: i nutrienti totali non cambiano.
    /// </summary>
    public async Task<(RecipeDetailDto? Dto, string? Error)> CreateRecipeWithIdAsync(CreateRecipeDto dto, Guid? ownerId, Guid? recipeId, CancellationToken ct = default)
    {
        if (dto.Ingredients.Count == 0)
        {
            return (null, "La ricetta deve avere almeno un ingrediente.");
        }

        var foodIds = dto.Ingredients.Select(i => i.FoodId).Distinct().ToList();
        var foods = (await drRepository.GetFoodsByIdsAsync(foodIds, ct)).ToList();

        var missingCount = foodIds.Except(foods.Select(f => f.Id)).Count();
        if (missingCount > 0)
        {
            return (null, $"{missingCount} alimento/i non trovato/i.");
        }

        var allNutrients = (await drRepository.GetNutrientsForFoodsAsync(foodIds, ct)).ToList();
        var totalWeight = dto.Ingredients.Sum(i => i.QuantityGrams);

        var contributions = new Dictionary<Guid, (Guid UomId, decimal Total)>();
        foreach (var ingredient in dto.Ingredients)
        {
            foreach (var fn in allNutrients.Where(n => n.FoodId == ingredient.FoodId))
            {
                var added = fn.Quantity * (ingredient.QuantityGrams / 100m);
                if (contributions.TryGetValue(fn.NutrientId, out var existing))
                {
                    contributions[fn.NutrientId] = (existing.UomId, existing.Total + added);
                }
                else
                {
                    contributions[fn.NutrientId] = (fn.UnitOfMeasureId, added);
                }
            }
        }

        var newRecipeId = recipeId ?? Guid.NewGuid();
        var recipe = new Recipe
        {
            Id = newRecipeId,
            Name = dto.Name,
            WeightGrams = dto.CookedWeightGrams ?? totalWeight,
            CookedWeightGrams = dto.CookedWeightGrams,
            UnitOfMeasureId = Constants.GetDefaultUnitOfMeasure(),
            IsNutritionStale = false,
            NutrientsCalculatedAt = DateTime.UtcNow,
            OwnerId = ownerId
        };

        foreach (var kv in contributions)
        {
            recipe.RecipeNutrients.Add(new RecipeNutrient
            {
                RecipeId = newRecipeId,
                NutrientId = kv.Key,
                UnitOfMeasureId = kv.Value.UomId,
                Quantity = Math.Round(kv.Value.Total, 2)
            });
        }

        var ingredients = dto.Ingredients.Select(i => new RecipeIngredient
        {
            RecipeId = newRecipeId,
            FoodId = i.FoodId,
            QuantityGrams = i.QuantityGrams
        }).ToList();

        await drRepository.CreateRecipeAsync(recipe, ingredients, ct).ConfigureAwait(false);
        var detail = await drRepository.GetRecipeByIdAsync(newRecipeId, ct).ConfigureAwait(false);
        return (detail, null);
    }

    /// <summary>
    /// Confronta le ricette richieste proiettando i nutrienti sulla quantità indicata per ciascuna.
    /// Operazione di sola lettura: non modifica peso né nutrienti persistiti.
    /// Restituisce null se anche una sola ricetta non esiste.
    /// </summary>
    public async Task<RecipeComparisonDto?> CompareRecipesAsync(CompareRecipesRequest request, CancellationToken ct = default)
    {
        var recipeIds = request.Items.Select(i => i.RecipeId).ToList();

        // Una sola lettura per tutte le ricette da confrontare.
        var recipes = (await drRepository.GetRecipesForComparisonAsync(recipeIds, ct).ConfigureAwait(false))
            .ToDictionary(r => r.Id);

        if (recipeIds.Any(id => !recipes.ContainsKey(id)))
        {
            return null;
        }

        var items = new List<RecipeComparisonItemDto>(request.Items.Count);
        foreach (var item in request.Items)
        {
            var recipe = recipes[item.RecipeId];

            // Peso base non valorizzato: il fattore di scala non è calcolabile, si restituisce l'elenco vuoto.
            List<RecipeComparisonNutrientDto> nutrients = recipe.WeightGrams <= 0
                ? []
                : ScaleNutrients(recipe, item.QuantityGrams);

            items.Add(new RecipeComparisonItemDto(
                recipe.Id,
                recipe.Name,
                recipe.WeightGrams,
                item.QuantityGrams,
                recipe.IsNutritionStale,
                nutrients));
        }

        return new RecipeComparisonDto(items);
    }

    /// <summary>
    /// Proietta i nutrienti della ricetta sulla quantità richiesta.
    /// Il fattore resta a piena precisione decimal: l'arrotondamento avviene solo sul valore finale.
    /// </summary>
    private static List<RecipeComparisonNutrientDto> ScaleNutrients(Recipe recipe, decimal quantityGrams)
    {
        var factor = quantityGrams / recipe.WeightGrams;

        return recipe.RecipeNutrients
            .OrderBy(rn => rn.Nutrient.PositionOrder)
            .Select(rn => new RecipeComparisonNutrientDto(
                rn.NutrientId,
                rn.Nutrient.Name,
                rn.Nutrient.PositionOrder,
                rn.UnitOfMeasureId,
                Math.Round(rn.Quantity * factor, 2)))
            .ToList();
    }

    public async Task<IList<RecipeDashboardInfo>> GetRecipesDashboardAsync(RecipeDashboardFilter filter, CancellationToken ct = default) =>
        (await drRepository.GetRecipesDashboardAsync(filter, ct).ConfigureAwait(false)).ToList();

    public async Task<PagedResult<RecipeDashboardInfo>> GetRecipesDashboardPageAsync(RecipeDashboardFilter filter, DashboardPage page, CancellationToken ct = default) =>
        await drRepository.GetRecipesDashboardPageAsync(filter, page, ct).ConfigureAwait(false);

    public async Task DeleteRecipeAsync(Guid id, CancellationToken ct = default) =>
        await drRepository.DeleteRecipeAsync(id, ct).ConfigureAwait(false);

    /// <summary>
    /// Ricalcola calorie e nutrienti della ricetta a partire dagli ingredienti correnti.
    /// Azzera IsNutritionStale e aggiorna NutrientsCalculatedAt.
    /// </summary>
    public async Task<(bool Found, string? Error)> RecalculateRecipeAsync(Guid id, CancellationToken ct = default)
    {
        var recipe = await drRepository.GetRecipeWithIngredientsAsync(id, ct).ConfigureAwait(false);
        if (recipe is null)
        {
            return (false, null);
        }

        if (recipe.RecipeIngredients.Count == 0)
        {
            return (true, "La ricetta non ha ingredienti: nessun ricalcolo effettuato.");
        }

        var foodIds = recipe.RecipeIngredients.Select(ri => ri.FoodId).Distinct().ToList();
        var foods = (await drRepository.GetFoodsByIdsAsync(foodIds, ct)).ToList();
        var allNutrients = (await drRepository.GetNutrientsForFoodsAsync(foodIds, ct)).ToList();

        // Il peso cotto è un dato dell'utente: il ricalcolo aggiorna i nutrienti e lo conserva
        var weight = recipe.CookedWeightGrams ?? recipe.RecipeIngredients.Sum(ri => ri.QuantityGrams);

        var contributions = new Dictionary<Guid, (Guid UomId, decimal Total)>();
        foreach (var ingredient in recipe.RecipeIngredients)
        {
            foreach (var fn in allNutrients.Where(n => n.FoodId == ingredient.FoodId))
            {
                var added = fn.Quantity * (ingredient.QuantityGrams / 100m);
                if (contributions.TryGetValue(fn.NutrientId, out var existing))
                {
                    contributions[fn.NutrientId] = (existing.UomId, existing.Total + added);
                }
                else
                {
                    contributions[fn.NutrientId] = (fn.UnitOfMeasureId, added);
                }
            }
        }

        var newNutrients = contributions.Select(kv => new RecipeNutrient
        {
            RecipeId = id,
            NutrientId = kv.Key,
            UnitOfMeasureId = kv.Value.UomId,
            Quantity = Math.Round(kv.Value.Total, 2)
        }).ToList();

        await drRepository.UpdateRecipeNutrientsAsync(id, weight, newNutrients, ct).ConfigureAwait(false);
        return (true, null);
    }

    /// <summary>
    /// Aggiorna il peso della ricetta. Se <paramref name="recalculate"/> è true ricalcola dagli ingredienti;
    /// altrimenti applica un rescaling proporzionale O(1) senza accedere ai Foods.
    /// </summary>
    public async Task<(bool Found, string? Error)> UpdateWeightAsync(Guid id, decimal newWeightGrams, bool recalculate, CancellationToken ct = default)
    {
        if (recalculate)
        {
            return await RecalculateRecipeAsync(id, ct).ConfigureAwait(false);
        }

        var found = await drRepository.RescaleRecipeAsync(id, newWeightGrams, ct).ConfigureAwait(false);
        return (found, null);
    }

    /// <summary>
    /// Ricalcola tutte le ricette con IsNutritionStale = true.
    /// Restituisce il numero di ricette aggiornate.
    /// </summary>
    public async Task<int> RecalculateAllStaleRecipesAsync(CancellationToken ct = default)
    {
        var staleIds = (await drRepository.GetStaleRecipeIdsAsync(ct).ConfigureAwait(false)).ToList();
        var count = 0;
        foreach (var staleId in staleIds)
        {
            var (found, _) = await RecalculateRecipeAsync(staleId, ct).ConfigureAwait(false);
            if (found)
            {
                count++;
            }
        }
        return count;
    }

    /// <summary>True se un'altra ricetta ha già questo nome.</summary>
    public async Task<bool> IsRecipeNameTakenByOtherAsync(string name, Guid excludeId, CancellationToken ct = default) =>
        await drRepository.IsRecipeNameTakenByOtherAsync(name, excludeId, ct).ConfigureAwait(false);

    /// <summary>
    /// Sostituisce nome, ingredienti e peso cotto della ricetta e ricalcola i nutrienti nella stessa transazione.
    /// Le simulazioni esistenti non cambiano: ne hanno una copia propria.
    /// Found = false se la ricetta non esiste; Error valorizzato se un alimento non esiste.
    /// </summary>
    public async Task<(bool Found, RecipeDetailDto? Dto, string? Error)> UpdateRecipeAsync(Guid id, UpdateRecipeRequest request, CancellationToken ct = default)
    {
        var foodIds = request.Ingredients.Select(i => i.FoodId).Distinct().ToList();
        var foods = (await drRepository.GetFoodsByIdsAsync(foodIds, ct).ConfigureAwait(false)).ToList();

        var missingCount = foodIds.Except(foods.Select(f => f.Id)).Count();
        if (missingCount > 0)
        {
            return (true, null, $"{missingCount} alimento/i non trovato/i.");
        }

        var allNutrients = (await drRepository.GetNutrientsForFoodsAsync(foodIds, ct).ConfigureAwait(false)).ToList();

        var contributions = new Dictionary<Guid, (Guid UomId, decimal Total)>();
        foreach (var ingredient in request.Ingredients)
        {
            foreach (var fn in allNutrients.Where(n => n.FoodId == ingredient.FoodId))
            {
                var added = fn.Quantity * (ingredient.QuantityGrams / 100m);
                contributions[fn.NutrientId] = contributions.TryGetValue(fn.NutrientId, out var existing)
                    ? (existing.UomId, existing.Total + added)
                    : (fn.UnitOfMeasureId, added);
            }
        }

        var ingredients = request.Ingredients.Select(i => new RecipeIngredient
        {
            RecipeId = id,
            FoodId = i.FoodId,
            QuantityGrams = i.QuantityGrams
        }).ToList();

        var nutrients = contributions.Select(kv => new RecipeNutrient
        {
            RecipeId = id,
            NutrientId = kv.Key,
            UnitOfMeasureId = kv.Value.UomId,
            Quantity = Math.Round(kv.Value.Total, 2)
        }).ToList();

        var weight = request.CookedWeightGrams ?? request.Ingredients.Sum(i => i.QuantityGrams);
        var found = await drRepository.UpdateRecipeAsync(id, request.Name.Trim(), weight, request.CookedWeightGrams, ingredients, nutrients, ct).ConfigureAwait(false);
        if (!found)
        {
            return (false, null, null);
        }

        logger.LogInformation("Ricetta {RecipeId} aggiornata: {IngredientCount} ingredienti, {WeightGrams} g", id, ingredients.Count, weight);
        var detail = await drRepository.GetRecipeByIdAsync(id, ct).ConfigureAwait(false);
        return (true, detail, null);
    }

    /// <summary>
    /// Copia una ricetta con gli stessi ingredienti e lo stesso peso cotto; i nutrienti sono ricalcolati come in creazione.
    /// Found = false se l'originale non esiste.
    /// </summary>
    public async Task<(bool Found, RecipeDetailDto? Detail, string? Error)> CloneRecipeAsync(Guid id, Guid? ownerId, CancellationToken ct = default)
    {
        // Legge dal DB l'originale con ingredienti e peso cotto
        var original = await GetRecipeDetailAsync(id, ct).ConfigureAwait(false);
        if (original is null)
        {
            return (false, null, null);
        }

        var cloneName = await GetUniqueCloneNameAsync(original.Name, ct).ConfigureAwait(false);
        var ingredients = original.Ingredients.Select(i => new RecipeIngredientDto(i.FoodId, i.QuantityGrams)).ToList();
        // Salva la copia come una ricetta nuova
        var (detail, error) = await CreateRecipeAsync(new CreateRecipeDto(cloneName, ingredients, original.CookedWeightGrams), ownerId, ct).ConfigureAwait(false);
        return (true, detail, error);
    }

    /// <summary>
    /// Nome libero per la copia: "Nome (copia)", poi "Nome (copia 2)", "Nome (copia 3)"…
    /// Tronca il nome di partenza per restare nel limite della colonna.
    /// </summary>
    public async Task<string> GetUniqueCloneNameAsync(string originalName, CancellationToken ct = default)
    {
        for (var n = 1; n <= MaxCloneAttempts; n++)
        {
            var suffix = n == 1 ? CloneSuffix : $" (copia {n})";
            var maxBase = UpdateRecipeRequestValidator.MaxNameLength - suffix.Length;
            var baseName = originalName.Length > maxBase ? originalName[..maxBase].TrimEnd() : originalName;
            var candidate = baseName + suffix;
            if (!await drRepository.IsRecipeNameTakenAsync(candidate, ct).ConfigureAwait(false))
            {
                return candidate;
            }
        }

        // Caso limite: più di 100 copie con lo stesso nome. Un suffisso casuale breve garantisce l'unicità.
        var fallbackSuffix = $" ({Guid.NewGuid().ToString("N")[..6]})";
        var fallbackBase = originalName.Length > UpdateRecipeRequestValidator.MaxNameLength - fallbackSuffix.Length
            ? originalName[..(UpdateRecipeRequestValidator.MaxNameLength - fallbackSuffix.Length)].TrimEnd()
            : originalName;
        return fallbackBase + fallbackSuffix;
    }
}
