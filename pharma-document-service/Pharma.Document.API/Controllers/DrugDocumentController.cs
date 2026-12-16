using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharma.Document.Application.Features.Documents.Commands;
using Pharma.Document.Application.Features.Documents.Queries;
using Pharma.SharedKernel.Presentation.Extensions;

namespace Pharma.Document.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DrugDocumentController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> GetDrugDocumentsAsync(
        [FromQuery] string? drugName,
        [FromQuery] Guid? drugClassId,
        CancellationToken cancellationToken)
    {
        var query = new GetDrugDocuments.Query(drugName, drugClassId);

        var result = await mediator.Send(query, cancellationToken);

        return result.ToResult();
    }

    [HttpGet("{documentId:guid}/file")]
    public async Task<IResult> GetDrugDocumentFileAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetDrugDocumentFile.Query(documentId), cancellationToken);

        return result.IsSuccess ? Results.File(result.Value!, "application/pdf") : result.ToResult();
    }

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