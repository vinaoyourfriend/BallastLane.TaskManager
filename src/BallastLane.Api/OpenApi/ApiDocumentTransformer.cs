using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace BallastLane.Api.OpenApi;

public sealed class ApiDocumentTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Info.Title = "Ballast Lane Task Manager API";
        document.Info.Version = "v1";
        document.Info.Description = "Identity cookie authentication. Fetch /api/auth/csrf before each write; "
            + "send requestToken in X-CSRF-TOKEN. Fetch a new token after login or logout. "
            + "Browser clients send the session cookie automatically on the same origin.";
        document.Components ??= new();
        document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
        {
            ["CookieAuth"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Cookie,
                Name = "BallastLane.Session",
                Description = "HttpOnly session cookie issued by POST /api/auth/login."
            },
            ["CsrfToken"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Header,
                Name = "X-CSRF-TOKEN",
                Description = "requestToken returned by GET /api/auth/csrf for the current session."
            }
        };
        foreach (var path in document.Paths)
        {
            if (path.Value.Operations is null) continue;
            foreach (var operation in path.Value.Operations)
            {
                var requirement = new OpenApiSecurityRequirement();
                if (path.Key.StartsWith("/api/tasks", StringComparison.Ordinal) ||
                    path.Key is "/api/auth/me" or "/api/auth/logout")
                    requirement[new OpenApiSecuritySchemeReference("CookieAuth", document)] = [];
                if (operation.Key.ToString().ToUpperInvariant() is "POST" or "PUT" or "DELETE" or "PATCH")
                    requirement[new OpenApiSecuritySchemeReference("CsrfToken", document)] = [];
                if (requirement.Count > 0) operation.Value.Security = [requirement];
            }
        }
        return Task.CompletedTask;
    }
}
