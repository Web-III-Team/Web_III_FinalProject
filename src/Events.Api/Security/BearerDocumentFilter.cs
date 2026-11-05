using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Events.Api.Security;

/// <summary>Documents bearer requirements on protected operations with document-bound references.</summary>
public sealed class BearerDocumentFilter : IDocumentFilter
{
    /// <inheritdoc />
    public void Apply(OpenApiDocument document, DocumentFilterContext context)
    {
        foreach (var path in document.Paths)
        {
            if (path.Value.Operations is null)
                continue;

            foreach (var entry in path.Value.Operations)
            {
                var description = context.ApiDescriptions.FirstOrDefault(api =>
                    string.Equals("/" + api.RelativePath?.Split('?')[0].TrimStart('/'), path.Key,
                        StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(api.HttpMethod, entry.Key.ToString(), StringComparison.OrdinalIgnoreCase));
                var metadata = description?.ActionDescriptor.EndpointMetadata;
                if (metadata is null || metadata.OfType<IAllowAnonymous>().Any() ||
                    !metadata.OfType<IAuthorizeData>().Any())
                    continue;

                var operation = entry.Value;
                operation.Security = new List<OpenApiSecurityRequirement>
                {
                    new() { [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>() }
                };
                operation.Responses ??= new OpenApiResponses();
                operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Bearer token missing or invalid." });
                operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Required identity or permission is missing." });
            }
        }
    }
}
