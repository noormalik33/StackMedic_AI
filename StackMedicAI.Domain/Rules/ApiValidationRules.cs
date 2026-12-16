namespace StackMedicAI.Domain.Rules; public static class ApiValidationRules { public static bool ValidStatus(int code)=>code is >=100 and <=599; }
