namespace Pharma.AiAssistant.Domain.Ai.MultiAgent.Tasks;

public class TaskQueue
{
    private readonly Dictionary<string, AgentTask> _tasks = new();
    private readonly Lock _lock = new();
    private readonly TaskCompletionSource _allTasksCompletedSource = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public event Action<AgentTask>? TaskReady;
    public event Action<AgentTask>? TaskCompleted;
    public event Action<AgentTask>? TaskFailed;
    public event Action<AgentTask>? TaskSkipped;
    public event Action? AllTasksCompleted;

    public Task WaitAllAsync() => _allTasksCompletedSource.Task;

    #region Queries

    /// <summary>Returns a snapshot of every task currently in the queue, regardless of status.</summary>
    public IReadOnlyList<AgentTask> List()
    {
        lock (_lock)
        {
            return _tasks.Values.ToList();
        }
    }

    /// <summary>Returns the task with the given id, or null if not found.</summary>
    public AgentTask? Get(string taskId)
    {
        lock (_lock)
        {
            return _tasks.GetValueOrDefault(taskId);
        }
    }

    /// <summary>Returns a snapshot of every task whose status matches <paramref name="status"/>.</summary>
    public IReadOnlyList<AgentTask> GetByStatus(AgentTaskStatus status)
    {
        lock (_lock)
        {
            return _tasks.Values.Where(t => t.Status == status).ToList();
        }
    }

    /// <summary>
    /// True when every task has reached a terminal state (Completed/Failed/Skipped),
    /// or the queue is empty.
    /// </summary>
    public bool IsComplete()
    {
        lock (_lock)
        {
            return _tasks.Values.All(t => t.Status is AgentTaskStatus.Completed or AgentTaskStatus.Failed or AgentTaskStatus.Skipped);
        }
    }

    #endregion

    /// <summary>
    /// Adds a batch of tasks to the queue.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the resulting graph (existing tasks plus <paramref name="tasks"/>) contains
    /// a self-dependency, a reference to an unknown task id, or a dependency cycle. Validation
    /// runs before any mutation, so a rejected batch leaves the queue untouched.
    /// </exception>
    public void Add(IEnumerable<AgentTask> tasks)
    {
        var incoming = tasks as IReadOnlyCollection<AgentTask> ?? [.. tasks];
        var readyTasks = new List<AgentTask>();

        lock (_lock)
        {
            var merged = new Dictionary<string, AgentTask>(_tasks);
            foreach (var task in incoming)
            {
                merged[task.AgentTaskId] = task;
            }

            var errors = TaskDependencyValidator.Validate(merged.Values);
            if (errors.Count > 0)
            {
                throw new InvalidOperationException(
                    $"TaskQueue.Add: invalid task graph:{Environment.NewLine}{string.Join(Environment.NewLine, errors)}");
            }

            foreach (var task in incoming)
            {
                _tasks[task.AgentTaskId] = task;

                if (AreAllDependenciesCompleted(task))
                {
                    task.Status = AgentTaskStatus.Pending;
                    readyTasks.Add(task);
                }
                else
                {
                    task.Status = AgentTaskStatus.Blocked;
                }
            }
        }

        foreach (var task in readyTasks)
        {
            TaskReady?.Invoke(task);
        }
    }

    public void Complete(string taskId, string result)
    {
        AgentTask task;
        List<AgentTask> newlyReadyTasks = [];
        bool allDone;

        lock (_lock)
        {
            var found = _tasks.GetValueOrDefault(taskId);
            if (found == null) return;

            task = found;

            task.Status = AgentTaskStatus.Completed;
            task.Result = result;

            // check if any tasks are now ready
            foreach (var candidate in _tasks.Values.Where(t => t.Status == AgentTaskStatus.Blocked))
            {
                if (AreAllDependenciesCompleted(candidate))
                {
                    candidate.Status = AgentTaskStatus.Pending;
                    newlyReadyTasks.Add(candidate);
                }
            }

            // check if all tasks are done, done can be either completed, failed or skipped
            allDone = _tasks.Values.All(t => t.Status is AgentTaskStatus.Completed or AgentTaskStatus.Failed or AgentTaskStatus.Skipped);
        }

        // invoke the event handlers outside the lock to avoid potential deadlocks
        TaskCompleted?.Invoke(task);

        foreach (var t in newlyReadyTasks)
        {
            TaskReady?.Invoke(t);
        }

        if (allDone)
        {
            RaiseAllTasksCompleted();
        }
    }

