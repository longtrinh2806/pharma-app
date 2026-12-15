using Microsoft.Extensions.DependencyInjection;
using Pharma.AiAssistant.Application.Services;

namespace Pharma.AiAssistant.Infrastructure.Services;

public sealed class LlmAdapterResolver(IServiceProvider serviceProvider) : ILlmAdapterResolver
{
    public ILlmAdapter Resolve(string provider) =>
        serviceProvider.GetRequiredKeyedService<ILlmAdapter>(provider);
}
