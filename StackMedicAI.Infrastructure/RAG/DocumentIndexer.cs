using System.Text.Json;
using StackMedicAI.Application.Interfaces.Services;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Infrastructure.Persistence;

namespace StackMedicAI.Infrastructure.RAG;

public sealed record StoredVector(string Model, float[] Values)
{
    public static bool Valid(float[]? values) =>
        values is { Length: > 0 } && values.All(float.IsFinite) && values.Any(v => v != 0);

    public static double Score(string json, string model, float[] query)
    {
        if (!json.StartsWith('{') || string.IsNullOrWhiteSpace(model)) return -1;
        try
        {
            var stored = JsonSerializer.Deserialize<StoredVector>(json);
            return stored?.Model == model && Valid(stored.Values)
                ? VectorSearchService.Cosine(query, stored.Values) : -1;
        }
        catch (JsonException) { return -1; }
    }
}

public class DocumentIndexer(AppDbContext db, IEmbeddingService embeddings)
{
    public async Task IndexAsync(KnowledgeDocument doc, CancellationToken ct = default)
    {
        if (!doc.Approved) throw new InvalidOperationException("Approval required");
        var model = embeddings.Model;
        if (string.IsNullOrWhiteSpace(model)) throw new InvalidOperationException("Embedding model required.");
        var chunks = new List<KnowledgeChunk>();
        int? length = null;
        foreach (var text in DocumentChunker.Split(doc.Content).Distinct(StringComparer.Ordinal))
        {
            ct.ThrowIfCancellationRequested();
            var vector = await embeddings.EmbedAsync(text, ct);
            length ??= vector.Length;
            if (model != embeddings.Model || !StoredVector.Valid(vector) || vector.Length != length)
                throw new InvalidOperationException("Inconsistent embedding.");
            chunks.Add(new KnowledgeChunk { DocumentId = doc.Id, Content = text,
                EmbeddingJson = JsonSerializer.Serialize(new StoredVector(model, vector)) });
        }
        if (chunks.Count == 0) throw new InvalidOperationException("Empty document.");
        ct.ThrowIfCancellationRequested();
        db.KnowledgeChunks.RemoveRange(db.KnowledgeChunks.Where(x => x.DocumentId == doc.Id));
        db.KnowledgeChunks.AddRange(chunks);
        await db.SaveChangesAsync(ct);
    }
}