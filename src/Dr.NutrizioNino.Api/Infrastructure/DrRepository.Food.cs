using System.Linq.Expressions;
using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Api.Infrastructure.Models;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Models.Dto;
using Microsoft.EntityFrameworkCore;

namespace Dr.NutrizioNino.Api.Infrastructure;

public partial class DrRepository
{
    public async Task<Food> CreateFoodAsync(CreateFoodDto newFoodDto, CancellationToken ct = default)
    {
        var newFood = ModelsFactory.CreateFood(newFoodDto);
        drContext.Foods.Add(newFood);
        await drContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return newFood;
    }

    /// <summary>
    /// Cancellazione logica dell'alimento (IsDeleted): il telefono la riceve come tombstone al pull.
    /// False se l'alimento è ingrediente di una ricetta attiva (prima il vincolo FK bloccava la cancellazione).
    /// Le voci di diario che lo usavano tornano provvisorie (FoodId null), come faceva ON DELETE SET NULL.
    /// </summary>
    public async Task<bool> DeleteFoodAsync(Guid id, CancellationToken ct = default)
    {
        // Ingrediente di una ricetta non cancellata: la ricetta perderebbe l'ingrediente
        var usedInRecipe = await drContext.RecipeIngredients!
            .AnyAsync(ri => ri.FoodId == id, ct)
            .ConfigureAwait(false);
        if (usedInRecipe)
        {
            return false;
        }

        var record = await drContext.Foods
            .FirstOrDefaultAsync(f => f.Id == id, ct)
            .ConfigureAwait(false);
        if (record is null)
        {
            return true;
        }

        // Voci di diario (di tutti gli utenti) che puntano all'alimento: tracciate, così UpdatedAt si aggiorna
        var diaryEntries = await drContext.FoodDiaryEntries!
            .Where(e => e.FoodId == id)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        foreach (var entry in diaryEntries)
        {
            entry.FoodId = null;
        }

        record.IsDeleted = true;
        await drContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return true;
    }

    public async Task<IList<TResult>> GetFoodsAsync<TResult>(
        Expression<Func<Food, TResult>> selector,
        CancellationToken ct = default) =>
        await drContext.Foods
            .AsNoTracking()
            .Select(selector)
            .ToListAsync(ct)
            .ConfigureAwait(false);

    public async Task<TResult?> GetFoodAsync<TResult>(
        Guid id,
        Expression<Func<Food, TResult>> selector,
        CancellationToken ct = default) =>
        await drContext.Foods
            .AsNoTracking()
            .Where(f => f.Id == id)
            .Select(selector)
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

    internal async Task<Food?> GetFoodAsync(Guid id, CancellationToken ct = default) =>
        await drContext.Foods
            .AsNoTracking()
            .Include(f => f.FoodSupermarkets)
            .Include(f => f.FoodCategories)
            .FirstOrDefaultAsync(x => x.Id == id, ct)
            .ConfigureAwait(false);

    public async Task<bool> UpdateFoodAsync(Food food, CancellationToken ct = default)
    {
        var record = await drContext.Foods.FindAsync(new object?[] { food.Id }, ct).ConfigureAwait(false);
        if (record is null)
        {
            return false;
        }

        record.Name = food.Name;
        record.Quantity = food.Quantity;
        record.Barcode = food.Barcode;
        record.BrandId = food.BrandId;
        record.UnitOfMeasureId = food.UnitOfMeasureId;

        await drContext.SaveChangesAsync(ct).ConfigureAwait(false);

        return true;
    }

    /// <summary>
    /// Righe del dashboard alimenti filtrate in SQL: nome parziale, marche, categorie e supermercati.
    /// Valori della stessa lista in OR, filtri diversi in AND; un filtro vuoto non restringe nulla.
    /// </summary>
    public async Task<IList<FoodDashboardInfo>> GetFoodsDashboardAsync(FoodDashboardFilter filter, CancellationToken ct = default) =>
        await QueryFoodsDashboard(filter)
            .OrderBy(f => f.Name)
            .ToListAsync(ct)
            .ConfigureAwait(false);

