using Asp.Versioning;
using Asp.Versioning.Builder;
using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Models.Dto;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TinyHelpers.AspNetCore.Extensions;

namespace Dr.NutrizioNino.Api.Endpoints;

public static class DailySimulationSectionEndpoints
{
    // Stesso 400 per il controllo applicativo e per la violazione dell'indice univoco (race fra due richieste)
    private static IResult StartTimeConflictProblem() =>
        TypedResults.Problem(new ProblemDetails { Title = "Orario non valido", Status = 400, Detail = "Un'altra sezione attiva ha già questo orario di inizio." });

    public static IEndpointRouteBuilder MapsDailySimulationSectionEndpoints(this IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        var group = endpoints.MapGroup("api/v{version:apiVersion}/sections")
            .WithTags("Sections")
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(ApiVersionFactory.Version1)
            .RequireAuthorization();

        // GET / — lista sezioni (tutte, ordinate per DisplayOrder) — autenticato
        group.MapGet("", async (DailySimulationSectionService service, CancellationToken ct) =>
        {
            var items = await service.GetAllAsync(ct);
            return Results.Ok(items);
        })
            .WithName("GetSections")
            .WithSummary("Get all simulation sections")
            .WithDescription("Returns all sections, active or not, ordered by display order. Requires JWT Bearer.")
            .Produces<IList<SimulationSectionDto>>(StatusCodes.Status200OK);

        // GET /active — solo sezioni attive — autenticato
        group.MapGet("active", async (DailySimulationSectionService service, CancellationToken ct) =>
        {
            var items = await service.GetActiveAsync(ct);
            return Results.Ok(items);
        })
            .WithName("GetActiveSections")
            .WithSummary("Get active simulation sections")
            .WithDescription("Returns only active sections, with their start time (null = never deduced). Requires JWT Bearer.")
            .Produces<IList<SimulationSectionDto>>(StatusCodes.Status200OK);

        // POST / — crea sezione — AdminOnly
        group.MapPost("", async (DailySimulationSectionService service, CreateSimulationSectionDto dto, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
            {
                return TypedResults.Problem(new ProblemDetails { Title = "Nome non valido", Status = 400, Detail = "Il nome è obbligatorio." });
            }

            // Due sezioni attive con lo stesso orario renderebbero ambigua la deduzione dall'ora
            if (await service.HasStartTimeConflictAsync(dto.StartTime, null, ct))
            {
                return StartTimeConflictProblem();
            }

            try
            {
                var id = await service.CreateAsync(dto.Name, dto.StartTime, ct);
                return Results.Created($"api/v1/sections/{id}", new { id });
            }
            catch (DbUpdateException ex) when (DailySimulationSectionService.IsStartTimeConflict(ex))
            {
                // Race: un'altra richiesta ha preso lo stesso orario fra il controllo e il salvataggio
                return StartTimeConflictProblem();
            }
        })
            .WithName("CreateSection")
            .WithSummary("Create a new simulation section")
            .WithDescription("Creates a section with an optional start time (HH:mm:ss), used to deduce the meal section from the local hour. 400 when another active section has the same start time.")
            .Produces(StatusCodes.Status201Created)
            .ProducesDefaultProblem(StatusCodes.Status400BadRequest)
            .RequireAuthorization(AuthPolicies.AdminOnly);

        // PUT /reorder — riordina sezioni — AdminOnly (deve stare prima di {id:guid})
        group.MapPut("reorder", async (DailySimulationSectionService service, IList<SimulationSectionReorderItem> items, CancellationToken ct) =>
        {
            await service.ReorderAsync(items, ct);
            return Results.Ok();
        })
            .WithName("ReorderSections")
            .WithSummary("Reorder simulation sections")
            .WithDescription("Sets the display order from the list of section ids and positions. Admin only.")
            .Produces(StatusCodes.Status200OK)
            .RequireAuthorization(AuthPolicies.AdminOnly);

        // PUT /{id:guid} — rinomina sezione — AdminOnly
        group.MapPut("{id:guid}", async (DailySimulationSectionService service, Guid id, UpdateSimulationSectionDto dto, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
            {
                return TypedResults.Problem(new ProblemDetails { Title = "Nome non valido", Status = 400, Detail = "Il nome è obbligatorio." });
            }

            if (await service.HasStartTimeConflictAsync(dto.StartTime, id, ct))
            {
                return StartTimeConflictProblem();
            }

            bool found;
            try
            {
                found = await service.UpdateAsync(id, dto.Name, dto.StartTime, ct);
            }
            catch (DbUpdateException ex) when (DailySimulationSectionService.IsStartTimeConflict(ex))
            {
                return StartTimeConflictProblem();
            }

            return found ? Results.Ok() : TypedResults.Problem(new ProblemDetails { Title = "Not Found", Status = 404, Detail = "Sezione non trovata." });
        })
            .WithName("UpdateSection")
            .WithSummary("Update name and start time of a section")
            .WithDescription("Replaces name and start time (null clears it). 400 when another active section has the same start time.")
            .Produces(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound)
            .RequireAuthorization(AuthPolicies.AdminOnly);

        // DELETE /{id:guid} — soft delete — AdminOnly
        group.MapDelete("{id:guid}", async (DailySimulationSectionService service, Guid id, CancellationToken ct) =>
        {
            var found = await service.DeleteAsync(id, ct);
            return found ? Results.Ok() : TypedResults.Problem(new ProblemDetails { Title = "Not Found", Status = 404, Detail = "Sezione non trovata." });
        })
            .WithName("DeleteSection")
            .WithSummary("Soft-delete a simulation section")
            .WithDescription("Deactivates the section (logical delete): it frees its start time and no longer appears among the active ones. 404 when it does not exist. Admin only.")
            .Produces(StatusCodes.Status200OK)
            .ProducesDefaultProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(AuthPolicies.AdminOnly);

        return endpoints;
    }
}
