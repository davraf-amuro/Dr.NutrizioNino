using Asp.Versioning;
using Asp.Versioning.Builder;
using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Models.Dto.Auth;
using Microsoft.AspNetCore.Mvc;
using TinyHelpers.AspNetCore.Extensions;

namespace Dr.NutrizioNino.Api.Endpoints;

public static class AdminEndpoints
{
    public static IEndpointRouteBuilder MapsAdminEndpoints(this IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        var group = endpoints.MapGroup("api/v{version:apiVersion}/admin/users")
            .WithTags("Admin")
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(ApiVersionFactory.Version1)
            .RequireAuthorization(AuthPolicies.AdminOnly);

        group.MapGet("/", async (AdminUserService service, CancellationToken ct) =>
        {
            var users = await service.GetUsersAsync(ct);
            return Results.Ok(users);
        })
        .WithName("GetUsers")
        .WithSummary("List all users")
        .WithDescription("Returns every registered user with id, username, email, date of birth and role. Admin only.")
        .Produces<IList<UserListItem>>(StatusCodes.Status200OK);

        group.MapPost("/", async (AdminUserService service, [FromBody] CreateUserRequest request, CancellationToken ct) =>
        {
            var (success, errors) = await service.CreateUserAsync(request, ct);
            if (!success)
            {
                return Results.Problem(string.Join("; ", errors), statusCode: StatusCodes.Status400BadRequest);
            }

            return Results.Created();
        })
        .WithName("CreateUser")
        .WithSummary("Create a user")
        .WithDescription("Creates a user with the given username, email, password and role. Role defaults to User when omitted. 400 with the identity error messages when the data is rejected. Admin only.")
        .Produces(StatusCodes.Status201Created)
        .ProducesDefaultProblem(StatusCodes.Status400BadRequest);

        group.MapGet("{id:guid}", async (AdminUserService service, Guid id, CancellationToken ct) =>
        {
            var user = await service.GetUserByIdAsync(id, ct);
            return user is not null
                ? Results.Ok(user)
                : Results.Problem("Utente non trovato.", statusCode: StatusCodes.Status404NotFound);
        })
        .WithName("GetUserById")
        .WithSummary("Get a user by id")
        .WithDescription("Returns one user. 404 when the id does not exist. Admin only.")
        .Produces<UserListItem>(StatusCodes.Status200OK)
        .ProducesDefaultProblem(StatusCodes.Status404NotFound);

        group.MapPut("{id:guid}", async (AdminUserService service, Guid id, [FromBody] UpdateUserRequest request, CancellationToken ct) =>
        {
            var (success, errors) = await service.UpdateUserAsync(id, request, ct);
            if (!success)
            {
                return Results.Problem(string.Join("; ", errors), statusCode: StatusCodes.Status400BadRequest);
            }

            return Results.NoContent();
        })
        .WithName("UpdateUser")
        .WithSummary("Update username, email and date of birth of a user")
        .WithDescription("Replaces username, email and date of birth. 400 with the identity error messages when the data is rejected. Admin only.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesDefaultProblem(StatusCodes.Status400BadRequest);

        group.MapDelete("{id:guid}", async (AdminUserService service, Guid id, CancellationToken ct) =>
        {
            var (success, errors) = await service.DeleteUserAsync(id, ct);
            if (!success)
            {
                return Results.Problem(string.Join("; ", errors), statusCode: StatusCodes.Status400BadRequest);
            }

            return Results.NoContent();
        })
        .WithName("DeleteUser")
        .WithSummary("Delete a user")
        .WithDescription("Deletes the user. 400 with the identity error messages when the operation is refused. Admin only.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesDefaultProblem(StatusCodes.Status400BadRequest);

        group.MapPatch("{id:guid}/role", async (AdminUserService service, Guid id, [FromBody] ChangeRoleRequest request, CancellationToken ct) =>
        {
            var (success, errors) = await service.ChangeRoleAsync(id, request.Role, ct);
            if (!success)
            {
                return Results.Problem(string.Join("; ", errors), statusCode: StatusCodes.Status400BadRequest);
            }

            return Results.NoContent();
        })
        .WithName("ChangeUserRole")
        .WithSummary("Change the role of a user (User or Admin)")
        .WithDescription("Replaces the current role with the given one. 400 with the identity error messages when the change is refused. Admin only.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesDefaultProblem(StatusCodes.Status400BadRequest);

        return endpoints;
    }
}
