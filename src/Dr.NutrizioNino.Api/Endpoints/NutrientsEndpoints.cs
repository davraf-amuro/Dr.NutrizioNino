using Asp.Versioning;
using Asp.Versioning.Builder;
using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Infrastructure.Models;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Models.Dto;
using Microsoft.AspNetCore.Mvc;
using TinyHelpers.AspNetCore.Extensions;

namespace Dr.NutrizioNino.Api.Endpoints;

public static class NutrientsEndpoints
{
    public static IEndpointRouteBuilder MapsNutrientsEndpoints(this IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        var group = endpoints.MapGroup("api/v{version:apiVersion}/nutrients")
            .WithTags("Nutrients")
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(ApiVersionFactory.Version1);

        group.MapGet("", async (NutrientService service, CancellationToken ct) =>
        {
            var result = await service.GetNutrientsAsync(ct);
            return result.Count > 0
                ? Results.Ok(result)
                : TypedResults.Problem(new ProblemDetails
                {
                    Title = "Data Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = "No nutrients found."
                });
        })
            .WithName("GetNutrients")
            .WithSummary("Get all nutrients")
            .WithDescription("Returns all available nutrients ordered by display position.")
            .Produces<IList<NutrientInfo>>(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound);

        group.MapGet("{id}", async (NutrientService service, Guid id, CancellationToken ct) =>
        {
            var result = await service.GetNutrientAsync(id, ct);
            return result is not null
                ? Results.Ok(result)
                : TypedResults.Problem(new ProblemDetails
                {
                    Title = "Data Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = "Nutrient not found."
                });
        })
            .WithName("GetNutrientById")
            .WithSummary("Get nutrient by id")
            .WithDescription("Returns the nutrient associated with the specified identifier.")
            .Produces<NutrientInfo>(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound);

        group.MapPost("", async (NutrientService service, CreateNutrientDto newNutrient, CancellationToken ct) =>
        {
            var (result, nutrient) = await service.CreateNutrientAsync(newNutrient, ct);
            return result switch
            {
                NutrientCreateResult.Success => Results.Ok(nutrient),
                NutrientCreateResult.InvalidUnitOfMeasure => TypedResults.Problem(new ProblemDetails
                {
                    Title = "Invalid Request",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "L'unità di misura è obbligatoria e deve esistere."
                }),
                _ => TypedResults.Problem(new ProblemDetails
                {
                    Title = "Conflict",
                    Status = StatusCodes.Status409Conflict,
                    Detail = "Esiste già un nutriente con questo nome."
                })
            };
        })
            .RequireAuthorization()
            .WithName("CreateNutrient")
            .WithSummary("Create nutrient")
            .WithDescription("Creates a nutrient and returns the created entity.")
            .Produces<NutrientInfo>(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status400BadRequest, StatusCodes.Status409Conflict);

        group.MapPut("{id}", async (NutrientService service, Guid id, NutrientDto nutrient, CancellationToken ct) =>
        {
            var result = await service.UpdateNutrientAsync(new Nutrient
            {
                Id = nutrient.Id,
                Name = nutrient.Name,
                PositionOrder = nutrient.PositionOrder,
                DefaultUnitOfMeasureId = nutrient.DefaultUnitOfMeasureId,
                DefaultQuantity = nutrient.DefaultQuantity,
            }, ct);
            return result switch
            {
                NutrientOperationResult.Success => Results.Ok(),
                NutrientOperationResult.Conflict => TypedResults.Problem(new ProblemDetails
                {
                    Title = "Conflict",
                    Status = StatusCodes.Status409Conflict,
                    Detail = "Esiste già un nutriente con questo nome."
                }),
                _ => TypedResults.Problem(new ProblemDetails
                {
                    Title = "Data Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = "Nutrient not found for update."
                })
            };
        })
            .AddEndpointFilter(async (context, next) =>
            {
                var routeId = context.GetArgument<Guid>(1);
                var nutrient = context.GetArgument<NutrientDto>(2);
                if (nutrient.Id == Guid.Empty)
                {
                    nutrient = nutrient with { Id = routeId };
                    context.Arguments[2] = nutrient;
                }

                if (nutrient.Id != routeId)
                {
                    return TypedResults.Problem(new ProblemDetails
                    {
                        Title = "Invalid Request",
                        Status = StatusCodes.Status400BadRequest,
                        Detail = "Nutrient id in route and body must match."
                    });
                }

                return await next(context);
            })
            .RequireAuthorization()
            .WithName("UpdateNutrient")
            .WithSummary("Update nutrient")
            .WithDescription("Updates an existing nutrient by identifier.")
            .Produces(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);

        group.MapPut("reorder", async (NutrientService service, IList<NutrientReorderItem> items, CancellationToken ct) =>
        {
            await service.ReorderNutrientsAsync(items, ct);
            return Results.Ok();
        })
            .RequireAuthorization(AuthPolicies.AdminOnly)
            .WithName("ReorderNutrients")
            .WithSummary("Reorder nutrients")
            .WithDescription("Updates the PositionOrder of multiple nutrients in a single operation.")
            .Produces(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status400BadRequest);

        group.MapDelete("{id}", async (NutrientService service, Guid id, CancellationToken ct) =>
        {
            var result = await service.DeleteNutrientAsync(id, ct);
            return result switch
            {
                NutrientOperationResult.Success => Results.Ok(),
                NutrientOperationResult.Conflict => TypedResults.Problem(new ProblemDetails
                {
                    Title = "Conflict",
                    Status = StatusCodes.Status409Conflict,
                    Detail = "Il nutriente è in uso e non può essere eliminato."
                }),
                _ => TypedResults.Problem(new ProblemDetails
                {
                    Title = "Data Not Found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = "Nutrient not found for delete."
                })
            };
        })
            .RequireAuthorization()
            .WithName("DeleteNutrient")
            .WithSummary("Delete nutrient")
            .WithDescription("Deletes a nutrient by identifier.")
            .Produces(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound, StatusCodes.Status409Conflict);

        return endpoints;
    }
}
