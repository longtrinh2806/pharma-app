using FluentValidation;
using MassTransit;
using MediatR;
using Pharma.Document.Application.Features.Documents.Messages;
using Pharma.Document.Application.Services;
using Pharma.Document.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.Document.Application.Features.Documents.Commands;

public static class UploadDrugDocument
{
    public record Command(
        string? DrugName,
        Guid? DrugClassId,
        string FileName,
        Stream FileStream
    ) : IRequest<OperationResult<string>>;

    public class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.FileName)
                .NotEmpty()
                .Must(f => Path.GetExtension(f).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
                .WithMessage("Only PDF files are supported.");
            RuleFor(x => x.FileStream).NotNull();
        }
    }

    internal sealed class Handler(
        IPublishEndpoint publishEndpoint,
        IFileStorageService fileStorageService,
        IGenericRepository<DrugDocument> documentRepository
    ) : IRequestHandler<Command, OperationResult<string>>
    {
        public async Task<OperationResult<string>> Handle(Command request, CancellationToken cancellationToken)
        {
            var existingDocument = await documentRepository.AnyAsync(
                document => document.FileName.ToLower() == request.FileName.ToLower() &&
                            document.DrugClassId == request.DrugClassId,
                cancellationToken
            );

            if (existingDocument)
            {
                return OperationResult.BadRequest("A document with the same name already exists for this drug class.");
            }

            var documentId = Guid.CreateVersion7();

            // Prefixed with the document id so equal file names in other drug classes don't overwrite each other.
            var storageKey = await fileStorageService.UploadAsync(
                $"{documentId}/{request.FileName}",
                request.FileStream,
                cancellationToken
            );

            var drugDocument = new DrugDocument
            {
                DocumentId = documentId,
                DrugClassId = request.DrugClassId,
                FileName = request.FileName,
                DrugName = request.DrugName,
                Status = DocumentStatus.Pending,
                StorageKey = storageKey
            };

            await documentRepository.AddAsync(drugDocument, cancellationToken);

            await publishEndpoint.Publish(
                new DocumentUploadedMessage(drugDocument.DocumentId, storageKey, request.FileName),
                cancellationToken
            );

            return OperationResult.Ok(drugDocument.DocumentId.ToString());
        }
    }
}