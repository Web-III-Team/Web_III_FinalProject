using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Profile.Api.Security;

/// <summary>Documents the bearer requirement and 401/403 responses on every operation that isn't anonymous.</summary>
public sealed class BearerOperationFilter : IOperationFilter
{
    /// <inheritdoc />
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        if (metadata.OfType<IAllowAnonymous>().Any()) return;

        operation.Security = new List<OpenApiSecurityRequirement>
        {
            new() { [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = new List<string>() },
        };
        operation.Responses ??= new OpenApiResponses();
        operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Bearer token missing or invalid." });
        operation.Responses.TryAdd("403", new OpenApiResponse { Description = "The token's user doesn't own this profile." });
    }
}