    public void Fail(string taskId, string error)
    {
        AgentTask task;
        List<AgentTask> cascaded = [];
        bool allDone;

        lock (_lock)
        {
            var found = _tasks.GetValueOrDefault(taskId);
            if (found == null) return;

            task = found;
            task.Status = AgentTaskStatus.Failed;
            task.Result = error;

            // Cascade failure: a not-yet-run task that depends on a Failed task also becomes
            // Failed, not Skipped — it's still "no result because of an error in the chain",
            // just a different error source than the originally failed task. Loop until a
            // full scan cascades nobody else, to correctly handle multi-level chains (A -> B -> C).
            bool changed;
            do
            {
                changed = false;

                foreach (var candidate in _tasks.Values.Where(t => t.Status == AgentTaskStatus.Blocked))
                {
                    var failedDependencyId = FindDependencyWithStatus(candidate, AgentTaskStatus.Failed);
                    if (failedDependencyId != null)
                    {
                        candidate.Status = AgentTaskStatus.Failed;
                        candidate.Result = $"Cancelled: dependency \"{failedDependencyId}\" failed.";
                        cascaded.Add(candidate);
                        changed = true;
                    }
                }
            } while (changed);

            // check if all tasks are done, done can be either completed, failed or skipped
            allDone = _tasks.Values.All(t => t.Status is AgentTaskStatus.Completed or AgentTaskStatus.Failed or AgentTaskStatus.Skipped);
        }

        // invoke the event handlers outside the lock to avoid potential deadlocks
        TaskFailed?.Invoke(task);

        foreach (var t in cascaded)
        {
            TaskFailed?.Invoke(t);
        }

        if (allDone)
        {
            RaiseAllTasksCompleted();
        }
    }

    /// <summary>
    /// Explicitly cancels a single task (e.g. an approval gate rejection) — unlike a
    /// fail-cascade, neither the task nor its dependents actually errored; they were
    /// simply cancelled by an external decision.
    /// </summary>
    public void Skip(string taskId, string reason)
    {
        AgentTask task;
        List<AgentTask> cascaded = [];
        bool allDone;

        lock (_lock)
        {
            var found = _tasks.GetValueOrDefault(taskId);
            if (found == null) return;

            task = found;
            task.Status = AgentTaskStatus.Skipped;
            task.Result = reason;

            bool changed;
            do
            {
                changed = false;

                foreach (var candidate in _tasks.Values.Where(t => t.Status == AgentTaskStatus.Blocked))
                {
                    var skippedDependencyId = FindDependencyWithStatus(candidate, AgentTaskStatus.Skipped);
                    if (skippedDependencyId != null)
                    {
                        candidate.Status = AgentTaskStatus.Skipped;
                        candidate.Result = $"Skipped: dependency \"{skippedDependencyId}\" was skipped.";
                        cascaded.Add(candidate);
                        changed = true;
                    }
                }
            } while (changed);

            allDone = _tasks.Values.All(t => t.Status is AgentTaskStatus.Completed or AgentTaskStatus.Failed or AgentTaskStatus.Skipped);
        }

        TaskSkipped?.Invoke(task);

        foreach (var t in cascaded)
        {
            TaskSkipped?.Invoke(t);
        }

        if (allDone)
        {
            RaiseAllTasksCompleted();
        }
    }

    /// <summary>
    /// Cancels every non-terminal task (Pending/Blocked/InProgress) — used when an approval
    /// gate rejects continuing the whole workflow, not because any specific task errored.
    /// </summary>
    public void SkipRemaining(string reason = "Skipped: approval rejected.")
    {
        List<AgentTask> skipped = [];
        bool allDone;

        lock (_lock)
        {
            foreach (var task in _tasks.Values)
            {
                if (task.Status is AgentTaskStatus.Completed or AgentTaskStatus.Failed or AgentTaskStatus.Skipped)
                {
                    continue;
                }

                task.Status = AgentTaskStatus.Skipped;
                task.Result = reason;
                skipped.Add(task);
            }

            allDone = _tasks.Values.All(t => t.Status is AgentTaskStatus.Completed or AgentTaskStatus.Failed or AgentTaskStatus.Skipped);
        }

        foreach (var t in skipped)
        {
            TaskSkipped?.Invoke(t);
        }

        if (allDone)
        {
            RaiseAllTasksCompleted();
        }
    }

    #region Private Methods

    private bool AreAllDependenciesCompleted(AgentTask task)
    {
        foreach (var dependTaskId in task.DependsOn)
        {
            if (!_tasks.TryGetValue(dependTaskId, out var dependTask))
            {
                return false;
            }

            if (dependTask.Status != AgentTaskStatus.Completed)
            {
                return false;
            }
        }

        return true;
    }

    private void RaiseAllTasksCompleted()
    {
        AllTasksCompleted?.Invoke();
        _allTasksCompletedSource.TrySetResult();
    }

    /// <summary>
    /// Returns the id of the first dependency with the given <paramref name="status"/>,
    /// or null if none. Used to drive fail-cascade (status=Failed) and skip-cascade
    /// (status=Skipped) separately, and the returned id doubles as the "why" in the Result message.
    /// </summary>
    private string? FindDependencyWithStatus(AgentTask task, AgentTaskStatus status)
    {
        foreach (var dependTaskId in task.DependsOn)
        {
            if (_tasks.TryGetValue(dependTaskId, out var dependTask) && dependTask.Status == status)
            {
                return dependTaskId;
            }
        }

        return null;
    }

    #endregion
}