namespace Pharma.Document.Application.Services;

public interface IPdfTextExtractor
{
    string ExtractText(Stream pdfStream);
}
