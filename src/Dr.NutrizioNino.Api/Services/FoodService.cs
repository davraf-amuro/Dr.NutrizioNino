using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Infrastructure.Models;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Models.Dto;

namespace Dr.NutrizioNino.Api.Services;

public class FoodService(DrRepository drRepository)
{
    public async Task<Guid?> GetOwnerIdAsync(Guid id, CancellationToken ct = default) =>
        await drRepository.GetFoodOwnerIdAsync(id, ct).ConfigureAwait(false);

    public async Task<bool> IsFoodNameTakenAsync(string name, Guid? excludeId = null, CancellationToken ct = default) =>
        await drRepository.IsFoodNameTakenAsync(name, excludeId, ct).ConfigureAwait(false);

    /// <summary>Returns up to 8 existing foods with a name similar to the query; empty list below 2 characters (avoids useless DB round-trips while typing).</summary>
    public async Task<IList<FoodSuggestionDto>> FindSimilarNamesAsync(string? query, CancellationToken ct = default) =>
        string.IsNullOrWhiteSpace(query) || query.Trim().Length < 2
            ? []
            : await drRepository.GetSimilarFoodNamesAsync(query.Trim(), take: 8, ct).ConfigureAwait(false);

    public async Task<bool> UpdateFoodAsync(Food food, CancellationToken ct = default) =>
        await drRepository.UpdateFoodAsync(food, ct).ConfigureAwait(false);

    public async Task<bool> UpdateFullFoodAsync(FoodInfo foodInfo, CancellationToken ct = default)
    {
        var food = new Food
        {
            Id = foodInfo.Id,
            Name = foodInfo.Name,
            Quantity = foodInfo.Quantity,
            Barcode = foodInfo.Barcode,
            BrandId = foodInfo.BrandId,
            UnitOfMeasureId = foodInfo.UnitOfMeasureId
        };

        foreach (var nutrient in foodInfo.Nutrients)
        {
            food.FoodsNutrients.Add(new FoodNutrient
            {
                FoodId = food.Id,
                NutrientId = nutrient.NutrientId,
                UnitOfMeasureId = nutrient.UnitOfMeasureId,
                Quantity = nutrient.Quantity
            });
        }

        foreach (var supermarketId in foodInfo.SupermarketIds ?? [])
        {
            food.FoodSupermarkets.Add(new FoodSupermarket
            {
                FoodId = food.Id,
                SupermarketId = supermarketId
            });
        }

        foreach (var categoryId in foodInfo.CategoryIds ?? [])
        {
            food.FoodCategories.Add(new FoodCategory
            {
                FoodId = food.Id,
                CategoryId = categoryId
            });
        }

        return await drRepository.UpdateFullFoodAsync(food, ct).ConfigureAwait(false);
    }

    /// <summary>Cancella (logicamente) l'alimento; false se è ingrediente di una ricetta.</summary>
    public async Task<bool> DeleteFoodAsync(Guid id, CancellationToken ct = default) =>
        await drRepository.DeleteFoodAsync(id, ct).ConfigureAwait(false);

    public async Task<IList<FoodDashboardInfo>> GetFoodsDashboardAsync(FoodDashboardFilter filter, CancellationToken ct = default) =>
        await drRepository.GetFoodsDashboardAsync(filter, ct).ConfigureAwait(false);

    public async Task<PagedResult<FoodDashboardInfo>> GetFoodsDashboardPageAsync(FoodDashboardFilter filter, DashboardPage page, CancellationToken ct = default) =>
        await drRepository.GetFoodsDashboardPageAsync(filter, page, ct).ConfigureAwait(false);

    public async Task<FoodDashboardInfo?> GetFoodDashboardAsync(Guid id, CancellationToken ct = default) =>
        await drRepository.GetFoodDashboardAsync(id, ct).ConfigureAwait(false);

    public async Task<FoodInfo?> GetFullFoodAsync(Guid? id, CancellationToken ct = default)
    {
        var nutrients = (await drRepository.GetAllNutrientsForFoodAsync(id, ct)).ToList();
        var food = id.HasValue
            ? await drRepository.GetFoodAsync(id.Value, ct).ConfigureAwait(false)
            : null;

        if (id.HasValue && food is null)
        {
            return null;
        }

        var supermarketIds = food?.FoodSupermarkets.Select(fs => fs.SupermarketId).ToList();
        var categoryIds = food?.FoodCategories.Select(fc => fc.CategoryId).ToList();

        return new FoodInfo(
            food?.Id ?? Guid.Empty,
            food?.Name ?? string.Empty,
            food?.Quantity ?? Constants.GetDefaultQuantity(),
            food?.Barcode,
            food?.BrandId ?? Constants.GetDefaultBrandId(),
            food?.UnitOfMeasureId ?? Constants.GetDefaultUnitOfMeasure(),
            nutrients,
            supermarketIds,
            categoryIds);
    }

    public async Task<Guid> InsertFullFoodAsync(FoodInfo foodInfo, Guid? ownerId = null, CancellationToken ct = default)
    {
        var food = new Food
        {
            Id = Guid.NewGuid(),
            Name = foodInfo.Name,
            Quantity = foodInfo.Quantity,
            Barcode = foodInfo.Barcode,
            BrandId = foodInfo.BrandId,
            UnitOfMeasureId = foodInfo.UnitOfMeasureId,
            OwnerId = ownerId
        };

        foreach (var nutrient in foodInfo.Nutrients)
        {
            food.FoodsNutrients.Add(new FoodNutrient
            {
                FoodId = food.Id,
                NutrientId = nutrient.NutrientId,
                UnitOfMeasureId = nutrient.UnitOfMeasureId,
                Quantity = nutrient.Quantity
            });
        }

        foreach (var supermarketId in foodInfo.SupermarketIds ?? [])
        {
            food.FoodSupermarkets.Add(new FoodSupermarket
            {
                FoodId = food.Id,
                SupermarketId = supermarketId
            });
        }

        foreach (var categoryId in foodInfo.CategoryIds ?? [])
        {
            food.FoodCategories.Add(new FoodCategory
            {
                FoodId = food.Id,
                CategoryId = categoryId
            });
        }

        await drRepository.InsertFullFoodAsync(food, ct).ConfigureAwait(false);
        return food.Id;
    }
}
