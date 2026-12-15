namespace Pharma.AiAssistant.Application.Services;

public interface ILlmAdapterResolver
{
    ILlmAdapter Resolve(string provider);
}