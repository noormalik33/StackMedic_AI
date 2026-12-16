namespace StackMedicAI.Shared.Services;

public sealed class ProfilePreferences
{
    public event Action<string, string, string>? Saved;
    public void Notify(string account, string name, string avatar) => Saved?.Invoke(account, name, avatar);
}
