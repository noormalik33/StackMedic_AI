using StackMedicAI.Application.DTOs;
using StackMedicAI.Domain.Entities;

namespace StackMedicAI.Application.Services;

public static class RunMetadata
{
    // Only execution paths write these markers. Earlier rows contain "METHOD URL".
    public const string Manual = "StackMedicAI/1 Manual ";
    public const string Automatic = "StackMedicAI/1 Automatic ";

    public static string Capture(ApiEndpoint endpoint, bool automatic) =>
        (automatic ? Automatic : Manual) + $"{endpoint.HttpMethod} {SafeUrl(endpoint.Url)}";

    private static string? SafeUrl(string? value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("https" or "http") || !string.IsNullOrEmpty(uri.UserInfo))
            return null;

        // Never return query values, fragments or user information from legacy requests.
        return uri.GetLeftPart(UriPartial.Path);
    }

    public static RunContextDto Describe(ApiTestRun run, string project, string endpoint,
        string currentMethod, string currentUrl)
    {
        var request = run.RequestMetadata ?? "";
        var source = "Unknown";
        if (request.StartsWith(Manual, StringComparison.Ordinal))
        {
            source = "Manual";
            request = request[Manual.Length..];
        }
        else if (request.StartsWith(Automatic, StringComparison.Ordinal))
        {
            source = "Automatic";
            request = request[Automatic.Length..];
        }

        var parts = request.Split(' ', 2, StringSplitOptions.TrimEntries);
        var method = parts[0].ToUpperInvariant();
        var url = parts.Length == 2 ? SafeUrl(parts[1]) : null;
        var fallback = url is null || method is not ("GET" or "HEAD" or "POST" or "PUT" or "DELETE" or "PATCH" or "OPTIONS");
        return new(run.Id, run.EndpointId, project, endpoint,
            fallback ? currentMethod : method, fallback ? SafeUrl(currentUrl) : url,
            source, fallback, run.CreatedAt, run.StatusCode, run.ResponseTimeMs);
    }
}
