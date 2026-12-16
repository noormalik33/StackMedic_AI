using StackMedicAI.Domain.Enums;
namespace StackMedicAI.Domain.Entities;
public class KnowledgeChunk { public Guid Id {get;set;} = Guid.NewGuid(); public DateTime CreatedAt {get;set;} = DateTime.UtcNow; public Guid DocumentId {get;set;} public string Content {get;set;} = ""; public string EmbeddingJson {get;set;} = "[]"; }
