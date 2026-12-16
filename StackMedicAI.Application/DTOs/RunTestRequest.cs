namespace StackMedicAI.Application.DTOs; public sealed record RunTestRequest(Guid EndpointId);
public sealed record TestSuggestionDto(string Name, string Method, string Rationale);
