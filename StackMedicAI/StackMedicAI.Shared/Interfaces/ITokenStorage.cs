namespace StackMedicAI.Shared.Interfaces; public interface ITokenStorage { Task<string?> GetAsync(); Task SetAsync(string token); Task ClearAsync(); }
