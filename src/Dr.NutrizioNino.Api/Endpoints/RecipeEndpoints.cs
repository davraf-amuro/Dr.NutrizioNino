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
using Microsoft.AspNetCore.Mvc.ModelBinding;
using TinyHelpers.AspNetCore.Extensions;

namespace Dr.NutrizioNino.Api.Endpoints;

public static class RecipeEndpoints
{
    private record RecipeDashboardResponse(
        Guid Id, string? Name, decimal Quantity, decimal Calorie,
        string? UnitOfMeasureDescription, string? Abbreviation,
        bool IsNutritionStale, DateTime? NutrientsCalculatedAt,
        bool IsOwner);

    public static IEndpointRouteBuilder MapsRecipesEndpoints(this IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        var group = endpoints.MapGroup("api/v{version:apiVersion}/recipes")
            .WithTags("Recipes")
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(ApiVersionFactory.Version1);

        group.MapGet("dashboard", async (
            RecipeService service,
            IValidator<RecipeDashboardFilter> validator,
            [FromQuery] string? name,
            ClaimsPrincipal user,
            CancellationToken ct) =>
        {
            var filter = RecipeDashboardFilter.From(name);
            var validation = validator.Validate(filter);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            var items = await service.GetRecipesDashboardAsync(filter, ct);
            var userId = user.GetUserId();
            var result = items.Select(r => ToDashboardResponse(r, userId)).ToList();
            return Results.Ok(result);
        })
            .WithName("GetRecipesDashboard")
            .WithSummary("Get recipes dashboard")
            .WithDescription("Returns the recipes ordered by name. Optional query param: name (partial match, case-insensitive); no filter returns every recipe.")
            .Produces<IList<RecipeDashboardInfo>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("dashboard/page", async (
            RecipeService service,
            IValidator<RecipeDashboardFilter> filterValidator,
            IValidator<DashboardPage> pageValidator,
            [FromQuery] int? page,
            [FromQuery] int? pageSize,
            [FromQuery] string? name,
            ClaimsPrincipal user,
            CancellationToken ct) =>
        {
            var filter = RecipeDashboardFilter.From(name);
            var dashboardPage = DashboardPage.From(page, pageSize);
            var errors = filterValidator.Validate(filter).Errors
                .Concat(pageValidator.Validate(dashboardPage).Errors)
                .ToDictionary(e => e.Key, e => e.Value);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var result = await service.GetRecipesDashboardPageAsync(filter, dashboardPage, ct);
            var userId = user.GetUserId();
            return Results.Ok(new PagedResult<RecipeDashboardResponse>(
                result.Items.Select(r => ToDashboardResponse(r, userId)).ToList(),
                result.TotalCount, result.Page, result.PageSize));
        })
            .WithName("GetRecipesDashboardPage")
            .WithSummary("Get a page of the recipes dashboard")
            .WithDescription("Returns one page of the recipes, ordered by name then id. Query params: page (from 1, default 1), "
                + $"pageSize (1-{DashboardFilterLimits.MaxPageSize}, default {DashboardPage.DefaultPageSize}), name (optional, partial match). "
                + "totalCount counts every filtered recipe.")
            .Produces<PagedResult<RecipeDashboardInfo>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("{id}", async (RecipeService service, Guid id, CancellationToken ct) =>
        {
            var result = await service.GetRecipeDetailAsync(id, ct);
            return result is not null
                ? Results.Ok(result)
                : TypedResults.Problem(new ProblemDetails
                {
                    Title = "Data Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = "Recipe not found."
                });
        })
            .WithName("GetRecipeDetail")
            .WithSummary("Get recipe detail")
            .WithDescription("Returns recipe details with ingredients and nutrients.")
            .Produces<RecipeDetailDto>(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound);

        group.MapPost("compare", async (RecipeService service, IValidator<CompareRecipesRequest> validator, CompareRecipesRequest request, CancellationToken ct) =>
        {
            var validation = validator.Validate(request);
            if (!validation.IsValid)
            {
                return TypedResults.ValidationProblem(validation.Errors);
            }

            var result = await service.CompareRecipesAsync(request, ct);
            return result is not null
                ? Results.Ok(result)
                : TypedResults.Problem(new ProblemDetails
                {
                    Title = "Data Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = "Una o più ricette da confrontare non esistono."
                });
        })
            .WithName("CompareRecipes")
            .WithSummary("Compare recipes")
            .WithDescription("Compares from 2 to 3 recipes, scaling their nutrients to the requested quantity in grams. Read-only: recipe weight and stored nutrients are left untouched.")
            .Produces<RecipeComparisonDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        group.MapPost("", async (RecipeService service, IValidator<CreateRecipeDto> validator, CreateRecipeDto request, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var validation = validator.Validate(request);
            if (!validation.IsValid)
            {
                return TypedResults.ValidationProblem(validation.Errors);
            }

            var dto = request with { Name = request.Name.Trim() };
            // Cerca nel DB una ricetta con lo stesso nome
            if (await service.IsRecipeNameTakenAsync(dto.Name, ct))
            {
                return TypedResults.Problem(new ProblemDetails
                {
                    Title = "Nome duplicato",
                    Status = StatusCodes.Status409Conflict,
                    Detail = $"Esiste già un alimento con il nome \"{dto.Name}\"."
                });
            }

            var ownerId = user.GetUserId();
            // Salva la ricetta con ingredienti, nutrienti calcolati e peso cotto
            var (detail, error) = await service.CreateRecipeAsync(dto, ownerId, ct);
            if (error is not null)
            {
                return TypedResults.Problem(new ProblemDetails
                {
                    Title = "Errore creazione ricetta",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = error
                });
            }

            return Results.Ok(detail);
        })
            .WithName("CreateRecipe")
            .WithSummary("Create a recipe")
            .WithDescription("Creates a recipe by combining existing foods. The optional cookedWeightGrams is the final weight after cooking: total nutrients do not change. Returns the complete recipe detail including calculated nutrients.")
            .Produces<RecipeDetailDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesDefaultProblem(StatusCodes.Status400BadRequest, StatusCodes.Status409Conflict)
            .RequireAuthorization();

        group.MapDelete("{id}", async (RecipeService service, Guid id, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var ownerId = await service.GetOwnerIdAsync(id, ct);
            var callerId = user.GetUserId();
            if (ownerId.HasValue && ownerId != callerId)
            {
                return Results.Forbid();
            }

            await service.DeleteRecipeAsync(id, ct);
            return Results.Ok();
        })
            .WithName("DeleteRecipe")
            .WithSummary("Delete a recipe")
            .WithDescription("Deletes a recipe and its ingredient list.")
            .Produces(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status403Forbidden)
            .RequireAuthorization();

        group.MapPut("{id}", async (
            RecipeService service,
            IValidator<UpdateRecipeRequest> validator,
            Guid id,
            [FromBody] UpdateRecipeRequest request,
            ClaimsPrincipal user,
            CancellationToken ct) =>
        {
            // Valido il corpo prima di qualsiasi accesso ai dati
            var validation = validator.Validate(request);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            var existing = await service.GetRecipeDetailAsync(id, ct);
            if (existing is null)
            {
                return TypedResults.Problem(new ProblemDetails
                {
                    Title = "Data Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = "Recipe not found."
                });
            }

            // Stessa regola di DELETE: solo il proprietario modifica (ricette senza proprietario: chiunque)
            var ownerId = await service.GetOwnerIdAsync(id, ct);
            if (ownerId.HasValue && ownerId != user.GetUserId())
            {
                return Results.Forbid();
            }

            var name = request.Name.Trim();
            if (await service.IsRecipeNameTakenByOtherAsync(name, id, ct))
            {
                return TypedResults.Problem(new ProblemDetails
                {
                    Title = "Nome duplicato",
                    Status = StatusCodes.Status409Conflict,
                    Detail = $"Esiste già una ricetta con il nome \"{name}\"."
                });
            }

            var (found, detail, error) = await service.UpdateRecipeAsync(id, request, ct);
            if (!found)
            {
                return TypedResults.Problem(new ProblemDetails
                {
                    Title = "Data Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = "Recipe not found."
                });
            }

            if (error is not null)
            {
                return TypedResults.Problem(new ProblemDetails
                {
                    Title = "Modifica non eseguita",
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Detail = error
                });
            }

            return Results.Ok(detail);
        })
            .WithName("UpdateRecipe")
            .WithSummary("Update a recipe")
            .WithDescription("Replaces name, ingredients and cooked weight of a recipe owned by the caller and recalculates its nutrients in the same transaction. Existing daily simulations keep their own copy and do not change.")
            .Produces<RecipeDetailDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesDefaultProblem(StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict, StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization();

        group.MapPost("{id}/clone", async (RecipeService service, Guid id, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var (found, detail, error) = await service.CloneRecipeAsync(id, user.GetUserId(), ct);
            if (!found)
            {
                return TypedResults.Problem(new ProblemDetails
                {
                    Title = "Data Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = "Recipe not found for clone."
                });
            }

            if (error is not null)
            {
                return TypedResults.Problem(new ProblemDetails { Title = "Errore clone", Status = StatusCodes.Status400BadRequest, Detail = error });
            }

            return Results.Created($"api/v1/recipes/{detail!.Id}", detail);
        })
            .WithName("CloneRecipe")
            .WithSummary("Clone a recipe")
            .WithDescription("Creates a copy of an existing recipe assigned to the current user.")
            .Produces<RecipeDetailDto>(StatusCodes.Status201Created)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        group.MapPost("{id}/recalculate", async (RecipeService service, Guid id, CancellationToken ct) =>
        {
            var (found, error) = await service.RecalculateRecipeAsync(id, ct);
            if (!found)
            {
                return TypedResults.Problem(new ProblemDetails
                {
                    Title = "Data Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = "Recipe not found."
                });
            }

            if (error is not null)
            {
                return TypedResults.Problem(new ProblemDetails
                {
                    Title = "Ricalcolo non eseguito",
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Detail = error
                });
            }

            return Results.Ok();
        })
            .RequireAuthorization()
            .WithName("RecalculateRecipe")
            .WithSummary("Recalculate recipe nutrition")
            .WithDescription("Recalculates calories and nutrients for the specified recipe from its current ingredients. Clears IsNutritionStale.")
            .Produces(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound, StatusCodes.Status422UnprocessableEntity);

        group.MapPost("recalculate-stale", async (RecipeService service, CancellationToken ct) =>
        {
            var count = await service.RecalculateAllStaleRecipesAsync(ct);
            return Results.Ok(new { recalculated = count });
        })
            .RequireAuthorization()
            .WithName("RecalculateAllStaleRecipes")
            .WithSummary("Recalculate all stale recipes")
            .WithDescription("Recalculates all recipes with IsNutritionStale = true. Returns the count of updated recipes.")
            .Produces<object>(StatusCodes.Status200OK);

        group.MapPatch("{id}/quantity", async (RecipeService service, Guid id, RescaleRecipeRequest request, CancellationToken ct) =>
        {
            if (request.WeightGrams <= 0)
            {
                return TypedResults.Problem(new ProblemDetails
                {
                    Title = "Peso non valido",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "Il peso della ricetta deve essere maggiore di zero."
                });
            }

            var (found, error) = await service.UpdateWeightAsync(id, request.WeightGrams, request.Recalculate, ct);
            if (!found)
            {
                return TypedResults.Problem(new ProblemDetails
                {
                    Title = "Data Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = "Recipe not found."
                });
            }

            if (error is not null)
            {
                return TypedResults.Problem(new ProblemDetails
                {
                    Title = "Aggiornamento peso non eseguito",
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Detail = error
                });
            }

            return Results.Ok();
        })
            .RequireAuthorization()
            .WithName("UpdateRecipeWeight")
            .WithSummary("Update recipe weight")
            .WithDescription("Updates the recipe weight. By default applies proportional rescaling (O(1), no ingredient access). Pass recalculate=true to fully recalculate nutrients from ingredients instead.")
            .Produces(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status422UnprocessableEntity);

        return endpoints;
    }

    private static RecipeDashboardResponse ToDashboardResponse(RecipeDashboardInfo r, Guid? userId) => new(
        r.Id, r.Name, r.Quantity, r.Calorie,
        r.UnitOfMeasureDescription, r.Abbreviation,
        r.IsNutritionStale, r.NutrientsCalculatedAt,
        IsOwner: userId.HasValue && r.OwnerId.HasValue && r.OwnerId == userId);
}
