using Pharma.Document.Application.Services;
using Qdrant.Client;
using Qdrant.Client.Grpc;

namespace Pharma.Document.Infrastructure.Services;

public class QdrantVectorStoreService(QdrantClient qdrantClient) : IVectorStoreService
{
    public async Task EnsureCollectionExistsAsync(string collectionName, int vectorSize, CancellationToken cancellationToken = default)
    {
        var exists = await qdrantClient.CollectionExistsAsync(collectionName, cancellationToken);
        if (!exists)
        {
            await qdrantClient.CreateCollectionAsync(
                collectionName,
                new VectorParams { Size = (ulong)vectorSize, Distance = Distance.Cosine },
                cancellationToken: cancellationToken
            );
        }
    }

    public async Task UpsertAsync(string collectionName, Guid pointId, float[] vector, Dictionary<string, object> payload, CancellationToken cancellationToken = default)
    {
        var point = new PointStruct
        {
            Id = new PointId { Uuid = pointId.ToString() },
            Vectors = vector,
        };

        foreach (var (key, value) in payload)
        {
            point.Payload[key] = ToValue(value);
        }

        await qdrantClient.UpsertAsync(collectionName, [point], cancellationToken: cancellationToken);
    }

    private static Value ToValue(object obj) => obj switch
    {
        string s  => new Value { StringValue = s },
        int i     => new Value { IntegerValue = i },
        long l    => new Value { IntegerValue = l },
        float f   => new Value { DoubleValue = f },
        double d  => new Value { DoubleValue = d },
        bool b    => new Value { BoolValue = b },
        _         => new Value { StringValue = obj.ToString() ?? string.Empty }
    };
}
