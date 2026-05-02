using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Pharma.Document.API.Controllers;

[ApiController]
[Route("[controller]")]
[Authorize]
public class DocumentsController(IMediator mediator) : ControllerBase
{
    // TODO: POST /documents/upload
    // TODO: GET  /documents
}
