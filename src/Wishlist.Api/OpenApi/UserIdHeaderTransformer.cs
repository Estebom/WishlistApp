using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Wishlist.Api.Services;

namespace Wishlist.Api.OpenApi;

/// <summary>
/// Declares the <c>X-User-Id</c> header in the OpenAPI document as an API key that every endpoint needs,
/// so Swagger UI shows an Authorize button where a user's ID can be entered once for all requests.
/// </summary>
public sealed class UserIdHeaderTransformer : IOpenApiDocumentTransformer
{
    private const string SchemeName = "UserId";

    /// <inheritdoc />
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[SchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = CurrentUser.HeaderName,
            Description = "The ID (GUID) of the user making the request. Stands in for real sign-in.",
        };

        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(SchemeName, document)] = [],
        });

        return Task.CompletedTask;
    }
}
