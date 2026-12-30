using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.OpenApi;
using MyApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace MyApi.Swagger;

/// <summary>
/// Enriches OpenAPI operations with:
///   - Per-endpoint Bearer lock icons ONLY on protected routes
///   - Role badges (`[Admin]`, `[Coordinator/Admin]`, `[Evaluator/Admin]`, `[Auth]`)
///   - Humanized summaries when XML docs are omitted
///   - Standardized 400/401/403 error response schemas
///   - Friendly tag names and deprecation flags for legacy endpoints
/// </summary>
public sealed partial class SwaggerMetadataOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var methodInfo = context.MethodInfo;
        var controllerType = methodInfo.DeclaringType;

        // 1. Friendly tag normalization (zero route breakage)
        NormalizeTags(operation, context.ApiDescription.RelativePath);

        // 2. Detect [AllowAnonymous] / [Authorize] accurately
        var allowAnonymous = methodInfo.GetCustomAttribute<AllowAnonymousAttribute>() is not null;
        var authAttributes = new List<AuthorizeAttribute>();
        if (!allowAnonymous)
        {
            if (controllerType is not null)
                authAttributes.AddRange(controllerType.GetCustomAttributes<AuthorizeAttribute>(inherit: true));
            authAttributes.AddRange(methodInfo.GetCustomAttributes<AuthorizeAttribute>(inherit: true));
        }

        var isProtected = authAttributes.Count > 0;
        var policyBadge = ResolvePolicyBadge(authAttributes);

        // 3. Per-endpoint Bearer security lock icon
        if (isProtected)
        {
            operation.Security =
            [
                new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
                }
            ];
        }
        else
        {
            operation.Security = [];
        }

        // 4. Legacy deprecation flag
        var relPath = (context.ApiDescription.RelativePath ?? string.Empty).ToLowerInvariant();
        var isDeprecatedLegacy = relPath.Contains("legacy-stats", StringComparison.Ordinal);
        if (isDeprecatedLegacy)
            operation.Deprecated = true;

        // 5. Readable summary + role badge
        var baseSummary = string.IsNullOrWhiteSpace(operation.Summary)
            ? HumanizeActionName(methodInfo.Name)
            : operation.Summary.Trim();

        if (isDeprecatedLegacy && !baseSummary.Contains("Deprecated", StringComparison.OrdinalIgnoreCase))
            baseSummary = $"{baseSummary} (Deprecated — use /api/governorates/{{id}}/stats)";

        operation.Summary = policyBadge is not null && !baseSummary.StartsWith('[')
            ? $"{policyBadge} {baseSummary}"
            : baseSummary;

        // 6. Standard error response docs
        operation.Responses ??= new OpenApiResponses();
        var httpMethod = context.ApiDescription.HttpMethod?.ToUpperInvariant();
        var errorSchema = context.SchemaGenerator.GenerateSchema(typeof(ApiResponse), context.SchemaRepository);

        if (httpMethod is "POST" or "PUT" or "PATCH")
            EnsureErrorResponse(operation, "400", "Validation or business rule error.", errorSchema);

        if (isProtected)
        {
            EnsureErrorResponse(operation, "401", "Authentication required (missing or invalid JWT).", errorSchema);
            if (policyBadge is "[Admin]" or "[Coordinator / Admin]" or "[Evaluator / Admin]")
                EnsureErrorResponse(operation, "403", "Insufficient permissions for this role.", errorSchema);
        }
    }

    private static void NormalizeTags(OpenApiOperation operation, string? relativePath)
    {
        if (operation.Tags is null || operation.Tags.Count == 0) return;
        var path = (relativePath ?? string.Empty).ToLowerInvariant();
        var renamed = new HashSet<OpenApiTagReference>();

        foreach (var tag in operation.Tags)
        {
            var name = tag.Name switch
            {
                "Ai" => "AI",
                "ApiKeys" => "API Keys",
                "BookSubmissions" => "Book Submissions",
                "Social" when path.Contains("/clubs") => "Book Clubs",
                "Social" when path.Contains("/polls") => "Polls",
                "Social" when path.Contains("/tags") => "Tags",
                "Social" when path.Contains("/follow") || path.Contains("/shares") => "Follows & Shares",
                _ => tag.Name
            };
            if (!string.IsNullOrWhiteSpace(name))
                renamed.Add(new OpenApiTagReference(name));
        }

        operation.Tags = renamed;
    }

    private static void EnsureErrorResponse(OpenApiOperation op, string code, string description, IOpenApiSchema schema)
    {
        if (op.Responses!.ContainsKey(code)) return;
        op.Responses[code] = new OpenApiResponse
        {
            Description = description,
            Content = new Dictionary<string, IOpenApiMediaType>
            {
                ["application/json"] = new OpenApiMediaType { Schema = schema }
            }
        };
    }

    private static string? ResolvePolicyBadge(List<AuthorizeAttribute> attrs)
    {
        if (attrs.Count == 0) return null;
        if (attrs.Any(a => a.Policy == "RequireAdmin")) return "[Admin]";
        if (attrs.Any(a => a.Policy == "RequireEvaluatorOrAdmin")) return "[Evaluator / Admin]";
        if (attrs.Any(a => a.Policy == "RequireCoordinatorOrAdmin")) return "[Coordinator / Admin]";
        return "[Auth]";
    }

    private static string HumanizeActionName(string name)
    {
        var cleaned = name.EndsWith("Async", StringComparison.Ordinal) ? name[..^5] : name;
        var spaced = CamelCaseBoundaryRegex().Replace(cleaned, " $1").Trim();
        return spaced.Length == 0 ? name : char.ToUpperInvariant(spaced[0]) + spaced[1..].ToLowerInvariant();
    }

    [GeneratedRegex("([A-Z])")]
    private static partial Regex CamelCaseBoundaryRegex();
}

