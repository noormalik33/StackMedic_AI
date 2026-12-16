using System.Net;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Infrastructure.ApiTesting;
namespace StackMedicAI.Tests.UnitTests.Infrastructure;
public class ApiTestingEngineTests
{
    [Fact]
    public void BuildsPostWithQueryAndNonSensitiveHeaders()
    {
        var request=HttpRequestBuilder.Build(new ApiEndpoint{Url="https://httpbin.org/get",HttpMethod="POST",QueryParameters="{\"mode\":\"demo\"}",RequestHeaders="{\"X-Test\":\"ok\",\"Authorization\":\"secret\"}",RequestBody="{\"value\":1}"});
        Assert.Equal(HttpMethod.Post,request.Method);
        Assert.Contains("mode=demo",request.RequestUri!.Query);
        Assert.True(request.Headers.Contains("X-Test"));
        Assert.False(request.Headers.Contains("Authorization"));
    }

    [Fact]
    public void RedactsSensitiveValuesAndBoundsBody()
    {
        var result=Redactor.Body("authorization: bearer-secret; password: hidden");
        Assert.DoesNotContain("bearer-secret",result);
        Assert.DoesNotContain("hidden",result);
        Assert.True(Redactor.Body(new string('x',Redactor.MaxBodyLength+10))!.Length <= Redactor.MaxBodyLength+20);
    }

    [Fact]
    public async Task RecordsTimeoutAsFailedExecution()
    {
        using var client=new HttpClient(new DelayedHandler()) { Timeout=TimeSpan.FromSeconds(5) };
        var result=await new ApiTestingService(client).RunAsync(new ApiEndpoint{Url="https://httpbin.org/get",TimeoutSeconds=1});
        Assert.Equal("TimedOut",result.ExecutionStatus);
        Assert.Equal("Timeout",result.ErrorCategory);
        Assert.False(result.IsPassed);
    }
    [Fact]
    public void RedactsNestedCredentialsAndPreservesPublicJson()
    {
        var body = Redactor.Body("""{"items":[{"api_key":"first, second","access_token":"third","ok":true}],"password":{"text":"fourth"}}""");
        using var json = System.Text.Json.JsonDocument.Parse(body!);
        var item = json.RootElement.GetProperty("items")[0];
        Assert.True(item.GetProperty("ok").GetBoolean());
        Assert.Equal("[REDACTED]", item.GetProperty("api_key").GetString());
        Assert.Equal("[REDACTED]", item.GetProperty("access_token").GetString());
        Assert.Equal("[REDACTED]", json.RootElement.GetProperty("password").GetString());
    }

    [Fact]
    public void RedactsFullAuthorizationAndCookieValuesAndBlocksApiKeyHeaders()
    {
        var error = Redactor.Error(new Exception("Authorization: Bearer hidden-value\r\nCookie: a=hidden-one; b=hidden-two"));
        Assert.DoesNotContain("hidden", error);
        Assert.True(Redactor.IsSensitiveName("X-ApiKey"));
        Assert.True(Redactor.IsSensitiveName("api_key"));
    }

    private sealed class DelayedHandler:HttpMessageHandler { protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancellationToken){await Task.Delay(Timeout.Infinite,cancellationToken);return new HttpResponseMessage(HttpStatusCode.OK);} }
}
