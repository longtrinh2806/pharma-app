using Pharma.AiAssistant.Application.Models;

namespace Pharma.AiAssistant.Application.Services;

public interface IVectorSearchService
{
    Task<IReadOnlyList<string>> ListCollectionsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SearchResult>> SearchAsync(float[] vector, string? collection, int topK, CancellationToken cancellationToken = default);
}