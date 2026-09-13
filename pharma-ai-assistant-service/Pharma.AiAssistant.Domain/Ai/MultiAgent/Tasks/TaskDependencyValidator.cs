namespace Pharma.AiAssistant.Domain.Ai.MultiAgent.Tasks;

/// <summary>
/// Validates a task graph for unknown dependency references, self-dependencies,
/// and dependency cycles before it is admitted into a <see cref="TaskQueue"/>.
/// </summary>
public static class TaskDependencyValidator
{
    /// <summary>
    /// Returns a list of human-readable error messages, empty when the graph is valid.
    /// </summary>
    public static IReadOnlyList<string> Validate(IReadOnlyCollection<AgentTask> tasks)
    {
        var errors = new List<string>();
        var taskById = tasks.ToDictionary(t => t.AgentTaskId);

        // Pass 1: unknown references and self-dependencies.
        foreach (var task in tasks)
        {
            foreach (var dependencyId in task.DependsOn)
            {
                if (dependencyId == task.AgentTaskId)
                {
                    errors.Add($"Task \"{task.Title}\" ({task.AgentTaskId}) depends on itself.");
                    continue;
                }

                if (!taskById.ContainsKey(dependencyId))
                {
                    errors.Add(
                        $"Task \"{task.Title}\" ({task.AgentTaskId}) references unknown dependency \"{dependencyId}\".");
                }
            }
        }

        // Pass 2: cycle detection via DFS colouring (0 = white, 1 = grey, 2 = black).
        var colour = taskById.Keys.ToDictionary(id => id, _ => 0);

        foreach (var id in taskById.Keys.Where(id => colour[id] == 0))
        {
            Visit(id, []);
        }

        return errors;

        void Visit(string id, List<string> path)
        {
            switch (colour[id])
            {
                case 2:
                    return; // already fully explored
                case 1:
                {
                    // Found a back-edge — cycle.
                    var cycleStart = path.IndexOf(id);
                    var cycle = path.Skip(cycleStart).Append(id);
                    errors.Add($"Cyclic dependency detected: {string.Join(" -> ", cycle)}");
                    return;
                }
            }

            colour[id] = 1;
            if (taskById.TryGetValue(id, out var task))
            {
                foreach (var dependencyId in task.DependsOn)
                {
                    if (taskById.ContainsKey(dependencyId))
                    {
                        Visit(dependencyId, [.. path, id]);
                    }
                }
            }
            colour[id] = 2;
        }
    }
}
