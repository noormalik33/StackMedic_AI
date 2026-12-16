using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using StackMedicAI.Application.Interfaces.Services;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Infrastructure.Persistence;

namespace StackMedicAI.Infrastructure.RAG;

public class RagService(AppDbContext db, IEmbeddingService embeddings) : IRagService
{
    public static bool SafeSource(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == "https" &&
        uri.UserInfo.Length == 0 && uri.Query.Length == 0 && !uri.IsLoopback;

    public static double TextScore(string query, string title)
    {
        var words = Regex.Matches(query.ToLowerInvariant(), "[a-z0-9]{3,}")
            .Select(m => m.Value).Except(["http", "response", "failure", "failures", "the", "and"]).ToHashSet();
        var terms = Regex.Matches(title.ToLowerInvariant(), "[a-z0-9]{3,}").Select(m => m.Value).ToArray();
        if (terms.Any(t => t.All(char.IsDigit) && words.Contains(t))) return 2;
        return terms.Any(words.Contains) ? 1.1 : 0;
    }

    public async Task<IReadOnlyList<KnowledgeDocument>> SearchAsync(string query, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(query) || query.Length > 256) return [];
        var docs = db.KnowledgeDocuments.AsNoTracking().Where(d => d.Approved);
        var chunks = from c in db.KnowledgeChunks.AsNoTracking()
                     join d in docs on c.DocumentId equals d.Id
                     where c.EmbeddingJson.StartsWith("{")
                     select new { d.Id, d.Title, d.SourceUrl, c.Content, c.EmbeddingJson };
        var best = new Dictionary<Guid, (KnowledgeDocument Doc, double Score)>();
        void Offer(Guid id, string title, string url, string content, double score)
        {
            if (score < 0.65 || !double.IsFinite(score) || !SafeSource(url) || string.IsNullOrWhiteSpace(content)) return;
            if (best.TryGetValue(id, out var old) && old.Score >= score) return;
            best[id] = (new KnowledgeDocument { Id = id, Title = title, SourceUrl = url,
                Approved = true, Content = content[..Math.Min(content.Length, 1200)] }, score);
        }

        // Exact status and topic matches work for approved, unindexed and legacy documents.
        await foreach (var d in docs.Select(d => new { d.Id, d.Title, d.SourceUrl, Text = d.Content.Substring(0, 1200) })
            .AsAsyncEnumerable().WithCancellation(ct))
            Offer(d.Id, d.Title, d.SourceUrl, d.Text, TextScore(query, d.Title));

        var model = embeddings.Model;
        if (best.Count < 3 && model.Length > 0 && await chunks.AnyAsync(ct))
        {
            float[] vector;
            try { vector = await embeddings.EmbedAsync(query, ct); }
            catch (Exception) when (!ct.IsCancellationRequested) { vector = []; }
            ct.ThrowIfCancellationRequested();
            if (StoredVector.Valid(vector) && model == embeddings.Model)
            {
                await foreach (var c in chunks.AsAsyncEnumerable().WithCancellation(ct))
                    Offer(c.Id, c.Title, c.SourceUrl, c.Content, StoredVector.Score(c.EmbeddingJson, model, vector));
            }
        }
        return best.Values.OrderByDescending(x => x.Score).ThenBy(x => x.Doc.Title)
            .Select(x => x.Doc).DistinctBy(x => x.SourceUrl, StringComparer.Ordinal)
            .DistinctBy(x => x.Content.Trim(), StringComparer.OrdinalIgnoreCase).Take(3).ToList();
    }
}