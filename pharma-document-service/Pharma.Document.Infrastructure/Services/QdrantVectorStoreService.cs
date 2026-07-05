using Pharma.Document.Application.Services;
using Pharma.Document.Infrastructure.Configurations;
using Qdrant.Client;
using Qdrant.Client.Grpc;

namespace Pharma.Document.Infrastructure.Services;

public class QdrantVectorStoreService(
    QdrantClient qdrantClient,
    EmbeddingOptions embeddingOptions
) : IVectorStoreService
{
    public async Task EnsureCollectionExistsAsync(string collectionName, CancellationToken cancellationToken = default)
    {
        var exists = await qdrantClient.CollectionExistsAsync(collectionName, cancellationToken);
        if (!exists)
        {
            await qdrantClient.CreateCollectionAsync(
                collectionName,
                new VectorParams { Size = (ulong)embeddingOptions.VectorSize, Distance = Distance.Cosine },
                cancellationToken: cancellationToken
            );
        }
    }

    public async Task UpsertBatchAsync(string collectionName, IEnumerable<VectorPoint> points, CancellationToken cancellationToken = default)
    {
        var qdrantPoints = points.Select(p =>
        {
            var point = new PointStruct
            {
                Id = new PointId { Uuid = p.Id.ToString() },
                Vectors = p.Vector,
            };
            foreach (var (key, value) in p.Payload)
            {
                point.Payload[key] = ToValue(value);
            }

            return point;
        }).ToList();

        await qdrantClient.UpsertAsync(collectionName, qdrantPoints, cancellationToken: cancellationToken);
    }

    #region Private methods

    private static Value ToValue(object obj) => obj switch
    {
        string s => new Value { StringValue = s },
        int i => new Value { IntegerValue = i },
        long l => new Value { IntegerValue = l },
        float f => new Value { DoubleValue = f },
        double d => new Value { DoubleValue = d },
        bool b => new Value { BoolValue = b },
        _ => new Value { StringValue = obj.ToString() ?? string.Empty }
    };

    #endregion   
}
