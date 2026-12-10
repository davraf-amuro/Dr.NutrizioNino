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

/// <summary>Diario alimentare dell'utente autenticato (JWT): voci, totali, voci da riconciliare, correzioni.</summary>
public static class DiaryEndpoints
{
    public static IEndpointRouteBuilder MapDiaryEndpoints(this IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        var group = endpoints.MapGroup("api/v{version:apiVersion}/diary")
            .WithTags("Diary")
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(ApiVersionFactory.Version1)
            .RequireAuthorization();

        group.MapGet("", async (DiaryService service, ClaimsPrincipal user, [FromQuery] DateOnly day, CancellationToken ct) =>
        {
            var userId = user.GetUserId();
            return userId.HasValue
                ? Results.Ok(await service.GetDayAsync(userId.Value, day, ct))
                : Results.Forbid();
        })
            .WithName("GetDiaryDay")
            .WithSummary("Diary entries of a day")
            .WithDescription("Entries of the authenticated user for the local date of eatenAt (day=YYYY-MM-DD), ordered by eatenAt. kcal is null for provisional entries.")
            .Produces<IList<DiaryEntryDto>>(StatusCodes.Status200OK);

        group.MapGet("totals", async (DiaryService service, ClaimsPrincipal user, [FromQuery] DateOnly day, CancellationToken ct) =>
        {
            var userId = user.GetUserId();
            return userId.HasValue
                ? Results.Ok(await service.GetTotalsAsync(userId.Value, day, ct))
                : Results.Forbid();
        })
            .WithName("GetDiaryTotals")
            .WithSummary("Daily nutrient totals")
            .WithDescription("Totals per nutrient for the day (only values above zero, in the order of the food card) and the user's nutritional target, or null if not set.")
            .Produces<DiaryTotalsDto>(StatusCodes.Status200OK);

        group.MapGet("unresolved", async (DiaryService service, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var userId = user.GetUserId();
            return userId.HasValue
                ? Results.Ok(await service.GetUnresolvedAsync(userId.Value, ct))
                : Results.Forbid();
        })
            .WithName("GetDiaryUnresolved")
            .WithSummary("Provisional diary entries")
            .WithDescription("Entries without a food (free text recorded from the phone) still to be reconciled with a food.")
            .Produces<IList<DiaryEntryDto>>(StatusCodes.Status200OK);

        group.MapPost("entries", async (
            DiaryService service,
            IValidator<DiaryEntryRequest> validator,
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

            var userId = user.GetUserId();
            if (!userId.HasValue)
            {
                return Results.Forbid();
            }

            try
            {
                var result = await service.AddEntryAsync(request, userId.Value, FoodDiarySource.Web, ct);
                return result.Created
                    ? Results.Json(result, statusCode: StatusCodes.Status201Created)
                    : Results.Ok(result);
            }
            catch (DiaryException ex)
            {
                return Results.Problem(title: "Voce di diario non valida", detail: ex.Message, statusCode: ex.StatusCode);
            }
        })
            .WithName("PostDiaryEntry")
            .WithSummary("Add a diary entry")
            .WithDescription("Same body as the service endpoint, but id is optional (generated when missing). Source is web, user is the current one. Idempotent on id: 201 {id, created: true} on first call, 200 {id, created: false} when the id already exists.")
            .Produces<DiaryEntryCreatedDto>(StatusCodes.Status201Created)
            .Produces<DiaryEntryCreatedDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesDefaultProblem(StatusCodes.Status400BadRequest)
            .ProducesDefaultProblem(StatusCodes.Status409Conflict);

        group.MapPut("entries/{id:guid}", async (
            DiaryService service,
            IValidator<DiaryEntryUpdateRequest> validator,
            ClaimsPrincipal user,
            Guid id,
            [FromBody] DiaryEntryUpdateRequest request,
            CancellationToken ct) =>
        {
            // Valido il corpo prima di qualsiasi accesso ai dati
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

            try
            {
                var updated = await service.UpdateEntryAsync(id, request, userId.Value, ct);
                return updated is null
                    ? Results.Problem(title: "Data Not Found", detail: "Voce di diario non trovata.", statusCode: StatusCodes.Status404NotFound)
                    : Results.Ok(updated);
            }
            catch (DiaryException ex)
            {
                return Results.Problem(title: "Voce di diario non valida", detail: ex.Message, statusCode: ex.StatusCode);
            }
        })
            .WithName("PutDiaryEntry")
            .WithSummary("Correct or reconcile a diary entry")
            .WithDescription("Absent fields stay unchanged. Setting foodId on a provisional entry reconciles it: foodName becomes the food's name. 404 if the entry is not the user's.")
            .Produces<DiaryEntryDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesDefaultProblem(StatusCodes.Status400BadRequest)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound);

        group.MapDelete("entries/{id:guid}", async (DiaryService service, ClaimsPrincipal user, Guid id, CancellationToken ct) =>
        {
            var userId = user.GetUserId();
            if (!userId.HasValue)
            {
                return Results.Forbid();
            }

            return await service.DeleteEntryAsync(id, userId.Value, ct)
                ? Results.Ok()
                : Results.Problem(title: "Data Not Found", detail: "Voce di diario non trovata.", statusCode: StatusCodes.Status404NotFound);
        })
            .WithName("DeleteDiaryEntry")
            .WithSummary("Delete a diary entry")
            .WithDescription("Deletes an entry of the authenticated user. 404 if it is not the user's.")
            .Produces(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }
}
