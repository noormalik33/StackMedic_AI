using System.Diagnostics; using StackMedicAI.Domain.Entities; using StackMedicAI.Application.Interfaces.Services; namespace StackMedicAI.Infrastructure.ApiTesting;
public class ApiTestingService(HttpClient client):IApiTestingService
{
    public async Task<ApiTestRun> RunAsync(ApiEndpoint e,CancellationToken ct=default)
    {
        using var request=HttpRequestBuilder.Build(e); using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct); timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(e.TimeoutSeconds,1,60))); var sw=Stopwatch.StartNew(); var r=new ApiTestRun{EndpointId=e.Id,ExecutionStatus="Running"};
        try { using var response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,timeout.Token); r.StatusCode=(int)response.StatusCode; r.ResponseBody=Redactor.Body(await response.Content.ReadAsStringAsync(timeout.Token)); r.IsPassed=r.StatusCode==e.ExpectedStatusCode; r.ResponseSummary=ResponseSanitizer.Summarize(r.StatusCode.Value); r.ErrorCategory=ResponseAnalyzer.Classify(r.StatusCode); r.ExecutionStatus="Completed"; }
        catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}
        catch(OperationCanceledException) when(!ct.IsCancellationRequested){r.ResponseSummary="Request timed out";r.ErrorCategory="Timeout";r.ErrorDetails="The configured request timeout elapsed.";r.ExecutionStatus="TimedOut";}
        catch(HttpRequestException ex){r.ResponseSummary="Network request failed";r.ErrorCategory="Network";r.ErrorDetails=Redactor.Error(ex);r.ExecutionStatus="ConnectionFailed";}
        catch(Exception ex){r.ResponseSummary="Request execution failed";r.ErrorCategory="Execution";r.ErrorDetails=Redactor.Error(ex);r.ExecutionStatus="Failed";}
        r.ResponseTimeMs=sw.ElapsedMilliseconds;r.LatencyMs=r.ResponseTimeMs;if(r.IsPassed && r.ResponseTimeMs>e.ResponseThresholdMs){r.IsPassed=false;r.ErrorCategory="Latency";r.ResponseSummary+="; exceeded configured latency threshold";}return r;
    }
}

