using MediatR;
using Pharma.Document.Application.Features.Documents.DTOs;
using Pharma.Document.Domain.Entities;
using Pharma.SharedKernel.Application.Interfaces;
using Pharma.SharedKernel.Application.OperationResult;

namespace Pharma.Document.Application.Features.Documents.Queries;

public static class GetDrugClasses
{
    public record Query : IRequest<OperationResult<List<DrugClassDto>>>;

    public class Handler(
        IReadOnlyRepository<DrugClass> drugClassRepository
    ) : IRequestHandler<Query, OperationResult<List<DrugClassDto>>>
    {
        public async Task<OperationResult<List<DrugClassDto>>> Handle(Query request, CancellationToken cancellationToken)
        {
            var drugClasses = await drugClassRepository.FindAsync(
                predicate: drugClass => true,
                include: null,
                orderBy: q => q.OrderBy(dc => dc.Name),
                selector: drugClass => new DrugClassDto
                {
                    DrugClassId = drugClass.DrugClassId,
                    Name = drugClass.Name,
                    Description = drugClass.Description ?? string.Empty
                },
                cancellationToken: cancellationToken);

            return OperationResult.Ok(drugClasses);
        }
    }
}