using StackMedicAI.Domain.Enums;
namespace StackMedicAI.Domain.Entities;
public class Project { public Guid Id {get;set;} = Guid.NewGuid(); public DateTime CreatedAt {get;set;} = DateTime.UtcNow; public Guid UserId {get;set;} public string Name {get;set;} = ""; public string Description {get;set;} = ""; }
