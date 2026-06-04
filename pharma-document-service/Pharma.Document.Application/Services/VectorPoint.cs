namespace Pharma.Document.Application.Services;

public record VectorPoint(Guid Id, float[] Vector, Dictionary<string, object> Payload);