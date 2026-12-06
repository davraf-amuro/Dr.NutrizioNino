using System.Security.Claims;
using Asp.Versioning;
using Asp.Versioning.Builder;
using Dr.NutrizioNino.Api.DeviceAuth;
using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Api.Validators;
using Microsoft.AspNetCore.Mvc;
using TinyHelpers.AspNetCore.Extensions;

namespace Dr.NutrizioNino.Api.Endpoints;

/// <summary>
/// Sincronizzazione con l'app Android (header X-Device-Key, policy DeviceOnly). L'utente è quello del token del
/// dispositivo; nessun endpoint accetta un identificativo utente nel corpo o nella query.
/// </summary>
public static class SyncEndpoints
{
    public static IEndpointRouteBuilder MapSyncEndpoints(this IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        var group = endpoints.MapGroup("api/v{version:apiVersion}/sync")
            .WithTags("Sync")
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(ApiVersionFactory.Version1)
            .RequireAuthorization(DeviceKeyAuthenticationHandler.PolicyName);

        group.MapGet("lookups", async (SyncService service, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var userId = user.GetUserId();
            return userId.HasValue
                ? Results.Ok(await service.GetLookupsAsync(userId.Value, ct))
                : Results.Forbid();
        })
            .WithName("GetSyncLookups")
            .WithSummary("Lookups for the Android app")
            .WithDescription("Active meal sections (display order), units of measure, nutrient catalog (card order) and brands, always complete, plus serverTime (now minus a few seconds of safety margin). Requires X-Device-Key.")
            .Produces<SyncLookupsDto>(StatusCodes.Status200OK);

        group.MapGet("foods", async (
            SyncService service,
            IValidator<SyncPullQuery> validator,
            ClaimsPrincipal user,
            [FromQuery] string? since,
            [FromQuery] int? page,
            [FromQuery] string? cursor,
            CancellationToken ct) =>
        {
            var query = new SyncPullQuery(since, page ?? 0, cursor);
            var validation = validator.Validate(query);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            var userId = user.GetUserId();
            return userId.HasValue
                ? Results.Ok(await service.GetFoodsAsync(userId.Value, query.SinceUtc, query.Page, query.CursorValue, ct))
                : Results.Forbid();
        })
            .WithName("GetSyncFoods")
            .WithSummary("Foods changed since a point in time")
            .WithDescription("All foods (including private ones of other users, read-only) with updatedAt > since, deleted ones included as tombstones (isDeleted = true), ordered by (updatedAt, id), 500 per page (keyset pagination). Without since returns everything. Pass nextCursor of the previous page as cursor (page is ignored when cursor is present; malformed cursor = 400) and keep asking while hasMore. Use serverTime of the first page as the next since. Requires X-Device-Key.")
            .Produces<SyncPageDto<SyncFoodDto>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("recipes", async (
            SyncService service,
            IValidator<SyncPullQuery> validator,
            ClaimsPrincipal user,
            [FromQuery] string? since,
            [FromQuery] int? page,
            [FromQuery] string? cursor,
            CancellationToken ct) =>
        {
            var query = new SyncPullQuery(since, page ?? 0, cursor);
            var validation = validator.Validate(query);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            var userId = user.GetUserId();
            return userId.HasValue
                ? Results.Ok(await service.GetRecipesAsync(userId.Value, query.SinceUtc, query.Page, query.CursorValue, ct))
                : Results.Forbid();
        })
            .WithName("GetSyncRecipes")
            .WithSummary("Recipes changed since a point in time")
            .WithDescription("All recipes (of any owner) with ingredients and server-calculated nutrients, updatedAt > since, deleted ones included as tombstones, ordered by (updatedAt, id), 500 per page (keyset: pass nextCursor as cursor, page is ignored when cursor is present; malformed cursor = 400). Requires X-Device-Key.")
            .Produces<SyncPageDto<SyncRecipeDto>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("diary", async (
            SyncService service,
            IValidator<SyncPullQuery> validator,
            ClaimsPrincipal user,
            [FromQuery] string? since,
            [FromQuery] int? page,
            [FromQuery] string? cursor,
            CancellationToken ct) =>
        {
            var query = new SyncPullQuery(since, page ?? 0, cursor);
            var validation = validator.Validate(query);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            var userId = user.GetUserId();
            return userId.HasValue
                ? Results.Ok(await service.GetDiaryAsync(userId.Value, query.SinceUtc, query.Page, query.CursorValue, ct))
                : Results.Forbid();
        })
            .WithName("GetSyncDiary")
            .WithSummary("Diary entries changed since a point in time")
            .WithDescription("Only the diary of the user the device token belongs to, with updatedAt > since, deleted entries included as tombstones, ordered by (updatedAt, id), 500 per page (keyset: pass nextCursor as cursor, page is ignored when cursor is present; malformed cursor = 400). Requires X-Device-Key.")
            .Produces<SyncPageDto<SyncDiaryEntryDto>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapPost("diary", async (
            SyncService service,
            IValidator<SyncDiaryPushRequest> validator,
            ClaimsPrincipal user,
            [FromBody] SyncDiaryPushRequest request,
            CancellationToken ct) =>
        {
            // Valido la forma del batch prima di qualsiasi accesso ai dati; le singole voci le valida il servizio
            var validation = validator.Validate(request);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            var userId = user.GetUserId();
            return userId.HasValue
                ? Results.Ok(await service.PushDiaryAsync(userId.Value, request, ct))
                : Results.Forbid();
        })
            .WithName("PostSyncDiary")
            .WithSummary("Push diary changes from the phone")
            .WithDescription("Batch of 1 to 200 changes (add, correct, delete), idempotent on entry id; the owner is always the token's user and source is android. Per item result in the same order: created, updated, deleted, unchanged (already applied, or the server version is newer than modifiedAt) or rejected (invalid data, or id used by another user). Without foodId the entry is provisional and foodName is required; when sectionId is missing the section is deduced from the local time of eatenAt: the active section with the highest start time not after it (before the first one, the last one applies; sections without start time are never deduced). Requires X-Device-Key.")
            .Produces<SyncPushResultDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapPost("recipes", async (
            SyncService service,
            IValidator<SyncRecipePushRequest> validator,
            ClaimsPrincipal user,
            [FromBody] SyncRecipePushRequest request,
            CancellationToken ct) =>
        {
            var validation = validator.Validate(request);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            var userId = user.GetUserId();
            return userId.HasValue
                ? Results.Ok(await service.PushRecipesAsync(userId.Value, request, ct))
                : Results.Forbid();
        })
            .WithName("PostSyncRecipes")
            .WithSummary("Push new recipes from the phone")
            .WithDescription("Batch of 1 to 200 new recipes with the id generated by the phone, idempotent: an existing id is unchanged and never overwritten. The owner is the token's user; weight and nutrients are recalculated by the server. Rejected when data is invalid, an ingredient food does not exist or the name is already used. Requires X-Device-Key.")
            .Produces<SyncPushResultDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        return endpoints;
    }
}
