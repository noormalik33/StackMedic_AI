using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace StackMedicAI.Infrastructure.ApiTesting;

public static partial class Redactor
{
    public const int MaxBodyLength = 64 * 1024;
    private const string Mask = "[REDACTED]";
    private const string Names = "authorization|password|token|api[-_]?key|cookie|secret";

    public static bool IsSensitiveName(string name) => SensitiveName().IsMatch(name);

    public static string? Body(string? value)
    {
        if (string.IsNullOrEmpty(value)) return value;
        var bounded = Limit(value);
        if (!IsSensitiveName(bounded) && !bounded.Contains("\\u", StringComparison.Ordinal)) return bounded;
        if (bounded.AsSpan().TrimStart() is ['{' or '[', ..])
        {
            // Decode escaped property names and redact whole values, including objects.
            try
            {
                var root = JsonNode.Parse(bounded)!;
                Scrub(root);
                return Limit(root.ToJsonString());
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidOperationException)
            {
                // Malformed or truncated JSON cannot be safely traversed.
                return Mask;
            }
        }
        return Limit(ScrubText(bounded));
    }

    private static void Scrub(JsonNode node)
    {
        if (node is JsonObject obj)
        {
            foreach (var key in obj.Select(pair => pair.Key).ToArray())
                if (IsSensitiveName(key)) obj[key] = Mask;
                else if (obj[key] is { } child) Scrub(child);
        }
        else if (node is JsonArray items)
        {
            for (var i = 0; i < items.Count; i++)
                if (items[i] is { } item) Scrub(item);
        }
        else if (node is JsonValue leaf && leaf.TryGetValue<string>(out var text))
        {
            var safe = ScrubText(text);
            if (safe != text) leaf.ReplaceWith(safe);
        }
    }

    private static string Limit(string text) =>
        text.Length <= MaxBodyLength ? text : text[..MaxBodyLength] + "… [truncated]";

    public static string Error(Exception ex) => Body(ex.Message) ?? "Request failed";

    private static string ScrubText(string text) => SensitiveValue().Replace(HeaderValue().Replace(text, "$1" + Mask), "$1" + Mask);

    [GeneratedRegex(Names, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SensitiveName();

    [GeneratedRegex("""((?:authorization|cookie)\s*[:=]\s*)[^\r\n]*""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HeaderValue();

    [GeneratedRegex("""((?:password|token|api[-_]?key|secret)["']?\s*[:=]\s*)(?:"(?:\\.|[^"\\])*"?|'[^']*'?|[^&;,\r\n]+)""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SensitiveValue();
}
