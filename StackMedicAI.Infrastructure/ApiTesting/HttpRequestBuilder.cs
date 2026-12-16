using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using StackMedicAI.Domain.Entities;
namespace StackMedicAI.Infrastructure.ApiTesting;
public static class HttpRequestBuilder
{
    public static HttpRequestMessage Build(ApiEndpoint endpoint)
    {
        var uri=SafeUrlValidator.Validate(endpoint.Url);
        if(!string.IsNullOrWhiteSpace(endpoint.QueryParameters))
        {
            var query=JsonSerializer.Deserialize<Dictionary<string,string>>(endpoint.QueryParameters) ?? new();
            var builder=new UriBuilder(uri); var separator=string.IsNullOrEmpty(builder.Query)?"":"&";
            builder.Query=builder.Query.TrimStart('?')+separator+string.Join("&",query.Select(x=>$"{Uri.EscapeDataString(x.Key)}={Uri.EscapeDataString(x.Value)}")); uri=builder.Uri;
        }
        var method=endpoint.HttpMethod.Trim().ToUpperInvariant() switch { "GET"=>HttpMethod.Get,"POST"=>HttpMethod.Post,"PUT"=>HttpMethod.Put,"PATCH"=>HttpMethod.Patch,"DELETE"=>HttpMethod.Delete,"HEAD"=>HttpMethod.Head,"OPTIONS"=>HttpMethod.Options,_=>throw new InvalidOperationException("HTTP method is not supported.") };
        var request=new HttpRequestMessage(method,uri);
        if(!string.IsNullOrWhiteSpace(endpoint.RequestHeaders))
        {
            var headers=JsonSerializer.Deserialize<Dictionary<string,string>>(endpoint.RequestHeaders) ?? new();
            foreach(var header in headers) if(!Redactor.IsSensitiveName(header.Key) && !header.Key.Equals("Host",StringComparison.OrdinalIgnoreCase)) request.Headers.TryAddWithoutValidation(header.Key,header.Value);
        }
        if(method!=HttpMethod.Get && method!=HttpMethod.Head && !string.IsNullOrEmpty(endpoint.RequestBody)) request.Content=new StringContent(endpoint.RequestBody,Encoding.UTF8,"application/json");
        return request;
    }
}
