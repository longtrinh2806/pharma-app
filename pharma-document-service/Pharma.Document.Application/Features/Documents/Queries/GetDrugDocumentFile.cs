using MediatR;
using Microsoft.EntityFrameworkCore;
using Pharma.Document.Application.Services;
using Pharma.Document.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.Document.Application.Features.Documents.Queries;

public static class GetDrugDocumentFile
{
    public record Query(Guid DocumentId) : IRequest<OperationResult<Stream>>;

    internal sealed class Handler(
        IFileStorageService fileStorageService,
        IReadOnlyRepository<DrugDocument> documentRepository
    ) : IRequestHandler<Query, OperationResult<Stream>>
    {
        public async Task<OperationResult<Stream>> Handle(Query request, CancellationToken cancellationToken)
        {
            var storageKey = await documentRepository
                .GetQueryable(predicate: doc => doc.DocumentId == request.DocumentId)
                .Select(doc => doc.StorageKey)
                .FirstOrDefaultAsync(cancellationToken);

            if (storageKey is null)
            {
                return OperationResult.NotFound("Document not found.");
            }

            return OperationResult.Ok(await fileStorageService.DownloadAsync(storageKey, cancellationToken));
        }
    }
}