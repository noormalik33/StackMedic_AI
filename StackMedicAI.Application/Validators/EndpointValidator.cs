using System.Net;
using System.Net.Sockets;
namespace StackMedicAI.Application.Validators;
public static class EndpointValidator
{
    private static readonly HashSet<string> Methods = new(StringComparer.OrdinalIgnoreCase) { "GET", "POST", "PUT", "PATCH", "DELETE", "HEAD", "OPTIONS" };
    public static bool IsValidMethod(string? method) => !string.IsNullOrWhiteSpace(method) && Methods.Contains(method.Trim());
    public static async Task<bool> IsSafeUrlAsync(string? url)
    {
        if (!Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Fragment) || string.IsNullOrEmpty(uri.Host)) return false;
        if (Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")=="Development" && Uri.TryCreate(Environment.GetEnvironmentVariable("STACKMEDICAI_TRUSTED_DEMO_ORIGIN"),UriKind.Absolute,out var trusted) && uri.GetLeftPart(UriPartial.Authority).Equals(trusted.GetLeftPart(UriPartial.Authority),StringComparison.OrdinalIgnoreCase)) return true;
        if (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || uri.Host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase) || uri.Host.Equals("metadata.google.internal", StringComparison.OrdinalIgnoreCase)) return false;
        if (IPAddress.TryParse(uri.Host, out var address)) return IsPublic(address);
        try { var addresses = await Dns.GetHostAddressesAsync(uri.Host); return addresses.Length > 0 && addresses.All(IsPublic); }
        catch (SocketException) { return false; }
    }
    private static bool IsPublic(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6) return IsPublic(address.MapToIPv4());
        if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any)) return false;
        if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
        {
            var bytes = address.GetAddressBytes();
            return bytes[0] != 10 && !(bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) && !(bytes[0] == 192 && bytes[1] == 168) && !(bytes[0] == 169 && bytes[1] == 254);
        }
        return !address.IsIPv6LinkLocal && !address.IsIPv6SiteLocal && !address.IsIPv6UniqueLocal;
    }
}
