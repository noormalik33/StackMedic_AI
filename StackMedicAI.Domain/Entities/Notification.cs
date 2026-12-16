using StackMedicAI.Domain.Enums;
namespace StackMedicAI.Domain.Entities;
public class Notification { public Guid Id {get;set;} = Guid.NewGuid(); public DateTime CreatedAt {get;set;} = DateTime.UtcNow; public Guid UserId {get;set;} public string Message {get;set;} = ""; public bool IsRead {get;set;} public NotificationType Type {get;set;} }
