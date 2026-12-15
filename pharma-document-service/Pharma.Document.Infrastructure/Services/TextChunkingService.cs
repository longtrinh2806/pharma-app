#pragma warning disable SKEXP0050
using Microsoft.SemanticKernel.Text;
using Pharma.Document.Application.Services;

namespace Pharma.Document.Infrastructure.Services;

public class TextChunkingService : ITextChunkingService
{
    public IEnumerable<string> Chunk(string text, int maxTokens = 512, int overlapTokens = 50)
    {
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries).ToList();

        return TextChunker.SplitPlainTextParagraphs(lines, maxTokens, overlapTokens);
    }
}
