using Asp.Versioning;
using Asp.Versioning.Builder;
using Dr.NutrizioNino.Api.Services.Vision;

namespace Dr.NutrizioNino.Api.Endpoints;

public static class VisionProvidersMapping
{
    public static IEndpointRouteBuilder MapVisionProvidersEndpoints(this IEndpointRouteBuilder endpoints, ApiVersionSet versionSet)
    {
        var group = endpoints.MapGroup("api/v{version:apiVersion}/vision")
            .WithTags("Vision")
            .WithApiVersionSet(versionSet)
            .MapToApiVersion(ApiVersionFactory.Version1)
            .RequireAuthorization();

        group.MapGet("providers", (VisionProviderFactory factory) =>
            Results.Ok(factory.GetAll()))
        .Produces<IReadOnlyList<VisionProviderInfo>>()
        .WithSummary("List the available LLM providers")
        .WithDescription("Returns the LLM providers configured on the server for nutrient extraction from images. Requires JWT Bearer.")
        .WithName("GetVisionProviders");

        return endpoints;
    }
}
