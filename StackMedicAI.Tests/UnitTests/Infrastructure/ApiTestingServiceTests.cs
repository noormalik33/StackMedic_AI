using StackMedicAI.Infrastructure.ApiTesting;
namespace StackMedicAI.Tests.UnitTests.Infrastructure;
public class ApiTestingServiceTests
{
    [Fact] public void AllowedDemo()=>Assert.Equal("httpbin.org",SafeUrlValidator.Validate("https://httpbin.org/status/200").Host);
    [Theory]
    [InlineData("http://localhost/")]
    [InlineData("https://example.com/")]
    [InlineData("https://httpbin.org/redirect/1")]
    [InlineData("https://10.0.0.1/")]
    [InlineData("https://172.16.0.1/")]
    [InlineData("https://192.168.1.1/")]
    [InlineData("https://127.0.0.1/")]
    [InlineData("https://169.254.169.254/")]
    [InlineData("https://[::1]/")]
    [InlineData("https://[fe80::1]/")]
    [InlineData("https://[::ffff:127.0.0.1]/")]
    [InlineData("https://httpbin.org/status/200?next=http://127.0.0.1/")]
    public void RejectUnsafeOrRedirectingDestinations(string url)=>Assert.Throws<InvalidOperationException>(()=>SafeUrlValidator.Validate(url));
}
