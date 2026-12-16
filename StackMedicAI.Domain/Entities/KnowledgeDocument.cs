using StackMedicAI.Domain.Enums;
namespace StackMedicAI.Domain.Entities;
public class KnowledgeDocument { public Guid Id {get;set;} = Guid.NewGuid(); public DateTime CreatedAt {get;set;} = DateTime.UtcNow; public string Title {get;set;} = ""; public string SourceUrl {get;set;} = ""; public string Content {get;set;} = ""; public bool Approved {get;set;} }
