namespace StackMedicAI.Infrastructure.RAG;

public static class DocumentChunker
{
    public static IEnumerable<string> Split(string text, int size = 1200)
    {
        if (text is null) throw new ArgumentNullException(nameof(text));
        if (size < 1) throw new ArgumentOutOfRangeException(nameof(size));
        for (var index = 0; index < text.Length; index += size)
        {
            var chunk = text.Substring(index, Math.Min(size, text.Length - index)).Trim();
            if (chunk.Length > 0) yield return chunk;
        }
    }
}