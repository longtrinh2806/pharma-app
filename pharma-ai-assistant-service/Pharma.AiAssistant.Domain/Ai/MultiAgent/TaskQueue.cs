namespace Pharma.AiAssistant.Domain.Ai.MultiAgent;

public class TaskQueue
{
    private readonly Dictionary<string, AgentTask> _tasks = new();
    private readonly Lock _lock = new();
    private readonly TaskCompletionSource _allTasksCompletedSource = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public event Action<AgentTask>? TaskReady;
    public event Action<AgentTask>? TaskCompleted;
    public event Action<AgentTask>? TaskFailed;
    public event Action? AllTasksCompleted;

    public Task WaitAllAsync() => _allTasksCompletedSource.Task;

    public void Add(IEnumerable<AgentTask> tasks)
    {
        var readyTasks = new List<AgentTask>();

        lock (_lock)
        {
            foreach (var task in tasks)
            {
                _tasks[task.AgentTaskId] = task;

                if (task.DependsOn.Count == 0)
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
        bool allDone;

        lock (_lock)
        {
            var found = _tasks.GetValueOrDefault(taskId);
            if (found == null) return;

            task = found;
            task.Status = AgentTaskStatus.Failed;
            task.Result = error;

            // cascade skip: lặp lại tới khi 1 vòng quét không skip thêm được ai nữa
            bool changed;
            do
            {
                changed = false;

                foreach (var candidate in _tasks.Values.Where(t => t.Status == AgentTaskStatus.Blocked))
                {
                    if (HasFailedOrSkippedDependency(candidate))
                    {
                        candidate.Status = AgentTaskStatus.Skipped;
                        changed = true;
                    }
                }
            } while (changed);

            // check if all tasks are done, done can be either completed, failed or skipped
            allDone = _tasks.Values.All(t => t.Status is AgentTaskStatus.Completed or AgentTaskStatus.Failed or AgentTaskStatus.Skipped);
        }

        // invoke the event handlers outside the lock to avoid potential deadlocks
        TaskFailed?.Invoke(task);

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

    private bool HasFailedOrSkippedDependency(AgentTask task)
    {
        foreach (var dependTaskId in task.DependsOn)
        {
            if (_tasks.TryGetValue(dependTaskId, out var dependTask) &&
                dependTask.Status is AgentTaskStatus.Failed or AgentTaskStatus.Skipped)
            {
                return true;
            }
        }

        return false;
    }

    #endregion
}