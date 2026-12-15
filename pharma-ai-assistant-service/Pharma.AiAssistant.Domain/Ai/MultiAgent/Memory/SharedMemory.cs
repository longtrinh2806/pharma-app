namespace Pharma.AiAssistant.Domain.Ai.MultiAgent.Memory;

/// <summary>
/// Namespaced key/value hand-off between independently-run agents within a single
/// multi-agent workflow. Lives only for the duration of one request — there is no
/// persistence, matching the "in-memory, single request" scope chosen for Phase 5.
///
/// The convention driving <see cref="MultiAgent.Tasks.TaskQueue"/> integration is one
/// namespace per task id (e.g. write under <c>"A"</c> when task A completes), so a
/// dependent task can pull exactly the entries of the tasks it depends on via
/// <see cref="GetSummaryAsync"/> instead of an agent's full conversation history.
/// </summary>
public class SharedMemory
{
    private readonly Dictionary<string, Dictionary<string, string>> _store = new();
    private readonly Lock _lock = new();

    /// <summary>Writes <paramref name="value"/> under <paramref name="key"/> in <paramref name="namespace"/>, overwriting any existing value.</summary>
    public Task WriteAsync(string @namespace, string key, string value)
    {
        lock (_lock)
        {
            if (!_store.TryGetValue(@namespace, out var entries))
            {
                entries = new Dictionary<string, string>();
                _store[@namespace] = entries;
            }

            entries[key] = value;
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Returns a human-readable summary of every entry, one line per key, formatted as
    /// <c>"{namespace}/{key}: {value}"</c>.
    /// </summary>
    /// <param name="namespaces">
    /// When provided, restricts the summary to entries written under one of these
    /// namespaces (e.g. a task's <c>DependsOn</c> ids). When null, every namespace is included.
    /// </param>
    public Task<string> GetSummaryAsync(IEnumerable<string>? namespaces = null)
    {
        lock (_lock)
        {
            var selectedNamespaces = namespaces is null
                ? _store.Keys
                : _store.Keys.Where(new HashSet<string>(namespaces).Contains);

            var lines = new List<string>();
            foreach (var ns in selectedNamespaces)
            {
                foreach (var (key, value) in _store[ns])
                {
                    lines.Add($"{ns}/{key}: {value}");
                }
            }

            return Task.FromResult(string.Join(Environment.NewLine, lines));
        }
    }
}
