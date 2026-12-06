using System.Security.Claims;
using Asp.Versioning;
using Asp.Versioning.Builder;
using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;
using Microsoft.AspNetCore.Mvc;
using TinyHelpers.AspNetCore.Extensions;

namespace Dr.NutrizioNino.Api.Endpoints;

/// <summary>Pagina Problemi del backoffice: solo amministratori (policy AdminOnly).</summary>
public static class FoodIssuesEndpoints
{
    public static IEndpointRouteBuilder MapFoodIssuesEndpoints(this IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        var group = endpoints.MapGroup("api/v{version:apiVersion}/food-issues")
            .WithTags("FoodIssues")
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(ApiVersionFactory.Version1)
            .RequireAuthorization(AuthPolicies.AdminOnly);

        group.MapGet("", async (
            FoodIssueService service,
            [FromQuery] string? status,
            [FromQuery] Guid? batchId,
            [FromQuery] Guid? foodId,
            CancellationToken ct) =>
        {
            var filter = status ?? FoodIssueStatusFilter.Open;
            if (!FoodIssueStatusFilter.IsValid(filter))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["status"] = [$"status must be '{FoodIssueStatusFilter.Open}', '{FoodIssueStatusFilter.Resolved}' or '{FoodIssueStatusFilter.All}'."],
                });
            }

            return Results.Ok(await service.ListAsync(filter, batchId, foodId, ct));
        })
            .WithName("GetFoodIssues")
            .WithSummary("List food issues")
            .WithDescription("Problems on foods, newest first. status = open (default), resolved or all; optional batchId and foodId filters.")
            .Produces<IList<FoodIssueDto>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("open-counts", async (FoodIssueService service, CancellationToken ct) =>
            Results.Ok(await service.GetOpenCountsAsync(ct)))
            .WithName("GetFoodIssueOpenCounts")
            .WithSummary("Open issue count per food")
            .WithDescription("Open problems per food ({foodId, openCount}), only for foods that have some. Used by the badge in the food list.")
            .Produces<IList<FoodIssueOpenCountDto>>(StatusCodes.Status200OK);

        group.MapPost("{id:guid}/resolve", async (FoodIssueService service, ClaimsPrincipal user, Guid id, CancellationToken ct) =>
        {
            var resolvedBy = user.FindFirstValue(ClaimTypes.Name) ?? user.Identity?.Name ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";
            var outcome = await service.ResolveAsync(id, resolvedBy, ct);
            return outcome switch
            {
                ResolveIssueOutcome.Resolved => Results.Ok(),
                ResolveIssueOutcome.AlreadyResolved => Results.Problem(title: "Già risolto", detail: "Il problema è già stato risolto.", statusCode: StatusCodes.Status409Conflict),
                _ => Results.Problem(title: "Data Not Found", detail: "Problema non trovato.", statusCode: StatusCodes.Status404NotFound),
            };
        })
            .WithName("ResolveFoodIssue")
            .WithSummary("Mark an issue as resolved")
            .WithDescription("Sets ResolvedAt (UTC) and ResolvedBy (current user name). 404 if the issue does not exist, 409 if it is already resolved.")
            .Produces(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound)
            .ProducesDefaultProblem(StatusCodes.Status409Conflict);

        return endpoints;
    }
}
