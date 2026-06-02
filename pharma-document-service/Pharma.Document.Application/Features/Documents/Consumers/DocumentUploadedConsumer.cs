using MassTransit;
using Microsoft.Extensions.Logging;
using Pharma.Document.Application.Features.Documents.Messages;

namespace Pharma.Document.Application.Features.Documents.Consumers;

public class DocumentUploadedConsumer(
    ILogger<DocumentUploadedConsumer> logger
) : IConsumer<DocumentUploadedMessage>
{
    public Task Consume(ConsumeContext<DocumentUploadedMessage> context)
    {
        var message = context.Message;

        logger.LogInformation(
            "Received DocumentUploadedMessage for DocumentId={DocumentId}, FileName={FileName}",
            message.DocumentId,
            message.FileName
        );

        throw new NotImplementedException("PDF extraction, chunking and embedding not yet implemented.");
    }
}
