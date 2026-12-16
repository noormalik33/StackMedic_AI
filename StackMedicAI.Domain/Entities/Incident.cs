using StackMedicAI.Domain.Enums;
namespace StackMedicAI.Domain.Entities;
public class Incident { public Guid Id {get;set;} = Guid.NewGuid(); public DateTime CreatedAt {get;set;} = DateTime.UtcNow; public Guid TestRunId {get;set;} public IncidentStatus Status {get;set;} = IncidentStatus.Open; public string Summary {get;set;} = ""; }
