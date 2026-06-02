using MassTransit;

namespace Pharma.Document.Application.Features.Documents.Messages;

[MessageUrn("DocumentUploadedMessage")]
public record DocumentUploadedMessage(
    Guid DocumentId,
    string StorageKey,
    string FileName
);