    /// <summary>
    /// Una pagina del dashboard alimenti con gli stessi filtri di <see cref="GetFoodsDashboardAsync"/>, ordinata per nome e poi per id
    /// (ordine stabile tra le pagine). Conteggio e pagina sono due query in serie sullo stesso DbContext, che non è thread-safe.
    /// </summary>
    public async Task<PagedResult<FoodDashboardInfo>> GetFoodsDashboardPageAsync(FoodDashboardFilter filter, DashboardPage page, CancellationToken ct = default)
    {
        var query = QueryFoodsDashboard(filter);
        var totalCount = await query.CountAsync(ct).ConfigureAwait(false);
        var items = await query
            .OrderBy(f => f.Name)
            .ThenBy(f => f.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return new PagedResult<FoodDashboardInfo>(items, totalCount, page.Page, page.PageSize);
    }

    private IQueryable<FoodDashboardInfo> QueryFoodsDashboard(FoodDashboardFilter filter)
    {
        IQueryable<FoodDashboardInfo> query = drContext.FoodsDashboard!.AsNoTracking();

        if (filter.Name is { } name)
        {
            query = query.Where(f => EF.Functions.Like(f.Name!, $"%{name}%"));
        }

        // Marche, categorie e supermercati non sono id nella vista: sottoquery sulle tabelle di origine
        if (filter.BrandIds.Count > 0)
        {
            var brandIds = filter.BrandIds;
            query = query.Where(f => drContext.Foods!.Any(food =>
                food.Id == f.Id && food.BrandId.HasValue && brandIds.Contains(food.BrandId.Value)));
        }

        if (filter.CategoryIds.Count > 0)
        {
            var categoryIds = filter.CategoryIds;
            query = query.Where(f => drContext.FoodCategories!.Any(fc =>
                fc.FoodId == f.Id && categoryIds.Contains(fc.CategoryId)));
        }

        if (filter.SupermarketIds.Count > 0)
        {
            var supermarketIds = filter.SupermarketIds;
            query = query.Where(f => drContext.FoodSupermarkets!.Any(fs =>
                fs.FoodId == f.Id && supermarketIds.Contains(fs.SupermarketId)));
        }

        return query;
    }

    /// <summary>Returns up to <paramref name="take"/> foods whose name contains <paramref name="query"/>, prefix matches first.</summary>
    public async Task<IList<FoodSuggestionDto>> GetSimilarFoodNamesAsync(string query, int take, CancellationToken ct = default) =>
        // Query mirata (no navigation, no tracking): usata per il typeahead durante la digitazione del nome alimento.
        await drContext.Foods
            .AsNoTracking()
            .Where(f => EF.Functions.Like(f.Name, $"%{query}%"))
            .OrderByDescending(f => f.Name.ToLower().StartsWith(query.ToLower()))
            .ThenBy(f => f.Name)
            .Take(take)
            .Select(f => new FoodSuggestionDto(f.Id, f.Name, f.Brand != null ? f.Brand.Name : null))
            .ToListAsync(ct)
            .ConfigureAwait(false);

    internal async Task<FoodDashboardInfo?> GetFoodDashboardAsync(Guid id, CancellationToken ct = default) =>
        await drContext.FoodsDashboard
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == id, ct)
            .ConfigureAwait(false);

    internal async Task<Guid> InsertFullFoodAsync(Food food, CancellationToken ct = default)
    {
        drContext.Foods.Add(food);
        await drContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return food.Id;
    }

    public async Task<Guid?> GetFoodOwnerIdAsync(Guid id, CancellationToken ct = default) =>
        await drContext.Foods
            .AsNoTracking()
            .Where(f => f.Id == id)
            .Select(f => f.OwnerId)
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

    public async Task<bool> IsFoodNameTakenAsync(string name, Guid? excludeId = null, CancellationToken ct = default) =>
        await drContext.Foods
            .AnyAsync(f => f.Name.ToLower() == name.ToLower() && (!excludeId.HasValue || f.Id != excludeId.Value), ct)
            .ConfigureAwait(false);

    public async Task<bool> UpdateFullFoodAsync(Food food, CancellationToken ct = default)
    {
        var record = await drContext.Foods
            .Include(f => f.FoodsNutrients)
            .Include(f => f.FoodSupermarkets)
            .Include(f => f.FoodCategories)
            .FirstOrDefaultAsync(f => f.Id == food.Id, ct)
            .ConfigureAwait(false);

        if (record is null)
        {
            return false;
        }

        var nutrientsChanged = record.FoodsNutrients.Count != food.FoodsNutrients.Count
            || record.FoodsNutrients.Any(existing => food.FoodsNutrients
                .All(n => n.NutrientId != existing.NutrientId || n.Quantity != existing.Quantity));

        record.Name = food.Name;
        record.Quantity = food.Quantity;
        record.Barcode = food.Barcode;
        record.BrandId = food.BrandId;
        record.UnitOfMeasureId = food.UnitOfMeasureId;

        drContext.FoodsNutrients.RemoveRange(record.FoodsNutrients);
        drContext.FoodsNutrients.AddRange(food.FoodsNutrients);

        drContext.FoodSupermarkets.RemoveRange(record.FoodSupermarkets);
        drContext.FoodSupermarkets.AddRange(food.FoodSupermarkets);

        drContext.FoodCategories.RemoveRange(record.FoodCategories);
        drContext.FoodCategories.AddRange(food.FoodCategories);

        await drContext.SaveChangesAsync(ct).ConfigureAwait(false);

        if (nutrientsChanged)
        {
            await MarkRecipesStaleByFoodIdAsync(food.Id, ct).ConfigureAwait(false);
        }

        return true;
    }
}
