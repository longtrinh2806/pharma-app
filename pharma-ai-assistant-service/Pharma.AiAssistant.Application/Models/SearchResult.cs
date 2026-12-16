namespace Pharma.AiAssistant.Application.Models;

public sealed record SearchResult(string ChunkText, string DrugName, string FileName, float Score, string DocumentId);