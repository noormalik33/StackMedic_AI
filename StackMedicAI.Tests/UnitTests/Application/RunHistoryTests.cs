using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Services;
using StackMedicAI.Domain.Entities;

namespace StackMedicAI.Tests.UnitTests.Application;

public sealed class RunHistoryTests
{
    private static RunContextDto Describe(ApiTestRun run) =>
        RunMetadata.Describe(run, "Inventory", "Search", "HEAD", "https://current.example/check?key=hidden");

    [Theory]
    [InlineData(true, "Automatic")]
    [InlineData(false, "Manual")]
    public void StoresExecutionSourceIndependentOfMonitoringSetting(bool automatic, string expected)
    {
        var endpoint = new ApiEndpoint
        {
            MonitoringEnabled = true, HttpMethod = "GET",
            Url = "https://example.org/products?key=hidden#fragment"
        };
        var run = new ApiTestRun { EndpointId = endpoint.Id, RequestMetadata = RunMetadata.Capture(endpoint, automatic) };
        Assert.DoesNotContain("hidden", run.RequestMetadata);
        var context = Describe(run);
        Assert.Equal(expected, context.Source);
        Assert.False(context.UsesCurrentEndpoint);
        Assert.Equal("GET", context.HttpMethod);
        Assert.Equal("https://example.org/products", context.ApiUrl);
        Assert.Equal(run.Id, context.TestRunId);
        Assert.Equal(endpoint.Id, context.EndpointId);
    }

    [Fact]
    public void LegacyRunKeepsItsOriginalRequestAndResponseTimeWithoutInferringSource()
    {
        var run = new ApiTestRun
        {
            RequestMetadata = "POST https://old.example/manual?token=hidden",
            LatencyMs = 0, ResponseTimeMs = 145
        };
        var item = TestExecutionService.ToDto(run, Describe(run), null);
        Assert.Equal("Unknown", item.Run!.Source);
        Assert.Equal("POST https://old.example/manual", item.RequestMetadata);
        Assert.Equal(145, item.ResponseTimeMs);
        Assert.Null(item.StatusCode);
        Assert.Null(item.IncidentId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Automatic")]
    [InlineData("GET https://user:secret@example.org/")]
    [InlineData("GET javascript:alert(1)")]
    public void MissingOrUnsafeMetadataUsesLabeledCurrentSettings(string? metadata)
    {
        var run = new ApiTestRun { RequestMetadata = metadata };
        var context = Describe(run);
        Assert.True(context.UsesCurrentEndpoint);
        Assert.Equal("Unknown", context.Source);
        Assert.Equal("https://current.example/check", context.ApiUrl);
        Assert.Null(TestExecutionService.ToDto(run, context, null).RequestMetadata);
    }

    [Fact]
    public void OnlyLinkedFailedRunsHaveAnIncidentAction()
    {
        var incident = Guid.NewGuid();
        var run = new ApiTestRun();
        Assert.Equal(incident, TestExecutionService.ToDto(run, Describe(run), incident).IncidentId);
        Assert.Null(TestExecutionService.ToDto(run, Describe(run), null).IncidentId);
        run.IsPassed = true;
        Assert.Null(TestExecutionService.ToDto(run, Describe(run), incident).IncidentId);
    }

    [Fact]
    public void ReadsGeminiAndLegacyFieldsAndFiltersUnsafeSources()
    {
        var report = new DiagnosticDto(Guid.NewGuid(), Guid.NewGuid(), "Completed",
            """
            {"possibleCauses":["Timeout",null,42],"Severity":"Critical","recommendedSteps":["Check latency"],
             "uncertainty":"Limited evidence","sources":["https://example.org/docs","javascript:alert(1)"]}
            """,
            """["https://example.org/docs","https://user:secret@example.org/","data:text/html,bad","https://example.org/faq"]""");
        var content = DiagnosticContent.Read(report);
        Assert.Equal("Critical", content.Severity);
        Assert.Equal("Timeout", Assert.Single(content.PossibleCauses));
        Assert.Equal("Check latency", Assert.Single(content.RecommendedSteps));
        Assert.Equal("Limited evidence", content.Uncertainty);
        Assert.Equal(new[] { "https://example.org/docs", "https://example.org/faq" }, content.Sources);
    }

    [Theory]
    [InlineData("Completed", "broken", 1)]
    [InlineData("Completed", null, 1)]
    [InlineData("Completed", "[]", 1)]
    [InlineData("Failed", "internal provider error", 0)]
    public void MissingAnalysisDoesNotLeakRawTextOrInventSeverity(string status, string? analysis, int sourceCount)
    {
        var content = DiagnosticContent.Read(new(Guid.NewGuid(), Guid.NewGuid(), status, analysis,
            """["https://example.org/docs"]"""));
        Assert.Null(content.Severity);
        Assert.Empty(content.PossibleCauses);
        Assert.Equal(sourceCount, content.Sources.Count);
    }
}
