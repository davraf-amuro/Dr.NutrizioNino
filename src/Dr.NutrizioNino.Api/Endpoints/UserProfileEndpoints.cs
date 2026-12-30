using System.Security.Claims;
using Asp.Versioning;
using Asp.Versioning.Builder;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Api.Validators;
using Dr.NutrizioNino.Models.Dto.Auth;
using Microsoft.AspNetCore.Mvc;
using TinyHelpers.AspNetCore.Extensions;

namespace Dr.NutrizioNino.Api.Endpoints;

public static class UserProfileEndpoints
{
    public static IEndpointRouteBuilder MapsUserProfileEndpoints(this IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        var group = endpoints.MapGroup("api/v{version:apiVersion}/users/me/profile")
            .WithTags("UserProfile")
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(ApiVersionFactory.Version1)
            .RequireAuthorization();

        group.MapGet("/", async (UserProfileService service, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var userId = GetUserId(user);
            var history = await service.GetHistoryAsync(userId, ct);
            return Results.Ok(history);
        })
        .WithName("GetProfileHistory")
        .WithSummary("My measurement history")
        .WithDescription("Returns every measurement (weight, ideal weight, height, sex, activity) recorded by the caller. Requires JWT Bearer.")
        .Produces<IList<ProfileEntryResponse>>(StatusCodes.Status200OK);

        group.MapGet("current", async (UserProfileService service, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var userId = GetUserId(user);
            var entry = await service.GetCurrentAsync(userId, ct);
            return entry is null ? Results.NotFound() : Results.Ok(entry);
        })
        .WithName("GetCurrentProfile")
        .WithSummary("My latest measurement")
        .WithDescription("Returns the most recent measurement of the caller. 404 when there is none. Requires JWT Bearer.")
        .Produces<ProfileEntryResponse>(StatusCodes.Status200OK)
        .ProducesDefaultProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (UserProfileService service, IValidator<AddProfileEntryRequest> validator, ClaimsPrincipal user, [FromBody] AddProfileEntryRequest request, CancellationToken ct) =>
        {
            // Valido il body prima di qualsiasi scrittura
            var validation = validator.Validate(request);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            var userId = GetUserId(user);
            var entry = await service.AddEntryAsync(userId, request, ct);
            return Results.Created($"api/v1/users/me/profile/{entry.Id}", entry);
        })
        .WithName("AddProfileEntry")
        .WithSummary("Add a measurement (weight, ideal weight, height, sex, activity)")
        .WithDescription("Records a measurement, then calculates and saves the energy card when all data and the date of birth are present, and the Sciaudone comparison card when ideal weight and height are present. The first energy card also sets the daily target when the user has none. 400 when the body is not valid. Requires JWT Bearer.")
        .Produces<ProfileEntryResponse>(StatusCodes.Status201Created)
        .Produces(StatusCodes.Status400BadRequest);

        group.MapPost("weight", async (UserProfileService service, IValidator<AddWeightRequest> validator, ClaimsPrincipal user, [FromBody] AddWeightRequest request, CancellationToken ct) =>
        {
            // Valido il body prima di qualsiasi scrittura
            var validation = validator.Validate(request);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            var entry = await service.AddWeightAsync(GetUserId(user), request.WeightKg!.Value, ct);
            return entry is null
                ? Results.Problem("Registra prima una misurazione completa.", statusCode: StatusCodes.Status404NotFound)
                : Results.Created($"api/v1/users/me/profile/{entry.Id}", entry);
        })
        .WithName("AddProfileWeight")
        .WithSummary("Quick weigh-in")
        .WithDescription("Records a new measurement with only the weight: the other data are copied from the latest measurement. An existing daily target never changes. 400 when the weight is not valid, 404 when there is no previous measurement. Requires JWT Bearer.")
        .Produces<ProfileEntryResponse>(StatusCodes.Status201Created)
        .ProducesValidationProblem()
        .ProducesDefaultProblem(StatusCodes.Status404NotFound);

        group.MapGet("energy", async (EnergyCardService service, ClaimsPrincipal user, CancellationToken ct) =>
            Results.Ok(await service.GetStateAsync(GetUserId(user), ct)))
        .WithName("GetEnergyCard")
        .WithSummary("My current energy card")
        .WithDescription("Returns the latest energy card (Mifflin-St Jeor x activity - deficit) with the forecast window, and the data still missing to calculate one. Values are a generic estimate, not a nutritional prescription. Requires JWT Bearer.")
        .Produces<EnergyCardStateDto>(StatusCodes.Status200OK);

        group.MapPut("energy/pace", async (EnergyCardService service, IValidator<SetEnergyPaceRequest> validator, ClaimsPrincipal user, [FromBody] SetEnergyPaceRequest request, CancellationToken ct) =>
        {
            // Valido il body prima di qualsiasi scrittura
            var validation = validator.Validate(request);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            return Results.Ok(await service.SetPaceAsync(GetUserId(user), request.Pace!, ct));
        })
        .WithName("SetEnergyPace")
        .WithSummary("Choose the pace of the energy card")
        .WithDescription("Recalculates the energy card on the latest measurement with the given pace: slow (-10%), standard (-20%) or fast (-25%). An existing daily target does not change; without one it is created from the card. When data are missing nothing is saved and they are listed in the response. Requires JWT Bearer.")
        .Produces<EnergyCardStateDto>(StatusCodes.Status200OK)
        .ProducesValidationProblem();

        group.MapGet("sciaudone", async (SciaudoneCardService service, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var userId = GetUserId(user);
            var card = await service.GetCurrentAsync(userId, ct);
            return card is null ? Results.NotFound() : Results.Ok(card);
        })
        .WithName("GetCurrentSciaudoneCard")
        .WithSummary("My current Sciaudone card")
        .WithDescription("Returns the card calculated on the latest useful measurement. 404 when the user has no card yet. Values are a generic estimate, not a nutritional prescription. Requires JWT Bearer.")
        .Produces<SciaudoneCardDto>(StatusCodes.Status200OK)
        .ProducesDefaultProblem(StatusCodes.Status404NotFound);

        group.MapGet("sciaudone/history", async (SciaudoneCardService service, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var userId = GetUserId(user);
            var cards = await service.GetHistoryAsync(userId, ct);
            return Results.Ok(cards);
        })
        .WithName("GetSciaudoneCardHistory")
        .WithSummary("My Sciaudone card history")
        .WithDescription("Returns every card calculated for the caller, newest first. Requires JWT Bearer.")
        .Produces<IList<SciaudoneCardDto>>(StatusCodes.Status200OK);

        return endpoints;
    }

    private static Guid GetUserId(ClaimsPrincipal user)
    {
        var sub = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)!;
        return Guid.Parse(sub);
    }
}
