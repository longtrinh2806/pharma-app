namespace Pharma.Document.Application.Services;

public interface IVectorStoreService
{
    Task EnsureCollectionExistsAsync(string collectionName, int vectorSize, CancellationToken cancellationToken = default);

    Task UpsertBatchAsync(string collectionName, IEnumerable<VectorPoint> points, CancellationToken cancellationToken = default);
}
