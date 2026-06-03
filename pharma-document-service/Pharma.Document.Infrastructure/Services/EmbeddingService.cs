using OpenAI.Embeddings;
using Pharma.Document.Application.Services;

namespace Pharma.Document.Infrastructure.Services;

public class EmbeddingService(EmbeddingClient embeddingClient) : IEmbeddingService
{
    public async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken)
    {
        var result = await embeddingClient.GenerateEmbeddingAsync(text, cancellationToken: cancellationToken);

        return result.Value.ToFloats().ToArray();
    }
}
