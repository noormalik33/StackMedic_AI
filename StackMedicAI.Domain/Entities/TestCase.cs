using StackMedicAI.Domain.Enums;
namespace StackMedicAI.Domain.Entities;
public class TestCase { public Guid Id {get;set;} = Guid.NewGuid(); public DateTime CreatedAt {get;set;} = DateTime.UtcNow; public Guid EndpointId {get;set;} public string Name {get;set;} = ""; public int ExpectedStatusCode {get;set;} = 200; public string RequestBody {get;set;} = ""; public bool Approved {get;set;} }
