namespace Pharma.Document.Application.Services;

public interface ITextChunkingService
{
    IEnumerable<string> Chunk(string text, int maxTokens = 512, int overlapTokens = 100);
}
