using Dr.NutrizioNino.Api.Infrastructure.Models;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Models.Dto;
using Microsoft.EntityFrameworkCore;

namespace Dr.NutrizioNino.Api.Infrastructure;

public partial class DrRepository
{
    public async Task<IEnumerable<Food>> GetFoodsByIdsAsync(IList<Guid> foodIds, CancellationToken ct = default) =>
        await drContext.Foods
            .AsNoTracking()
            .Where(f => foodIds.Contains(f.Id))
            .ToListAsync(ct)
            .ConfigureAwait(false);

    public async Task<IEnumerable<FoodNutrient>> GetNutrientsForFoodsAsync(IList<Guid> foodIds, CancellationToken ct = default) =>
        await drContext.FoodsNutrients
            .AsNoTracking()
            .Where(fn => foodIds.Contains(fn.FoodId))
            .ToListAsync(ct)
            .ConfigureAwait(false);

    /// <summary>
    /// Carica in una sola query le ricette richieste con i soli nutrienti aggregati, per il confronto.
    /// Sola lettura: non tocca gli ingredienti e non scrive nulla.
    /// </summary>
    public async Task<IEnumerable<Recipe>> GetRecipesForComparisonAsync(IReadOnlyList<Guid> ids, CancellationToken ct = default) =>
        // Un solo round-trip con IN (@ids): niente N chiamate a GetRecipeByIdAsync, niente Include sugli ingredienti.
        await drContext.Recipes
            .AsNoTracking()
            .Where(r => ids.Contains(r.Id))
            .Include(r => r.RecipeNutrients).ThenInclude(rn => rn.Nutrient)
            .ToListAsync(ct)
            .ConfigureAwait(false);

    public async Task<RecipeDetailDto?> GetRecipeByIdAsync(Guid id, CancellationToken ct = default)
    {
        var recipe = await drContext.Recipes
            .AsNoTracking()
            .Include(r => r.RecipeNutrients).ThenInclude(rn => rn.Nutrient)
            .Include(r => r.RecipeIngredients).ThenInclude(ri => ri.Food)
            .FirstOrDefaultAsync(r => r.Id == id, ct)
            .ConfigureAwait(false);

        if (recipe is null)
        {
            return null;
        }

        var usageCount = await CountRecipeUsagesAsync(id, ct).ConfigureAwait(false);

        return new RecipeDetailDto(
            recipe.Id,
            recipe.Name,
            recipe.WeightGrams,
            recipe.RecipeIngredients
                .Select(ri => new RecipeDetailIngredientDto(ri.FoodId, ri.Food.Name, ri.QuantityGrams))
                .ToList(),
            recipe.RecipeNutrients
                .OrderBy(rn => rn.Nutrient.PositionOrder)
                .Select(rn => new RecipeDetailNutrientDto(rn.NutrientId, rn.Nutrient.Name, rn.Nutrient.PositionOrder, rn.UnitOfMeasureId, rn.Quantity))
                .ToList(),
            usageCount,
            recipe.CookedWeightGrams
        );
    }

    /// <summary>
    /// Numero di simulazioni giornaliere che contengono la ricetta (indice IX_DailySimulationEntries_Source).
    /// Le simulazioni copiano nome e nutrienti: il conteggio serve solo all'avviso in modifica.
    /// </summary>
    public async Task<int> CountRecipeUsagesAsync(Guid recipeId, CancellationToken ct = default) =>
        await drContext.DailySimulationEntries!
            .AsNoTracking()
            .Where(e => e.SourceType == DailySimulationSourceType.Recipe && e.SourceId == recipeId)
            .Select(e => e.SimulationId)
            .Distinct()
            .CountAsync(ct)
            .ConfigureAwait(false);

    /// <summary>True se un'altra ricetta (diversa da <paramref name="excludeId"/>) ha già questo nome, senza distinguere maiuscole.</summary>
    public async Task<bool> IsRecipeNameTakenByOtherAsync(string name, Guid excludeId, CancellationToken ct = default) =>
        await drContext.Recipes
            .AnyAsync(r => r.Id != excludeId && r.Name.ToLower() == name.ToLower(), ct)
            .ConfigureAwait(false);

