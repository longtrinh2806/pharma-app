namespace Pharma.Document.Infrastructure.Configurations;

public record MinioConfig(
    string Endpoint,
    string AccessKey,
    string SecretKey,
    string DocumentsBucket
);
