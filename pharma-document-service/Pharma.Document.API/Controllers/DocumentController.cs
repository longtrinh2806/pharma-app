using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma.Document.Application.Features.Documents.Commands;
using Pharma.SharedKernel.Presentation.Extensions;

namespace Pharma.Document.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DocumentController(IMediator mediator) : ControllerBase
{
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<IResult> UploadAsync(
        [FromForm] string drugName,
        [FromForm] Guid? drugClassId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var command = new UploadDocument.Command(
            drugName,
            drugClassId,
            file.FileName,
            file.OpenReadStream()
        );

        var result = await mediator.Send(command, cancellationToken);

        return result.ToResult();
    }
}