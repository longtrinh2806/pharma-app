using OpenAI.Embeddings;
using Pharma.SharedKernel.Application.Interfaces;

namespace Pharma.SharedKernel.Infrastructure.Services;

public class EmbeddingService(EmbeddingClient embeddingClient) : IEmbeddingService
{
    public async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken)
    {
        var result = await embeddingClient.GenerateEmbeddingAsync(text, cancellationToken: cancellationToken);

        return result.Value.ToFloats().ToArray();
    }

    public async Task<IReadOnlyList<float[]>> GenerateEmbeddingsAsync(IEnumerable<string> texts, CancellationToken cancellationToken = default)
    {
        var result = await embeddingClient.GenerateEmbeddingsAsync(texts.ToList(), cancellationToken: cancellationToken);

        return result.Value.Select(e => e.ToFloats().ToArray()).ToList();
    }
}