using Pharma.SharedKernel.Domain;

namespace Pharma.Document.Domain.Entities;

public enum DocumentStatus
{
    Pending,
    Processing,
    Completed,
    Failed
}

public class DocumentRecord : AuditableEntity
{
    public Ulid DocumentId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string DrugName { get; set; } = string.Empty;

    public int? DrugClassId { get; set; }
    public DrugClass? DrugClass { get; set; }

    public DocumentStatus Status { get; set; }

    public string? StorageKey { get; set; }

    public int? ChunkCount { get; set; }
}
