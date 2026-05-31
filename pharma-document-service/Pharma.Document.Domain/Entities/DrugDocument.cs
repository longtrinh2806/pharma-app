using Pharma.SharedKernel.Domain;

namespace Pharma.Document.Domain.Entities;

public class DrugDocument : AuditableEntity
{
    public Guid DocumentId { get; set; }

    public Guid? DrugClassId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string DrugName { get; set; } = string.Empty;

    public DocumentStatus Status { get; set; }

    public string? StorageKey { get; set; }

    public int? ChunkCount { get; set; }

    public DrugClass? DrugClass { get; set; }
}