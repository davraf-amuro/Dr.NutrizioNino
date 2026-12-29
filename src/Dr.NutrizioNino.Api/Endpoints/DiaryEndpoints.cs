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
            .WithDescription("Entries of the authenticated user for the local date of eatenAt (day=YYYY-MM-DD), ordered by eatenAt. kcal comes from the nutrient snapshot and is null for provisional entries. recipeId, measureId, measureLabel and measureQuantity are null when not applicable.")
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

        group.MapGet("days", async (
            DiaryService service,
            IValidator<DiaryDaysQuery> validator,
            ClaimsPrincipal user,
            [FromQuery] DateOnly? from,
            [FromQuery] DateOnly? to,
            CancellationToken ct) =>
        {
            // Parametri mancanti: errore di validazione come per un intervallo non valido
            var errors = new Dictionary<string, string[]>();
            if (from is null)
            {
                errors["from"] = ["from is required (YYYY-MM-DD)."];
            }

            if (to is null)
            {
                errors["to"] = ["to is required (YYYY-MM-DD)."];
            }

            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var query = new DiaryDaysQuery(from!.Value, to!.Value);
            var validation = validator.Validate(query);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            var userId = user.GetUserId();
            return userId.HasValue
                ? Results.Ok(await service.GetDaySummariesAsync(userId.Value, query, ct))
                : Results.Forbid();
        })
            .WithName("GetDiaryDays")
            .WithSummary("Diary days dashboard")
            .WithDescription("Days with at least one entry of the authenticated user between from and to (YYYY-MM-DD, inclusive, at most 366 days), most recent first, with entryCount, mealCount (distinct sections, entries without a section count as one), unresolvedCount (provisional entries: no snapshot, so the day totals are underestimated) and kcal, protein, carbs, fat, fiber, sugars, salt summed from the nutrient snapshots (0 when absent). Includes the user's target, or null if not set.")
            .Produces<DiaryDaysDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("analysis", async (
            DiaryService service,
            IValidator<DiaryAnalysisQuery> validator,
            ClaimsPrincipal user,
            [FromQuery] DateOnly[]? days,
            CancellationToken ct) =>
        {
            var query = new DiaryAnalysisQuery(days ?? []);
            var validation = validator.Validate(query);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            var userId = user.GetUserId();
            return userId.HasValue
                ? Results.Ok(await service.GetAnalysisAsync(userId.Value, query, ct))
                : Results.Forbid();
        })
            .WithName("GetDiaryAnalysis")
            .WithSummary("Per-meal and per-day nutrient analysis")
            .WithDescription("Analysis of 1 to 8 distinct days (days=YYYY-MM-DD repeated). nutrients lists the nutrients present in the snapshots (name, unit, order = card order). Every requested day is returned in chronological order, also when empty (no sections, no totals). Each section (meal, by display order; entries without a section last as 'Senza sezione' with sectionId null) and each day total carry a value for every listed nutrient (0 when absent); the day total is the sum of its sections. Includes the user's target, or null if not set.")
            .Produces<DiaryAnalysisDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("day", async (DiaryService service, ClaimsPrincipal user, [FromQuery] DateOnly day, CancellationToken ct) =>
        {
            var userId = user.GetUserId();
            return userId.HasValue
                ? Results.Ok(await service.GetDayDetailAsync(userId.Value, day, ct))
                : Results.Forbid();
        })
            .WithName("GetDiaryDayDetail")
            .WithSummary("Diary day with per-entry nutrients")
            .WithDescription("Entries of the day (day=YYYY-MM-DD, local date of eatenAt, ordered by eatenAt), the nutrients present in their snapshots (name, unit, order = card order), the snapshot value of every nutrient for each entry (entryId, nutrientId, quantity; provisional entries have none) and the user's target, or null if not set.")
            .Produces<DiaryDayDetailDto>(StatusCodes.Status200OK);

        group.MapGet("items", async (DiaryService service, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var userId = user.GetUserId();
            return userId.HasValue
                ? Results.Ok(await service.GetItemsAsync(userId.Value, ct))
                : Results.Forbid();
        })
            .WithName("GetDiaryItems")
            .WithSummary("Foods and recipes for the diary picker")
            .WithDescription("Foods and recipes visible to the user (no owner, or theirs): type (food|recipe), id, name, detail (brand for foods), household measures and lastMeasureId (the measure the user used last for that item, or null). Foods first, then recipes, each ordered by name.")
            .Produces<IList<DiaryItemDto>>(StatusCodes.Status200OK);

        group.MapGet("unresolved", async (DiaryService service, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var userId = user.GetUserId();
            return userId.HasValue
                ? Results.Ok(await service.GetUnresolvedAsync(userId.Value, ct))
                : Results.Forbid();
        })
            .WithName("GetDiaryUnresolved")
            .WithSummary("Provisional diary entries")
            .WithDescription("Entries without a food or a recipe (free text recorded from the phone) still to be reconciled.")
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
            .WithDescription("Same body as the service endpoint, but id is optional (generated when missing). Source is web, user is the current one. Use foodId or recipeId (never both); none = provisional entry with foodName. Quantity: measureId + measureQuantity (server computes grams = quantity x measure grams, the measure must belong to the food/recipe) or grams. Nutrients are snapshotted at registration. Idempotent on id: 201 {id, created: true} on first call, 200 {id, created: false} when the id already exists.")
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
            .WithDescription("Absent fields stay unchanged. Setting foodId or recipeId on a provisional entry reconciles it: foodName becomes the source name. Changing source, grams or measure recalculates the nutrient snapshot from the source; changing only eatenAt or sectionId does not. Grams without a measure clear the measure. 404 if the entry is not the user's.")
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
