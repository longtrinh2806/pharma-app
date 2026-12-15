namespace Pharma.Document.Application.Features.Documents.DTOs;

public class DrugClassDto
{
    public Guid DrugClassId { get; set; }

    public required string Name { get; set; }

    public required string Description { get; set; }
}