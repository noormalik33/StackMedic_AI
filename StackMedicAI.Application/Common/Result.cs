namespace StackMedicAI.Application.Common; public sealed record Result<T>(bool Success,T? Value,string? Error);
