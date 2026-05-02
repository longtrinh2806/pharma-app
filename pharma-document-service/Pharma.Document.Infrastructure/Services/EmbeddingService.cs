using Pharma.Document.Application.Services;

namespace Pharma.Document.Infrastructure.Services;

public class EmbeddingService : IEmbeddingService
{
    public Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
