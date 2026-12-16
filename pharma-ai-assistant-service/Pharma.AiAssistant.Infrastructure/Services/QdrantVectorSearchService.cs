using Grpc.Core;
using Microsoft.Extensions.Logging;
using Pharma.AiAssistant.Application.Models;
using Pharma.AiAssistant.Application.Services;
using Pharma.AiAssistant.Infrastructure.Configurations;
using Qdrant.Client;

namespace Pharma.AiAssistant.Infrastructure.Services;

public class QdrantVectorSearchService(
    QdrantClient qdrantClient,
    VectorSearchOptions vectorSearchOptions,
    ILogger<QdrantVectorSearchService> logger
) : IVectorSearchService
{
    public async Task<IReadOnlyList<string>> ListCollectionsAsync(CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Listing collections");

        return await qdrantClient.ListCollectionsAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SearchResult>> SearchAsync(float[] vector, string? collection, int topK, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Searching in collection: {Collection} with topK: {TopK}", collection, topK);

        var collections = !string.IsNullOrWhiteSpace(collection)
            ? [$"drug-class-{collection}"]
            : await ListCollectionsAsync(cancellationToken);

        var results = new List<SearchResult>();

        foreach (var col in collections)
        {
            try
            {
                var scoredPoints = await qdrantClient.SearchAsync(
                    collectionName: col,
                    vector: vector,
                    limit: (ulong)topK,
                    scoreThreshold: vectorSearchOptions.RagRelevantThreshold,
                    cancellationToken: cancellationToken
                );

                results.AddRange(scoredPoints.Select(h => new SearchResult(
                    ChunkText: h.Payload["chunkText"].StringValue,
                    DrugName: h.Payload["drugName"].StringValue,
                    FileName: h.Payload["fileName"].StringValue,
                    Score: h.Score,
                    DocumentId: h.Payload["documentId"].StringValue))
                );
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
            {
                logger.LogWarning("Collection {Collection} not found, skipping.", col);
            }
        }

        return results.OrderByDescending(r => r.Score).Take(topK).ToList();
    }
}