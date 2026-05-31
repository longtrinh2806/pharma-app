using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma.Document.Application.Features.Documents.Queries;
using Pharma.SharedKernel.Presentation.Extensions;

namespace Pharma.Document.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DocumentClassController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> GetDrugClassesAsync(CancellationToken cancellationToken)
    {
        var query = new GetDrugClasses.Query();

        var result = await mediator.Send(query, cancellationToken);

        return result.ToResult();
    }
}