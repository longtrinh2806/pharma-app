using Pharma.Document.Application.Services;

namespace Pharma.Document.Infrastructure.Services;

public class QdrantVectorStoreService : IVectorStoreService
{
    public Task EnsureCollectionExistsAsync(string collectionName, int vectorSize, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task UpsertAsync(string collectionName, Guid pointId, float[] vector, Dictionary<string, object> payload, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
