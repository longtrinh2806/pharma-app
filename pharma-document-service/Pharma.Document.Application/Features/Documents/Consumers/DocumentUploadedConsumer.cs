using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Pharma.Document.Application.Features.Documents.Messages;
using Pharma.Document.Application.Helpers;
using Pharma.Document.Application.Services;
using Pharma.Document.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;
using System.Text.RegularExpressions;

namespace Pharma.Document.Application.Features.Documents.Consumers;

public partial class DocumentUploadedConsumer(
    IPdfTextExtractor pdfTextExtractor,
    IEmbeddingService embeddingService,
    IVectorStoreService vectorStoreService,
    IFileStorageService fileStorageService,
    ILogger<DocumentUploadedConsumer> logger,
    ITextChunkingService textChunkingService,
    IGenericRepository<DrugDocument> documentRepository
) : IConsumer<DocumentUploadedMessage>
{
    private const int EmbeddingVectorSize = 1536;

    public async Task Consume(ConsumeContext<DocumentUploadedMessage> context)
    {
        var message = context.Message;
        var cancellationToken = context.CancellationToken;

        logger.LogInformation(
            "Received DocumentUploadedMessage for DocumentId={DocumentId}, FileName={FileName}",
            message.DocumentId,
            message.FileName
        );

        var document = await FetchDocumentAsync(message.DocumentId, cancellationToken);
        if (document is null)
        {
            logger.LogWarning("DocumentId={DocumentId} not found in DB — message is stale, skipping.", message.DocumentId);
            return;
        }

        document.Status = DocumentStatus.Processing;
        await documentRepository.UpdateAsync(document, cancellationToken);

        var rawText = await TryExtractTextAsync(message.DocumentId, message.StorageKey, cancellationToken);
        if (rawText is null)
        {
            document.Status = DocumentStatus.Failed;
            await documentRepository.UpdateAsync(document, cancellationToken);
            return;
        }

        var chunks = textChunkingService.Chunk(rawText).ToList();
        var collectionName = BuildCollectionName(document.DrugClass?.Name ?? "unknown");

        await IndexChunksAsync(chunks, collectionName, message, document, cancellationToken);

        document.Status = DocumentStatus.Completed;
        document.ChunkCount = chunks.Count;
        await documentRepository.UpdateAsync(document, cancellationToken);

        logger.LogInformation(
            "DocumentId={DocumentId} processing completed. ChunkCount={ChunkCount}, Collection={CollectionName}",
            message.DocumentId,
            chunks.Count,
            collectionName
        );
    }

    #region Private Methods

    private async Task<DrugDocument?> FetchDocumentAsync(Guid documentId, CancellationToken ct)
    {
        return (await documentRepository.FindAsync(
            predicate: d => d.DocumentId == documentId,
            include: q => q.Include(d => d.DrugClass),
            cancellationToken: ct
        )).FirstOrDefault();
    }

    private async Task<string?> TryExtractTextAsync(Guid documentId, string storageKey, CancellationToken ct)
    {
        await using var pdfStream = await fileStorageService.DownloadAsync(storageKey, ct);
        try
        {
            return pdfTextExtractor.ExtractText(pdfStream);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "PDF extraction failed for DocumentId={DocumentId} — marking as Failed.", documentId);
            return null; // caller handles status update — do not rethrow, corrupt PDF won't recover on retry
        }
    }

    private async Task IndexChunksAsync(
        List<string> chunks,
        string collectionName,
        DocumentUploadedMessage message,
        DrugDocument document,
        CancellationToken cancellationToken)
    {
        await vectorStoreService.EnsureCollectionExistsAsync(collectionName, EmbeddingVectorSize, cancellationToken);

        for (var i = 0; i < chunks.Count; i++)
        {
            var vector = await embeddingService.GenerateEmbeddingAsync(chunks[i], cancellationToken);
            var pointId = DeterministicGuid.Create(message.DocumentId, i.ToString());

            await vectorStoreService.UpsertAsync(
                collectionName,
                pointId,
                vector,
                new Dictionary<string, object>
                {
                    ["documentId"]  = message.DocumentId.ToString(),
                    ["chunkIndex"]  = i,
                    ["chunkText"]   = chunks[i],
                    ["fileName"]    = message.FileName,
                    ["drugName"]    = document.DrugName ?? string.Empty,
                    ["drugClassId"] = document.DrugClassId?.ToString() ?? string.Empty,
                },
                cancellationToken
            );
        }
    }

    private static string BuildCollectionName(string drugClassName)
    {
        var slug = NonAlphanumericRegex().Replace(drugClassName.ToLowerInvariant(), "-").Trim('-');
        return $"drug-class-{slug}";
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphanumericRegex();

    #endregion
}
