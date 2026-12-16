namespace StackMedicAI.Domain.Rules; public static class TestResultRules { public static bool Passed(int? actual,int expected)=>actual==expected; }
