namespace StackMedicAI.Application.DTOs;

public sealed record DashboardDto(int Projects, int Endpoints, int Passed, int Failed)
{
    public int Tests => Passed + Failed;
    public double? SuccessRate => Tests == 0 ? null : 100d * Passed / Tests;
    public double? AverageMs { get; init; }
    public int Enabled { get; init; }
    public int Manual { get; init; }
    public int Automatic { get; init; }
    public int Active { get; init; }
    public int Resolved { get; init; }
    public int Critical { get; init; }
    public int Warning { get; init; }
    public int Completed { get; init; }
    public int Processing { get; init; }
    public int Pending { get; init; }
    public int FailedReports { get; init; }
    public int Unread { get; init; }
    public int Healthy { get; init; }
    public int Unhealthy { get; init; }
    public DashboardEvent[] Activity { get; init; } = [];
    public SystemCounts? System { get; init; }
}

public sealed record DashboardEvent(DateTime At, string Kind, string Endpoint, string Outcome,
    Guid? IncidentId = null, long? Milliseconds = null);
public sealed record SystemCounts(int Users, int Developers, int Administrators, int Documents, int Chunks, int Embeddings);
public sealed record AccountRow(Guid Id, string? Email, string FullName, bool EmailConfirmed,
    bool Admin, bool Developer, bool Self);
public sealed record DocumentRow(Guid Id, string Title, string SourceUrl, bool Approved, int Chunks, int Embeddings);
public sealed record RoleChange(string Role);