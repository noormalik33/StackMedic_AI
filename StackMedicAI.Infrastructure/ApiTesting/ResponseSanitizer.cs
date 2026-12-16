namespace StackMedicAI.Infrastructure.ApiTesting; public static class ResponseSanitizer { public static string Summarize(int code)=>$"HTTP {code}: {ResponseAnalyzer.Classify(code)}"; }
