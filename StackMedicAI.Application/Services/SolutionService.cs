namespace StackMedicAI.Application.Services; public class SolutionService { public bool CanApprove(bool passingRetest,bool adminApproved)=>passingRetest && adminApproved; }
