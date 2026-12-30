using System.Security.Claims;
using Asp.Versioning;
using Asp.Versioning.Builder;
using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Api.Validators;
using Dr.NutrizioNino.Models.Dto.Auth;
using Microsoft.AspNetCore.Mvc;
using TinyHelpers.AspNetCore.Extensions;

namespace Dr.NutrizioNino.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapsAuthEndpoints(this IEndpointRouteBuilder endpoints, ApiVersionSet versionSet, IWebHostEnvironment env)
    {
        var group = endpoints.MapGroup("api/v{version:apiVersion}/auth")
            .WithTags("Auth")
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(ApiVersionFactory.Version1);

        group.MapPost("login", async (AuthService service, [FromBody] LoginRequest request) =>
        {
            var result = await service.LoginAsync(request);
            if (result is null)
            {
                return Results.Problem("Credenziali non valide.", statusCode: StatusCodes.Status401Unauthorized);
            }

            return Results.Ok(new LoginResponse(result.RawToken, result.UserName, result.Role));
        })
        .WithName("Login")
        .WithSummary("Log in and get a JWT")
        .WithDescription("Checks username and password and returns a JWT Bearer token (valid 8 hours) with user name and role. 401 when the credentials are wrong. Anonymous.")
        .Produces<LoginResponse>(StatusCodes.Status200OK)
        .ProducesDefaultProblem(StatusCodes.Status401Unauthorized)
        .AllowAnonymous();

        group.MapPost("logout", () =>
        {
            return Results.NoContent();
        })
        .WithName("Logout")
        .WithSummary("Log out")
        .WithDescription("Stateless: the server keeps no session and always answers 204; the client discards the token. Anonymous.")
        .Produces(StatusCodes.Status204NoContent)
        .AllowAnonymous();

        group.MapGet("me", async (AuthService service, ClaimsPrincipal user) =>
        {
            var userId = user.GetUserId();
            if (userId is null)
            {
                return Results.Problem("Utente non autenticato.", statusCode: StatusCodes.Status401Unauthorized);
            }

            var me = await service.GetMeAsync(userId.Value);
            return me is null ? Results.NotFound() : Results.Ok(me);
        })
        .WithName("GetMe")
        .WithSummary("Get the authenticated user")
        .WithDescription("Returns username, email, role, date of birth and UI theme of the caller. 401 without a valid JWT, 404 when the user no longer exists. Requires JWT Bearer.")
        .Produces<MeResponse>(StatusCodes.Status200OK)
        .ProducesDefaultProblem(StatusCodes.Status404NotFound)
        .RequireAuthorization();

        group.MapPatch("me/birthdate", async (AuthService service, IValidator<UpdateBirthdateRequest> validator, ClaimsPrincipal user, [FromBody] UpdateBirthdateRequest request) =>
        {
            // Valido il body prima di qualsiasi scrittura
            var validation = validator.Validate(request);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            var userId = user.GetUserId();
            if (userId is null)
            {
                return Results.Problem("Utente non autenticato.", statusCode: StatusCodes.Status401Unauthorized);
            }

            var ok = await service.UpdateBirthdateAsync(userId.Value, request.DateOfBirth);
            return ok ? Results.NoContent() : Results.NotFound();
        })
        .WithName("UpdateMyBirthdate")
        .WithSummary("Update my date of birth")
        .ProducesValidationProblem()
        .WithDescription("Sets the date of birth of the caller. 400 when the age is not between 18 and 100. 404 when the user no longer exists. Requires JWT Bearer.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesDefaultProblem(StatusCodes.Status404NotFound)
        .RequireAuthorization();

        group.MapPatch("me/theme", async (AuthService service, ClaimsPrincipal user, [FromBody] UpdateThemeRequest request) =>
        {
            var userId = user.GetUserId();
            if (userId is null)
            {
                return Results.Problem("Utente non autenticato.", statusCode: StatusCodes.Status401Unauthorized);
            }

            var allowed = new[] { "light", "dark", "system" };
            if (!allowed.Contains(request.Theme))
            {
                return Results.Problem("Valore tema non valido. Usa: light, dark, system.", statusCode: StatusCodes.Status400BadRequest);
            }

            var ok = await service.UpdateThemeAsync(userId.Value, request.Theme);
            return ok ? Results.NoContent() : Results.NotFound();
        })
        .WithName("UpdateMyTheme")
        .WithSummary("Update my UI theme")
        .WithDescription("Accepted values: light, dark, system; any other value is 400. 404 when the user no longer exists. Requires JWT Bearer.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesDefaultProblem(StatusCodes.Status400BadRequest)
        .ProducesDefaultProblem(StatusCodes.Status404NotFound)
        .RequireAuthorization();

        return endpoints;
    }
}
