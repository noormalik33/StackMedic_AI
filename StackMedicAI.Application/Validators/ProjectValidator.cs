namespace StackMedicAI.Application.Validators; public static class ProjectValidator { public static bool IsValid(string? name)=>!string.IsNullOrWhiteSpace(name)&&name.Length<=120; }
