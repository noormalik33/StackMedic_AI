using StackMedicAI.Domain.Enums;
namespace StackMedicAI.Domain.Entities;
public class DiagnosticReport { public Guid Id {get;set;} = Guid.NewGuid(); public DateTime CreatedAt {get;set;} = DateTime.UtcNow; public Guid IncidentId {get;set;} public DiagnosticStatus Status {get;set;} = DiagnosticStatus.Pending; public string Analysis {get;set;} = ""; public string SourcesJson {get;set;} = "[]"; }
