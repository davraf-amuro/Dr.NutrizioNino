using System.Security.Claims;
using Asp.Versioning;
using Asp.Versioning.Builder;
using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Api.Infrastructure.Models;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Api.Validators;
using Dr.NutrizioNino.Models.Dto;
using Microsoft.AspNetCore.Mvc;
using TinyHelpers.AspNetCore.Extensions;

namespace Dr.NutrizioNino.Api.Endpoints;

public static class FoodEndpoints
{
    private record FoodDashboardResponse(
        Guid Id, string? Name, string? Barcode, decimal Quantity,
        string? BrandDescription, decimal Calorie,
        string? UnitOfMeasureDescription, string? Abbreviation,
        bool IsRecipe, string? SupermarketsText,
        bool IsNutritionStale, DateTime? NutrientsCalculatedAt,
        bool IsOwner, string? CategoriesText);

    public static IEndpointRouteBuilder MapsFoodsEndpoints(this IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        var group = endpoints.MapGroup("api/v{version:apiVersion}/foods")
            .WithTags("Foods")
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(ApiVersionFactory.Version1);

        group.MapGet("{id}", async (FoodService service, Guid id, CancellationToken ct) =>
        {
            var result = await service.GetFullFoodAsync(id, ct);
            return result is not null
                ? Results.Ok(result)
                : TypedResults.Problem(new ProblemDetails
                {
                    Title = "Data Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = "Food not found."
                });
        })
            .WithName("GetFoodById")
            .WithSummary("Get food details")
            .WithDescription("Returns complete food details for the specified identifier.")
            .Produces<FoodInfo>(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound);

        group.MapGet("dashboard", async (
            FoodService service,
            IValidator<FoodDashboardFilter> validator,
            [FromQuery] string? name,
            [FromQuery] Guid[]? brandIds,
            [FromQuery] Guid[]? categoryIds,
            [FromQuery] Guid[]? supermarketIds,
            ClaimsPrincipal user,
            CancellationToken ct) =>
        {
            var filter = FoodDashboardFilter.From(name, brandIds, categoryIds, supermarketIds);
            var validation = validator.Validate(filter);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            var items = await service.GetFoodsDashboardAsync(filter, ct);
            var userId = user.GetUserId();
            var result = items.Select(f => ToDashboardResponse(f, userId)).ToList();

            // Con i filtri nessun risultato è un esito normale: lista vuota, non 404
            return Results.Ok(result);
        })
            .WithName("GetFoodsDashboard")
            .WithSummary("Get foods dashboard")
            .WithDescription("Returns the dashboard list for foods, filtered in SQL. Optional query params: name (partial match, case-insensitive), "
                + "brandIds, categoryIds, supermarketIds (repeatable, e.g. brandIds=a&brandIds=b). Values of one list are OR-ed, different filters are AND-ed. "
                + "No filter returns every food; no match returns an empty list.")
            .Produces<IList<FoodDashboardInfo>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        // Segmento letterale: ha la precedenza sul template dashboard/{id}
        group.MapGet("dashboard/page", async (
            FoodService service,
            IValidator<FoodDashboardFilter> filterValidator,
            IValidator<DashboardPage> pageValidator,
            [FromQuery] int? page,
            [FromQuery] int? pageSize,
            [FromQuery] string? name,
            [FromQuery] Guid[]? brandIds,
            [FromQuery] Guid[]? categoryIds,
            [FromQuery] Guid[]? supermarketIds,
            ClaimsPrincipal user,
            CancellationToken ct) =>
        {
            var filter = FoodDashboardFilter.From(name, brandIds, categoryIds, supermarketIds);
            var dashboardPage = DashboardPage.From(page, pageSize);
            var errors = filterValidator.Validate(filter).Errors
                .Concat(pageValidator.Validate(dashboardPage).Errors)
                .ToDictionary(e => e.Key, e => e.Value);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var result = await service.GetFoodsDashboardPageAsync(filter, dashboardPage, ct);
            var userId = user.GetUserId();
            return Results.Ok(new PagedResult<FoodDashboardResponse>(
                result.Items.Select(f => ToDashboardResponse(f, userId)).ToList(),
                result.TotalCount, result.Page, result.PageSize));
        })
            .WithName("GetFoodsDashboardPage")
            .WithSummary("Get a page of the foods dashboard")
            .WithDescription("Returns one page of the foods dashboard, ordered by name then id. Query params: page (from 1, default 1), "
                + $"pageSize (1-{DashboardFilterLimits.MaxPageSize}, default {DashboardPage.DefaultPageSize}) and the same optional filters of GET dashboard "
                + "(name, brandIds, categoryIds, supermarketIds). totalCount counts every filtered food.")
            .Produces<PagedResult<FoodDashboardInfo>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("dashboard/{id}", async (FoodService service, Guid id, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var item = await service.GetFoodDashboardAsync(id, ct);
            if (item is null)
            {
                return TypedResults.Problem(new ProblemDetails
                {
                    Title = "Data Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = "Dashboard item not found."
                });
            }

            var userId = user.GetUserId();
            var result = new FoodDashboardResponse(
                item.Id, item.Name, item.Barcode, item.Quantity, item.BrandDescription, item.Calorie,
                item.UnitOfMeasureDescription, item.Abbreviation, item.IsRecipe, item.SupermarketsText,
                item.IsNutritionStale, item.NutrientsCalculatedAt,
                IsOwner: userId.HasValue && item.OwnerId.HasValue && item.OwnerId == userId,
                item.CategoriesText);
            return Results.Ok(result);
        })
            .WithName("GetFoodDashboardById")
            .WithSummary("Get food dashboard item")
            .WithDescription("Returns a dashboard item for the specified food identifier.")
            .Produces<FoodDashboardInfo>(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound);

        group.MapGet("similar", async (FoodService service, string? query, CancellationToken ct) =>
            Results.Ok(await service.FindSimilarNamesAsync(query, ct)))
            .WithName("GetSimilarFoodNames")
            .WithSummary("Get foods with similar name")
            .WithDescription("Returns up to 8 existing foods whose name is similar to the query, for duplicate-avoidance suggestions while typing.")
            .Produces<IList<FoodSuggestionDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting("food-search");

        group.MapGet("newgui", () => Guid.NewGuid().ToString())
            .WithName("GetNewGuiToken")
            .WithSummary("Generate new gui token")
            .WithDescription("Returns a new guid string for GUI initialization.")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapGet("getnewfood", async (FoodService service, CancellationToken ct) =>
            await service.GetFullFoodAsync(null, ct))
            .WithName("GetNewFoodTemplate")
            .WithSummary("Get new food template")
            .WithDescription("Returns a template for creating a new food.")
            .Produces<FoodInfo>(StatusCodes.Status200OK);

        group.MapPost("Create", async (FoodService service, FoodInfo foodInfo, ClaimsPrincipal user, CancellationToken ct) =>
        {
            if (await service.IsFoodNameTakenAsync(foodInfo.Name, ct: ct))
            {
                return TypedResults.Problem(new ProblemDetails
                {
                    Title = "Nome duplicato",
                    Status = StatusCodes.Status409Conflict,
                    Detail = $"Esiste già un alimento con il nome \"{foodInfo.Name}\"."
                });
            }

            var ownerId = user.GetUserId();
            var newFoodId = await service.InsertFullFoodAsync(foodInfo, ownerId, ct);
            return Results.Ok(newFoodId);
        })
            .WithName("CreateFood")
            .WithSummary("Create a food")
            .WithDescription("Creates a food with related nutrients and returns the created food with its assigned identifier.")
            .Produces<Guid>(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status400BadRequest, StatusCodes.Status409Conflict)
            .RequireAuthorization();

        group.MapPut("{id}", async (FoodService service, Guid id, FoodInfo foodInfo, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var ownerId = await service.GetOwnerIdAsync(id, ct);
            var callerId = user.GetUserId();
            if (ownerId.HasValue && ownerId != callerId)
            {
                return Results.Forbid();
            }

            if (await service.IsFoodNameTakenAsync(foodInfo.Name, excludeId: foodInfo.Id, ct: ct))
            {
                return TypedResults.Problem(new ProblemDetails
                {
                    Title = "Nome duplicato",
                    Status = StatusCodes.Status409Conflict,
                    Detail = $"Esiste già un alimento con il nome \"{foodInfo.Name}\"."
                });
            }

            var updated = await service.UpdateFullFoodAsync(foodInfo, ct);
            return updated
                ? Results.Ok()
                : TypedResults.Problem(new ProblemDetails
                {
                    Title = "Data Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = "Food not found for update."
                });
        })
            .AddEndpointFilter(async (context, next) =>
            {
                var routeId = context.GetArgument<Guid>(1);
                var foodInfo = context.GetArgument<FoodInfo>(2);

                if (foodInfo.Id != routeId)
                {
                    return TypedResults.Problem(new ProblemDetails
                    {
                        Title = "Invalid Request",
                        Status = StatusCodes.Status400BadRequest,
                        Detail = "Food id in route and body must match."
                    });
                }

                return await next(context);
            })
            .WithName("UpdateFood")
            .WithSummary("Update a food")
            .WithDescription("Updates an existing food with all related nutrients by identifier.")
            .Produces(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status400BadRequest, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .RequireAuthorization();

        group.MapDelete("{id}", async (FoodService service, Guid id, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var ownerId = await service.GetOwnerIdAsync(id, ct);
            var callerId = user.GetUserId();
            if (ownerId.HasValue && ownerId != callerId)
            {
                return Results.Forbid();
            }

            // Cancellazione logica; rifiutata se l'alimento è ingrediente di una ricetta
            var deleted = await service.DeleteFoodAsync(id, ct);
            return deleted
                ? Results.Ok()
                : Results.Problem(
                    title: "Alimento in uso",
                    detail: "L'alimento è ingrediente di almeno una ricetta: toglilo dalle ricette prima di eliminarlo.",
                    statusCode: StatusCodes.Status409Conflict);
        })
            .WithName("DeleteFood")
            .WithSummary("Delete a food")
            .WithDescription("Soft-deletes a food by identifier (IsDeleted, kept for phone sync). 409 when the food is an ingredient of a recipe.")
            .Produces(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status403Forbidden, StatusCodes.Status409Conflict)
            .RequireAuthorization();

        group.MapPost("{id}/clone", async (FoodService service, Guid id, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var original = await service.GetFullFoodAsync(id, ct);
            if (original is null)
            {
                return TypedResults.Problem(new ProblemDetails
                {
                    Title = "Data Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = "Food not found for clone."
                });
            }

            var ownerId = user.GetUserId();
            var clonedId = await service.InsertFullFoodAsync(original with { Id = Guid.Empty, Name = $"{original.Name} (copia)" }, ownerId, ct);
            return Results.Created($"api/v1/foods/{clonedId}", original with { Id = clonedId });
        })
            .WithName("CloneFood")
            .WithSummary("Clone a food")
            .WithDescription("Creates a copy of an existing food assigned to the current user.")
            .Produces<FoodInfo>(StatusCodes.Status201Created)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        return endpoints;
    }

    private static FoodDashboardResponse ToDashboardResponse(FoodDashboardInfo f, Guid? userId) => new(
        f.Id, f.Name, f.Barcode, f.Quantity, f.BrandDescription, f.Calorie,
        f.UnitOfMeasureDescription, f.Abbreviation, f.IsRecipe, f.SupermarketsText,
        f.IsNutritionStale, f.NutrientsCalculatedAt,
        IsOwner: userId.HasValue && f.OwnerId.HasValue && f.OwnerId == userId,
        f.CategoriesText);
}
