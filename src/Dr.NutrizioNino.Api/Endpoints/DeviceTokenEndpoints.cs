using System.Security.Claims;
using Asp.Versioning;
using Asp.Versioning.Builder;
using Dr.NutrizioNino.Api.DeviceAuth;
using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Validators;
using Microsoft.AspNetCore.Mvc;
using TinyHelpers.AspNetCore.Extensions;

namespace Dr.NutrizioNino.Api.Endpoints;

/// <summary>
/// Gestione dei dispositivi dell'utente autenticato (JWT): genera, elenca e revoca i token per l'app Android.
/// Il token in chiaro è restituito solo alla creazione; nel DB resta lo SHA-256.
/// </summary>
public static class DeviceTokenEndpoints
{
    /// <summary>Tetto ai dispositivi attivi per utente: evita l'accumulo di token dimenticati.</summary>
    private const int MaxActiveDevicesPerUser = 10;

    public static IEndpointRouteBuilder MapDeviceTokenEndpoints(this IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        var group = endpoints.MapGroup("api/v{version:apiVersion}/device-tokens")
            .WithTags("DeviceTokens")
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(ApiVersionFactory.Version1)
            .RequireAuthorization();

        group.MapPost("", async (
            DrRepository repository,
            IValidator<CreateDeviceTokenRequest> validator,
            TimeProvider timeProvider,
            ILoggerFactory loggerFactory,
            ClaimsPrincipal user,
            [FromBody] CreateDeviceTokenRequest request,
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

            if (await repository.CountActiveDeviceTokensAsync(userId.Value, ct) >= MaxActiveDevicesPerUser)
            {
                return Results.Problem(
                    title: "Troppi dispositivi",
                    detail: $"Sono ammessi al massimo {MaxActiveDevicesPerUser} dispositivi attivi: revocane uno prima di aggiungerne un altro.",
                    statusCode: StatusCodes.Status409Conflict);
            }

            // Il token in chiaro esiste solo qui: nel DB va l'hash
            var plainToken = DeviceTokenHasher.GenerateToken();
            var entity = new DeviceToken
            {
                Id = Guid.NewGuid(),
                UserId = userId.Value,
                Name = request.Name.Trim(),
                TokenHash = DeviceTokenHasher.Hash(plainToken),
                CreatedAt = timeProvider.GetUtcNow().UtcDateTime,
            };
            await repository.AddDeviceTokenAsync(entity, ct);

            loggerFactory.CreateLogger("DeviceTokens")
                .LogInformation("Device token created: {DeviceTokenId} for user {UserId}", entity.Id, userId.Value);

            return Results.Json(
                new DeviceTokenCreatedDto(entity.Id, entity.Name, plainToken, entity.CreatedAt),
                statusCode: StatusCodes.Status201Created);
        })
            .WithName("CreateDeviceToken")
            .WithSummary("Create a device token")
            .WithDescription("Generates a token for a device (Android app) of the authenticated user. The plain token is returned only in this response and is never retrievable again; the server keeps only its SHA-256.")
            .Produces<DeviceTokenCreatedDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesDefaultProblem(StatusCodes.Status409Conflict);

        group.MapGet("", async (DrRepository repository, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var userId = user.GetUserId();
            return userId.HasValue
                ? Results.Ok(await repository.GetDeviceTokensAsync(userId.Value, ct))
                : Results.Forbid();
        })
            .WithName("GetDeviceTokens")
            .WithSummary("List my devices")
            .WithDescription("Devices of the authenticated user, newest first, including revoked ones. Never returns the token.")
            .Produces<IList<DeviceTokenDto>>(StatusCodes.Status200OK);

        group.MapDelete("{id:guid}", async (
            DrRepository repository,
            TimeProvider timeProvider,
            ILoggerFactory loggerFactory,
            ClaimsPrincipal user,
            Guid id,
            CancellationToken ct) =>
        {
            var userId = user.GetUserId();
            if (!userId.HasValue)
            {
                return Results.Forbid();
            }

            // Solo i propri dispositivi: un id altrui è indistinguibile da un id inesistente
            var revoked = await repository.RevokeDeviceTokenAsync(id, userId.Value, timeProvider.GetUtcNow().UtcDateTime, ct);
            if (!revoked)
            {
                return Results.Problem(title: "Data Not Found", detail: "Dispositivo non trovato.", statusCode: StatusCodes.Status404NotFound);
            }

            loggerFactory.CreateLogger("DeviceTokens")
                .LogInformation("Device token revoked: {DeviceTokenId} for user {UserId}", id, userId.Value);
            return Results.NoContent();
        })
            .WithName("RevokeDeviceToken")
            .WithSummary("Revoke a device token")
            .WithDescription("Revokes the token of one of the authenticated user's devices: the app stops syncing at the next request. 404 if the device is not the caller's.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }
}
