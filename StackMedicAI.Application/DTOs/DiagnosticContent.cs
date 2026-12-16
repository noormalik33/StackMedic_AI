using System.Text.Json;

namespace StackMedicAI.Application.DTOs;

public sealed class DiagnosticContent
{
    public string? Severity { get; private set; }
    public List<string> ObservedFacts { get; } = [];
    public List<string> PossibleCauses { get; } = [];
    public List<string> RecommendedSteps { get; } = [];
    public string? Uncertainty { get; private set; }
    public List<string> Sources { get; } = [];

    public static DiagnosticContent Read(DiagnosticDto report)
    {
        var content = new DiagnosticContent();
        if (!string.Equals(report.Status, "Completed", StringComparison.OrdinalIgnoreCase)) return content;

        // Older reports may only have the separate source list, or only some analysis fields.
        if (Parse(report.Analysis) is { ValueKind: JsonValueKind.Object } root)
        {
            foreach (var field in root.EnumerateObject())
            {
                switch (field.Name.ToLowerInvariant())
                {
                    case "observedfacts": content.ObservedFacts.AddRange(Strings(field.Value)); break;
                    case "severity": content.Severity = Text(field.Value); break;
                    case "possiblecauses": content.PossibleCauses.AddRange(Strings(field.Value)); break;
                    case "recommendedsolutions":
                    case "recommendedsteps": content.RecommendedSteps.AddRange(Strings(field.Value)); break;
                    case "uncertainty": content.Uncertainty = Text(field.Value); break;
                    case "sources": content.AddSources(field.Value); break;
                }
            }
        }
        if (Parse(report.SourcesJson) is { } sources) content.AddSources(sources);
        return content;
    }

    private static JsonElement? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<JsonElement>(json); }
        catch (JsonException) { return null; }
    }

    private static string? Text(JsonElement value) =>
        value.ValueKind == JsonValueKind.String && value.GetString()?.Trim() is { Length: > 0 } text ? text : null;

    private static IEnumerable<string> Strings(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in value.EnumerateArray())
                if (Text(item) is { } text) yield return text;
        }
        else if (Text(value) is { } single) yield return single;
    }

    private void AddSources(JsonElement value)
    {
        foreach (var source in Strings(value))
        {
            if (Uri.TryCreate(source, UriKind.Absolute, out var uri) &&
                uri.Scheme is "https" or "http" && uri.UserInfo.Length == 0 &&
                !Sources.Contains(uri.AbsoluteUri))
                Sources.Add(uri.AbsoluteUri);
        }
    }
}
