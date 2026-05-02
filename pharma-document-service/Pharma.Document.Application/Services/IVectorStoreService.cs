namespace Pharma.Document.Application.Services;

public interface IVectorStoreService
{
    Task EnsureCollectionExistsAsync(string collectionName, int vectorSize, CancellationToken cancellationToken = default);
    Task UpsertAsync(string collectionName, Guid pointId, float[] vector, Dictionary<string, object> payload, CancellationToken cancellationToken = default);
}
