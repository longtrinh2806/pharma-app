using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma.Document.Application.Features.Documents.Commands;
using Pharma.SharedKernel.Presentation.Extensions;

namespace Pharma.Document.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DrugDocumentController(IMediator mediator) : ControllerBase
{
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<IResult> UploadDrugDocumentAsync(
        [FromForm] string? drugName,
        [FromForm] Guid? drugClassId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var command = new UploadDrugDocument.Command(
            drugName,
            drugClassId,
            file.FileName,
            file.OpenReadStream()
        );

        var result = await mediator.Send(command, cancellationToken);

        return result.ToResult();
    }
}