using MediatR;
using Microsoft.EntityFrameworkCore;
using Pharma.Document.Application.Features.Documents.DTOs;
using Pharma.Document.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.Document.Application.Features.Documents.Queries;

public static class GetDrugDocuments
{
    public record Query(string? DrugName, Guid? DrugClassId)
        : IRequest<OperationResult<Dictionary<string, List<DrugDocumentDto>>>>;

    internal sealed class Handler(
        IReadOnlyRepository<DrugDocument> documentRepository
    ) : IRequestHandler<Query, OperationResult<Dictionary<string, List<DrugDocumentDto>>>>
    {
        public async Task<OperationResult<Dictionary<string, List<DrugDocumentDto>>>> Handle(Query request,
            CancellationToken cancellationToken)
        {
            var documents = await documentRepository.GetQueryable(
                predicate: doc =>
                    (request.DrugName == null || (doc.DrugName != null &&
                                                  doc.DrugName.ToLower().Contains(request.DrugName.ToLower()))) &&
                    (request.DrugClassId == null || doc.DrugClassId == request.DrugClassId))
                    .GroupBy(d => d.DrugClass != null ? d.DrugClass.Name : "Uncategorized")
                    .ToDictionaryAsync(g => g.Key, g => g.Select(doc => new DrugDocumentDto
                    {
                        DocumentId = doc.DocumentId,
                        DrugClassId = doc.DrugClassId,
                        DrugClassName = doc.DrugClass?.Name,
                        FileName = doc.FileName,
                        DrugName = doc.DrugName,
                        Status = doc.Status.ToString(),
                        CreatedAt = doc.CreatedAt
                    }).ToList(), cancellationToken);

            return OperationResult.Ok(documents);
        }
    }
}