/// <summary>
/// Filters operations into focused Swagger UI document tabs:
///   - `v1`: All endpoints
///   - `v1-public`: Public + participant-accessible endpoints
///   - `v1-staff`: Coordinator &amp; evaluator workflow endpoints
///   - `v1-admin`: Admin-only &amp; ops endpoints
/// </summary>
public static class SwaggerDocSelector
{
    public static bool Includes(string docName, ApiDescription apiDesc)
    {
        if (docName == "v1") return true;

        var policies = new List<string?>();
        if (apiDesc.ActionDescriptor is ControllerActionDescriptor cad)
        {
            if (cad.MethodInfo.GetCustomAttribute<AllowAnonymousAttribute>() is null)
            {
                policies.AddRange(cad.ControllerTypeInfo.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Select(a => a.Policy));
                policies.AddRange(cad.MethodInfo.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Select(a => a.Policy));
            }
        }

        var isAdminOnly = policies.Contains("RequireAdmin");
        var isStaff = policies.Contains("RequireCoordinatorOrAdmin") || policies.Contains("RequireEvaluatorOrAdmin");

        return docName switch
        {
            "v1-public" => !isAdminOnly && !isStaff,
            "v1-staff" => isStaff,
            "v1-admin" => isAdminOnly,
            _ => true
        };
    }
}

/// <summary>
/// Rebuilds the root OpenAPI `tags` list from the actual normalized operation tags in each
/// document so renamed tags (`Book Submissions`, `API Keys`, `AI`, `Book Clubs`, `Polls`,
/// `Tags`, `Follows &amp; Shares`) never leave orphaned empty sections (`BookSubmissions`, `Social`, etc.).
/// </summary>
public sealed class SwaggerTagsDocumentFilter : IDocumentFilter
{
    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
    {
        var descriptions = (swaggerDoc.Tags ?? new HashSet<OpenApiTag>())
            .Where(t => !string.IsNullOrWhiteSpace(t.Name) && !string.IsNullOrWhiteSpace(t.Description))
            .ToDictionary(t => t.Name!, t => t.Description!, StringComparer.OrdinalIgnoreCase);

        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (swaggerDoc.Paths is not null)
        {
            foreach (var path in swaggerDoc.Paths.Values)
            {
                if (path.Operations is null) continue;
                foreach (var op in path.Operations.Values)
                {
                    if (op.Tags is null) continue;
                    foreach (var tag in op.Tags)
                    {
                        if (!string.IsNullOrWhiteSpace(tag.Name))
                            usedNames.Add(tag.Name);
                    }
                }
            }
        }

        swaggerDoc.Tags = usedNames
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .Select(n => new OpenApiTag
            {
                Name = n,
                Description = descriptions.GetValueOrDefault(n)
            })
            .ToHashSet();
    }
}
