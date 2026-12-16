namespace StackMedicAI.Application.DTOs;

public sealed record HistoryPage(List<TestResultDto> Items, int Total, int Matched, int Passed);
