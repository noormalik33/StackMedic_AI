using System.Security.Cryptography;
using System.Text;
using SQLite;
using StackMedicAI.Shared.Interfaces;

namespace StackMedicAI.Services;

public sealed class LocalDatabaseService : IOfflineStorage
{
    private const string Secret = "stackmedic.cache.key.v6";
    private readonly SQLiteAsyncConnection db = new(Path.Combine(FileSystem.AppDataDirectory, "stackmedic.db3"));
    private readonly SemaphoreSlim gate = new(1, 1);
    private bool initialized;

    private async Task Initialize()
    {
        if (initialized) return;
        await db.CreateTableAsync<CacheEntry>();
        // Retire unencrypted dashboard snapshots from earlier clients.
        await db.ExecuteAsync("DELETE FROM CacheEntry WHERE Key NOT LIKE 'v6:%'");
        initialized = true;
    }

    public async Task SaveAsync(string key, string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        await gate.WaitAsync();
        try
        {
            await Initialize();
            var material = await SecureStorage.Default.GetAsync(Secret);
            if (material == null)
            {
                material = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
                await SecureStorage.Default.SetAsync(Secret, material);
            }
            using var aes = new AesGcm(Convert.FromBase64String(material), 16);
            var clear = Encoding.UTF8.GetBytes(json);
            var data = new byte[28 + clear.Length];
            RandomNumberGenerator.Fill(data.AsSpan(0, 12));
            aes.Encrypt(data.AsSpan(0, 12), clear, data.AsSpan(28), data.AsSpan(12, 16), Encoding.UTF8.GetBytes(key));
            await db.InsertOrReplaceAsync(new CacheEntry { Key = "v6:" + key,
                Json = Convert.ToBase64String(data), UpdatedAt = DateTimeOffset.UtcNow });
        }
        finally { gate.Release(); }
    }

    public async Task<string?> ReadAsync(string key)
    {
        await gate.WaitAsync();
        try
        {
            await Initialize();
            var entry = await db.FindAsync<CacheEntry>("v6:" + key);
            var material = await SecureStorage.Default.GetAsync(Secret);
            if (entry == null || material == null) return null;
            var data = Convert.FromBase64String(entry.Json);
            if (data.Length < 28) return null;
            using var aes = new AesGcm(Convert.FromBase64String(material), 16);
            var clear = new byte[data.Length - 28];
            aes.Decrypt(data.AsSpan(0, 12), data.AsSpan(28), data.AsSpan(12, 16), clear, Encoding.UTF8.GetBytes(key));
            return Encoding.UTF8.GetString(clear);
        }
        finally { gate.Release(); }
    }

    public async Task RemoveAsync(string key)
    {
        await gate.WaitAsync();
        try { await Initialize(); await db.DeleteAsync<CacheEntry>("v6:" + key); }
        finally { gate.Release(); }
    }

    public async Task ClearAsync()
    {
        await gate.WaitAsync();
        try
        {
            SecureStorage.Default.Remove(Secret);
            await Initialize();
            await db.DeleteAllAsync<CacheEntry>();
        }
        finally { gate.Release(); }
    }

    public class CacheEntry
    {
        [PrimaryKey] public string Key { get; set; } = "";
        public string Json { get; set; } = "";
        public DateTimeOffset UpdatedAt { get; set; }
    }
}