    /// <summary>
    /// Sostituisce nome, pesi, ingredienti e nutrienti della ricetta in un'unica transazione; azzera il flag stale.
    /// Restituisce false se la ricetta non esiste.
    /// </summary>
    public async Task<bool> UpdateRecipeAsync(Guid recipeId, string name, decimal weightGrams, decimal? cookedWeightGrams, IList<RecipeIngredient> ingredients, IList<RecipeNutrient> nutrients, CancellationToken ct = default)
    {
        // Due SaveChanges (le righe nuove hanno le stesse chiavi di quelle eliminate): serve una transazione,
        // e con il retry attivo va eseguita tutta dentro la execution strategy.
        var strategy = drContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async token =>
        {
            // Ogni tentativo riparte da zero: il change tracker del tentativo fallito non corrisponde più al DB
            drContext.ChangeTracker.Clear();

            var record = await drContext.Recipes
                .Include(r => r.RecipeIngredients)
                .Include(r => r.RecipeNutrients)
                .FirstOrDefaultAsync(r => r.Id == recipeId, token)
                .ConfigureAwait(false);

            if (record is null)
            {
                return false;
            }

            await using var transaction = await drContext.Database.BeginTransactionAsync(token).ConfigureAwait(false);

            record.Name = name;
            record.WeightGrams = weightGrams;
            record.CookedWeightGrams = cookedWeightGrams;
            record.IsNutritionStale = false;
            record.NutrientsCalculatedAt = DateTime.UtcNow;

            drContext.RecipeIngredients.RemoveRange(record.RecipeIngredients);
            drContext.RecipeNutrients.RemoveRange(record.RecipeNutrients);
            await drContext.SaveChangesAsync(token).ConfigureAwait(false);

            // Copie nuove: EF collega le istanze aggiunte alle navigazioni, non si possono riusare al tentativo dopo
            drContext.RecipeIngredients.AddRange(ingredients.Select(i => new RecipeIngredient
            {
                RecipeId = i.RecipeId,
                FoodId = i.FoodId,
                QuantityGrams = i.QuantityGrams
            }));
            drContext.RecipeNutrients.AddRange(nutrients.Select(n => new RecipeNutrient
            {
                RecipeId = n.RecipeId,
                NutrientId = n.NutrientId,
                UnitOfMeasureId = n.UnitOfMeasureId,
                Quantity = n.Quantity
            }));
            await drContext.SaveChangesAsync(token).ConfigureAwait(false);

            await transaction.CommitAsync(token).ConfigureAwait(false);
            return true;
        }, ct).ConfigureAwait(false);
    }

    /// <summary>Carica la ricetta con i soli ingredienti, usata per il ricalcolo.</summary>
    internal async Task<Recipe?> GetRecipeWithIngredientsAsync(Guid id, CancellationToken ct = default) =>
        await drContext.Recipes
            .Include(r => r.RecipeIngredients)
            .FirstOrDefaultAsync(r => r.Id == id, ct)
            .ConfigureAwait(false);

    public async Task<Guid?> GetRecipeOwnerIdAsync(Guid id, CancellationToken ct = default) =>
        await drContext.Recipes
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => r.OwnerId)
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

    /// <summary>Fino a <paramref name="take"/> ricette il cui nome contiene <paramref name="query"/>, prima quelle che iniziano con la ricerca.</summary>
    public async Task<IList<RecipeSuggestionDto>> GetSimilarRecipeNamesAsync(string query, int take, CancellationToken ct = default) =>
        // Query mirata (no navigation, no tracking): usata dal tool MCP find_similar_recipes per evitare doppioni.
        await drContext.Recipes
            .AsNoTracking()
            .Where(r => EF.Functions.Like(r.Name, $"%{query}%"))
            .OrderByDescending(r => r.Name.ToLower().StartsWith(query.ToLower()))
            .ThenBy(r => r.Name)
            .Take(take)
            .Select(r => new RecipeSuggestionDto(r.Id, r.Name, r.WeightGrams))
            .ToListAsync(ct)
            .ConfigureAwait(false);

    public async Task<bool> IsRecipeNameTakenAsync(string name, CancellationToken ct = default) =>
        await drContext.Recipes
            .AnyAsync(r => r.Name.ToLower() == name.ToLower(), ct)
            .ConfigureAwait(false);

    public async Task<Guid> CreateRecipeAsync(Recipe recipe, IList<RecipeIngredient> ingredients, CancellationToken ct = default)
    {
        drContext.Recipes.Add(recipe);
        drContext.RecipeIngredients.AddRange(ingredients);
        await drContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return recipe.Id;
    }

    /// <summary>
    /// Cancellazione logica della ricetta (IsDeleted): ingredienti e nutrienti restano nel DB ma il filtro
    /// globale li nasconde insieme alla ricetta; il telefono riceve la cancellazione come tombstone al pull.
    /// </summary>
    public async Task DeleteRecipeAsync(Guid id, CancellationToken ct = default)
    {
        var record = await drContext.Recipes
            .FirstOrDefaultAsync(r => r.Id == id, ct)
            .ConfigureAwait(false);

        if (record is null)
        {
            return;
        }

        record.IsDeleted = true;
        await drContext.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    /// <summary>Righe del dashboard ricette, filtrate per nome parziale in SQL e ordinate per nome.</summary>
    public async Task<IEnumerable<RecipeDashboardInfo>> GetRecipesDashboardAsync(RecipeDashboardFilter filter, CancellationToken ct = default) =>
        await QueryRecipesDashboard(filter)
            .OrderBy(r => r.Name)
            .ToListAsync(ct)
            .ConfigureAwait(false);

    /// <summary>
    /// Una pagina del dashboard ricette filtrata per nome, ordinata per nome e poi per id (ordine stabile tra le pagine).
    /// Conteggio e pagina sono due query in serie sullo stesso DbContext, che non è thread-safe.
    /// </summary>
    public async Task<PagedResult<RecipeDashboardInfo>> GetRecipesDashboardPageAsync(RecipeDashboardFilter filter, DashboardPage page, CancellationToken ct = default)
    {
        var query = QueryRecipesDashboard(filter);
        var totalCount = await query.CountAsync(ct).ConfigureAwait(false);
        var items = await query
            .OrderBy(r => r.Name)
            .ThenBy(r => r.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return new PagedResult<RecipeDashboardInfo>(items, totalCount, page.Page, page.PageSize);
    }

    private IQueryable<RecipeDashboardInfo> QueryRecipesDashboard(RecipeDashboardFilter filter)
    {
        IQueryable<RecipeDashboardInfo> query = drContext.RecipesDashboard!.AsNoTracking();

        if (filter.Name is { } name)
        {
            query = query.Where(r => EF.Functions.Like(r.Name!, $"%{name}%"));
        }

        return query;
    }

    /// <summary>Aggiorna peso e nutrienti della ricetta in un'unica transazione; azzera il flag stale.</summary>
    public async Task<bool> UpdateRecipeNutrientsAsync(Guid recipeId, decimal newWeightGrams, IList<RecipeNutrient> newNutrients, CancellationToken ct = default)
    {
        var record = await drContext.Recipes
            .Include(r => r.RecipeNutrients)
            .FirstOrDefaultAsync(r => r.Id == recipeId, ct)
            .ConfigureAwait(false);

        if (record is null)
        {
            return false;
        }

        record.WeightGrams = newWeightGrams;
        record.IsNutritionStale = false;
        record.NutrientsCalculatedAt = DateTime.UtcNow;

        drContext.RecipeNutrients.RemoveRange(record.RecipeNutrients);
        drContext.RecipeNutrients.AddRange(newNutrients);

        await drContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return true;
    }

    /// <summary>Riscala proporzionalmente calorie e nutrienti al nuovo peso; non tocca gli ingredienti.</summary>
    public async Task<bool> RescaleRecipeAsync(Guid recipeId, decimal newWeightGrams, CancellationToken ct = default)
    {
        var record = await drContext.Recipes
            .Include(r => r.RecipeNutrients)
            .FirstOrDefaultAsync(r => r.Id == recipeId, ct)
            .ConfigureAwait(false);

        if (record is null)
        {
            return false;
        }

        if (record.WeightGrams == 0)
        {
            return false;
        }

        var ratio = newWeightGrams / record.WeightGrams;

        record.WeightGrams = newWeightGrams;

        foreach (var rn in record.RecipeNutrients)
        {
            rn.Quantity = Math.Round(rn.Quantity * ratio, 2);
        }

        await drContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return true;
    }

    /// <summary>Marca stale tutte le ricette che contengono il cibo specificato tra gli ingredienti.</summary>
    public async Task MarkRecipesStaleByFoodIdAsync(Guid foodId, CancellationToken ct = default) =>
        await drContext.Recipes
            .Where(r => r.RecipeIngredients.Any(ri => ri.FoodId == foodId))
            // ExecuteUpdate non passa dall'interceptor: UpdatedAt impostato qui per il pull del telefono
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.IsNutritionStale, true)
                .SetProperty(r => r.UpdatedAt, DateTime.UtcNow), ct)
            .ConfigureAwait(false);

    /// <summary>Restituisce gli id delle ricette con flag stale attivo.</summary>
    public async Task<IEnumerable<Guid>> GetStaleRecipeIdsAsync(CancellationToken ct = default) =>
        await drContext.Recipes
            .AsNoTracking()
            .Where(r => r.IsNutritionStale)
            .Select(r => r.Id)
            .ToListAsync(ct)
            .ConfigureAwait(false);
}
