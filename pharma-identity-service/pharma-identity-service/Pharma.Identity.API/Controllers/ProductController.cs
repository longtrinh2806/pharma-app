using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Pharma.Identity.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductController(IMediator mediator) : ControllerBase
{
   
}