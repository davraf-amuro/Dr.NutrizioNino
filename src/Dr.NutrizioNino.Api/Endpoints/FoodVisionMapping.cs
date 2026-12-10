using System.Security.Claims;
using Asp.Versioning;
using Asp.Versioning.Builder;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;
using Dr.NutrizioNino.Api.Validators;
using Dr.NutrizioNino.Models.Dto;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Dr.NutrizioNino.Api.Endpoints;

public static class FoodVisionMapping
{
    public static IEndpointRouteBuilder MapFoodVisionEndpoints(this IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        var group = endpoints.MapGroup("api/v{version:apiVersion}/foods")
            .WithTags("Foods")
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(ApiVersionFactory.Version1)
            .RequireAuthorization();

        group.MapPost("extract-nutrients", async (
            VisionExtractionService service,
            IValidator<ExtractNutrientsRequest> validator,
            [FromBody] ExtractNutrientsRequest request,
            ClaimsPrincipal user,
            CancellationToken ct) =>
        {
            var validation = validator.Validate(request);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.Errors);
            }

            var result = await service.ExtractNutrientsAsync(request.Base64Image, request.MediaType, request.ProviderKey, ct);

            // Nessun nutriente estratto: l'immagine non è una tabella nutrizionale riconoscibile.
            if (result.Nutrients.Count == 0)
            {
                return Results.Problem(
                    detail: "Etichetta non riconosciuta. Verifica che l'immagine sia una tabella nutrizionale.",
                    statusCode: StatusCodes.Status422UnprocessableEntity);
            }

            return Results.Ok(result);
        })
        .RequireRateLimiting("vision")
        .Produces<ExtractionResultDto>()
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
        .ProducesProblem(StatusCodes.Status429TooManyRequests)
        .WithSummary("Extract nutrients from an image")
        .WithDescription("Sends a base64 image and the chosen LLM provider; returns the extracted nutrients with ExtractionStatus and the raw provider JSON. 400 (validation problem) when image or provider key is missing or the image exceeds about 10 MB, 422 when no nutrient is recognised. Rate limit: 3 requests per minute, shared by all users (429 beyond). Requires JWT Bearer.")
        .WithName("ExtractNutrientsFromImage");

        return endpoints;
    }
}
