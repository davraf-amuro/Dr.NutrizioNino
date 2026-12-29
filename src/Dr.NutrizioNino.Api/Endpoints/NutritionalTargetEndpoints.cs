using System.Security.Claims;
using Asp.Versioning;
using Asp.Versioning.Builder;
using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Api.Validators;
using Dr.NutrizioNino.Models.Dto;
using Microsoft.AspNetCore.Mvc;
using TinyHelpers.AspNetCore.Extensions;

namespace Dr.NutrizioNino.Api.Endpoints;

public static class NutritionalTargetEndpoints
{
    public static IEndpointRouteBuilder MapNutritionalTargetEndpoints(this IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        var group = endpoints.MapGroup("api/v{version:apiVersion}/users/me/nutritional-target")
            .WithTags("NutritionalTarget")
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(ApiVersionFactory.Version1)
            .RequireAuthorization();

        // GET / — obiettivo corrente dell'utente autenticato
        group.MapGet("/", async (NutritionalTargetService service, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var userId = user.GetUserId();
            if (!userId.HasValue)
            {
                return Results.Forbid();
            }

            var target = await service.GetAsync(userId.Value, ct);
            return target is null
                ? TypedResults.Problem(new ProblemDetails { Title = "Not Found", Status = 404, Detail = "Fabbisogno non impostato." })
                : Results.Ok(target);
        })
            .WithName("GetNutritionalTarget")
            .WithSummary("Get user's current nutritional target")
            .WithDescription("Returns the authenticated user's declared nutritional target (kcal/carbs/protein/fat). 404 if never set.")
            .Produces<NutritionalTargetDto>(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound);

        // PUT / — imposta/aggiorna l'obiettivo inserito a mano (upsert)
        group.MapPut("/", async (NutritionalTargetService service, IValidator<SetNutritionalTargetDto> validator, SetNutritionalTargetDto request, ClaimsPrincipal user, CancellationToken ct) =>
        {
            // Valido il body prima di qualsiasi scrittura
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

            var updated = await service.UpsertAsync(userId.Value, request, ct);
            return Results.Ok(updated);
        })
            .WithName("SetNutritionalTarget")
            .WithSummary("Set user's nutritional target")
            .WithDescription("Creates or updates the authenticated user's nutritional target with manual values (Source = Manual). Returns 400 if any provided value is not greater than zero or above the plausible maximum.")
            .Produces<NutritionalTargetDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        // POST /from-card — copia nell'obiettivo l'ultima scheda Sciaudone dell'utente
        group.MapPost("from-card", async (NutritionalTargetService service, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var userId = user.GetUserId();
            if (!userId.HasValue)
            {
                return Results.Forbid();
            }

            var target = await service.ApplyFromLatestCardAsync(userId.Value, ct);
            return target is null
                ? TypedResults.Problem(new ProblemDetails { Title = "Not Found", Status = 404, Detail = "Nessuna scheda disponibile: registra una misurazione con peso e peso ideale." })
                : Results.Ok(target);
        })
            .WithName("ApplyNutritionalTargetFromCard")
            .WithSummary("Use the latest Sciaudone card as nutritional target")
            .WithDescription("Copies the authenticated user's latest Sciaudone card into the nutritional target (carbs from the residual formula when available, Source = Card). The values are read on the server: no body. 404 when the user has no card.")
            .Produces<NutritionalTargetDto>(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }
}
