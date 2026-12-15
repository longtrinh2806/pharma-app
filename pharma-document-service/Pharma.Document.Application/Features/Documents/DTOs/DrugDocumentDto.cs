namespace Pharma.Document.Application.Features.Documents.DTOs;

public class DrugDocumentDto
{
    public Guid DocumentId { get; set; }

    public Guid? DrugClassId { get; set; }

    public string? DrugClassName { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string? DrugName { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}