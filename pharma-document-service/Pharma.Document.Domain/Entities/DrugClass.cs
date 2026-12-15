using Pharma.SharedKernel.Domain;

namespace Pharma.Document.Domain.Entities;

public class DrugClass : AuditableEntity
{
    public Guid DrugClassId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public ICollection<DrugDocument> Documents { get; set; } = [];
}