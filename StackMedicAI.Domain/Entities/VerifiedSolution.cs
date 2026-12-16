using StackMedicAI.Domain.Enums;
namespace StackMedicAI.Domain.Entities;
public class VerifiedSolution { public Guid Id {get;set;} = Guid.NewGuid(); public DateTime CreatedAt {get;set;} = DateTime.UtcNow; public Guid IncidentId {get;set;} public string Content {get;set;} = ""; public bool Approved {get;set;} }
