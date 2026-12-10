using System.Security.Claims;
using Asp.Versioning;
using Asp.Versioning.Builder;
using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Api.Validators;
using Microsoft.AspNetCore.Mvc;
using TinyHelpers.AspNetCore.Extensions;

namespace Dr.NutrizioNino.Api.Endpoints;

/// <summary>Misure casalinghe di alimenti e ricette ("cucchiaio = 20 g"): lettura e scrittura per gli utenti autenticati.</summary>
public static class PortionMeasureEndpoints
{
    public static IEndpointRouteBuilder MapPortionMeasureEndpoints(this IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        var group = endpoints.MapGroup("api/v{version:apiVersion}")
            .WithTags("Measures")
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(ApiVersionFactory.Version1)
            .RequireAuthorization();

        group.MapGet("foods/{foodId:guid}/measures", async (PortionMeasureService service, Guid foodId, CancellationToken ct) =>
        {
            var measures = await service.GetForFoodAsync(foodId, ct);
            return measures is null ? NotFound("Alimento non trovato.") : Results.Ok(measures);
        })
            .WithName("GetFoodMeasures")
            .WithSummary("Measures of a food")
            .WithDescription("Household measures of the food (e.g. spoon = 20 g), ordered by displayOrder then name. 404 if the food does not exist.")
            .Produces<IList<PortionMeasureDto>>(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound);

        group.MapGet("recipes/{recipeId:guid}/measures", async (PortionMeasureService service, Guid recipeId, CancellationToken ct) =>
        {
            var measures = await service.GetForRecipeAsync(recipeId, ct);
            return measures is null ? NotFound("Ricetta non trovata.") : Results.Ok(measures);
        })
            .WithName("GetRecipeMeasures")
            .WithSummary("Measures of a recipe")
            .WithDescription("Household measures of the recipe (e.g. slice = 120 g), ordered by displayOrder then name. 404 if the recipe does not exist.")
            .Produces<IList<PortionMeasureDto>>(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound);

        group.MapPost("foods/{foodId:guid}/measures", async (
            PortionMeasureService service,
            IValidator<PortionMeasureRequest> validator,
            ClaimsPrincipal user,
            Guid foodId,
            [FromBody] PortionMeasureRequest request,
            CancellationToken ct) =>
        {
            var validation = validator.Validate(request);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            var userId = user.GetUserId();
            return userId.HasValue
                ? ToCreated(await service.CreateForFoodAsync(foodId, request, userId.Value, ct), $"api/v1/foods/{foodId}/measures")
                : Results.Forbid();
        })
            .WithName("PostFoodMeasure")
            .WithSummary("Add a measure to a food")
            .WithDescription("Name 1-50 characters, unique per food; grams > 0 and <= 5000. Only the owner can edit a food with an owner; a catalog food (no owner) is editable by any authenticated user.")
            .Produces<PortionMeasureDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesDefaultProblem(StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);

        group.MapPost("recipes/{recipeId:guid}/measures", async (
            PortionMeasureService service,
            IValidator<PortionMeasureRequest> validator,
            ClaimsPrincipal user,
            Guid recipeId,
            [FromBody] PortionMeasureRequest request,
            CancellationToken ct) =>
        {
            var validation = validator.Validate(request);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            var userId = user.GetUserId();
            return userId.HasValue
                ? ToCreated(await service.CreateForRecipeAsync(recipeId, request, userId.Value, ct), $"api/v1/recipes/{recipeId}/measures")
                : Results.Forbid();
        })
            .WithName("PostRecipeMeasure")
            .WithSummary("Add a measure to a recipe")
            .WithDescription("Name 1-50 characters, unique per recipe; grams > 0 and <= 5000. Same authorization rule as recipe editing.")
            .Produces<PortionMeasureDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesDefaultProblem(StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);

        group.MapPut("measures/{id:guid}", async (
            PortionMeasureService service,
            IValidator<PortionMeasureRequest> validator,
            ClaimsPrincipal user,
            Guid id,
            [FromBody] PortionMeasureRequest request,
            CancellationToken ct) =>
        {
            var validation = validator.Validate(request);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            var userId = user.GetUserId();
            if (!userId.HasValue)
            {
                return Results.Forbid();
            }

            var result = await service.UpdateAsync(id, request, userId.Value, ct);
            return result.Status == PortionMeasureStatus.Ok ? Results.Ok(result.Measure) : ToProblem(result.Status);
        })
            .WithName("PutMeasure")
            .WithSummary("Update a measure")
            .WithDescription("Replaces name, grams and displayOrder. Diary entries already recorded keep their grams and label.")
            .Produces<PortionMeasureDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesDefaultProblem(StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);

        group.MapDelete("measures/{id:guid}", async (PortionMeasureService service, ClaimsPrincipal user, Guid id, CancellationToken ct) =>
        {
            var userId = user.GetUserId();
            if (!userId.HasValue)
            {
                return Results.Forbid();
            }

            var result = await service.DeleteAsync(id, userId.Value, ct);
            return result.Status == PortionMeasureStatus.Ok ? Results.NoContent() : ToProblem(result.Status);
        })
            .WithName("DeleteMeasure")
            .WithSummary("Delete a measure")
            .WithDescription("Diary entries that used the measure keep grams, measure label and quantity; only the link is cleared.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesDefaultProblem(StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static IResult ToCreated(PortionMeasureResult result, string collectionPath) =>
        result.Status == PortionMeasureStatus.Ok
            ? Results.Created($"/{collectionPath}", result.Measure)
            : ToProblem(result.Status);

    private static IResult ToProblem(PortionMeasureStatus status) => status switch
    {
        PortionMeasureStatus.NotFound => NotFound("Misura o sorgente non trovata."),
        PortionMeasureStatus.Forbidden => Results.Problem(title: "Forbidden", detail: "Solo il proprietario può modificare le misure.", statusCode: StatusCodes.Status403Forbidden),
        PortionMeasureStatus.DuplicateName => Results.Problem(title: "Nome duplicato", detail: "Esiste già una misura con questo nome.", statusCode: StatusCodes.Status409Conflict),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError),
    };

    private static IResult NotFound(string detail) =>
        Results.Problem(title: "Data Not Found", detail: detail, statusCode: StatusCodes.Status404NotFound);
}
