namespace StackMedicAI.Domain.ValueObjects;
public sealed record ApiUrl { public Uri Value {get;} public ApiUrl(string value) { if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme != "https" || !string.IsNullOrEmpty(uri.UserInfo)) throw new ArgumentException("HTTPS URL required."); Value=uri; } }
