using System.Security.Claims;
using Asp.Versioning;
using Asp.Versioning.Builder;
using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.ServiceAuth;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Api.Validators;
using Dr.NutrizioNino.Models.Dto;
using Microsoft.AspNetCore.Mvc;
using TinyHelpers.AspNetCore.Extensions;

namespace Dr.NutrizioNino.Api.Endpoints;

/// <summary>
/// Endpoint per dr-photodrop (header X-Service-Key, policy ServiceOnly): elenchi di scelta per il telefono e
/// registrazione delle voci di diario. Separati dagli endpoint JWT degli utenti.
/// </summary>
public static class ServiceEndpoints
{
    public static IEndpointRouteBuilder MapServiceEndpoints(this IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        var group = endpoints.MapGroup("api/v{version:apiVersion}/service")
            .WithTags("Service")
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(ApiVersionFactory.Version1)
            .RequireAuthorization(ServiceApiKeyAuthenticationHandler.PolicyName);

        group.MapGet("lookups/supermarkets", async (SupermarketService service, CancellationToken ct) =>
            Results.Ok(await service.GetSupermarketsAsync(ct)))
            .WithName("GetServiceSupermarkets")
            .WithSummary("Supermarkets for the phone")
            .WithDescription("Supermarkets ordered by name, as {id, name}. Requires X-Service-Key.")
            .Produces<IList<SupermarketDto>>(StatusCodes.Status200OK);

        group.MapGet("lookups/foods", async (DiaryService service, ClaimsPrincipal user, CancellationToken ct) =>
        {
            // Il servizio ha un utente fisso (Service:OwnerId): vede gli alimenti senza proprietario e i suoi.
            var ownerId = user.GetUserId();
            if (!ownerId.HasValue)
            {
                return Results.Forbid();
            }

            return Results.Ok(await service.GetFoodLookupsAsync(ownerId.Value, ct));
        })
            .WithName("GetServiceFoods")
            .WithSummary("Foods for the phone")
            .WithDescription("Foods (not recipes) visible to the service owner, ordered by name, as {id, name, detail}; detail is the brand. Requires X-Service-Key.")
            .Produces<IList<FoodLookupDto>>(StatusCodes.Status200OK);

        group.MapGet("lookups/sections", async (DiaryService service, CancellationToken ct) =>
            Results.Ok(await service.GetSectionLookupsAsync(ct)))
            .WithName("GetServiceSections")
            .WithSummary("Diary sections for the phone")
            .WithDescription("Active meal sections ordered by display order, as {id, name}. Requires X-Service-Key.")
            .Produces<IList<NamedLookupDto>>(StatusCodes.Status200OK);

        group.MapPost("diary/entries", async (
            DiaryService service,
            ServiceDiaryEntryRequestValidator validator,
            ClaimsPrincipal user,
            [FromBody] DiaryEntryRequest request,
            CancellationToken ct) =>
        {
            // Valido il corpo prima di qualsiasi accesso ai dati
            var validation = validator.Validate(request);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            var ownerId = user.GetUserId();
            if (!ownerId.HasValue)
            {
                return Results.Forbid();
            }

            try
            {
                var result = await service.AddEntryAsync(request, ownerId.Value, FoodDiarySource.Photodrop, ct);
                return result.Created
                    ? Results.Json(result, statusCode: StatusCodes.Status201Created)
                    : Results.Ok(result);
            }
            catch (DiaryException ex)
            {
                return Results.Problem(title: "Voce di diario non valida", detail: ex.Message, statusCode: ex.StatusCode);
            }
        })
            .WithName("PostServiceDiaryEntry")
            .WithSummary("Record a diary entry from the phone")
            .WithDescription("Idempotent on id: 201 {id, created: true} on first call, 200 {id, created: false} when the id already exists. Without foodId the entry is provisional (free text foodName). Section deduced from the local hour of eatenAt when missing. Requires X-Service-Key.")
            .Produces<DiaryEntryCreatedDto>(StatusCodes.Status201Created)
            .Produces<DiaryEntryCreatedDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesDefaultProblem(StatusCodes.Status400BadRequest)
            .ProducesDefaultProblem(StatusCodes.Status409Conflict);

        return endpoints;
    }
}
