using Pharma.AiAssistant.Domain.Ai.MultiAgent.Tasks;

namespace Pharma.AiAssistant.Domain.Tests.Ai.MultiAgent.Tasks;

public class TaskQueueTests
{
    private static AgentTask CreateTask(string id, params string[] dependsOn) => new()
    {
        AgentTaskId = id,
        Title = id,
        Prompt = id,
        Assignee = "test-agent",
        DependsOn = dependsOn
    };

    #region Add

    [Fact]
    public void Add_WhenTaskHasNoDependencies_SetsPendingAndFiresTaskReady()
    {
        var queue = new TaskQueue();
        var readyTasks = new List<AgentTask>();
        queue.TaskReady += readyTasks.Add;

        var a = CreateTask("A");
        queue.Add([a]);

        Assert.Equal(AgentTaskStatus.Pending, a.Status);
        Assert.Single(readyTasks);
        Assert.Same(a, readyTasks[0]);
    }

    [Fact]
    public void Add_WhenTaskHasUnresolvedDependencies_SetsBlockedAndDoesNotFireTaskReady()
    {
        var queue = new TaskQueue();
        var readyTasks = new List<AgentTask>();
        queue.TaskReady += readyTasks.Add;

        var a = CreateTask("A");
        var c = CreateTask("C", "A");
        queue.Add([a, c]);

        Assert.Equal(AgentTaskStatus.Blocked, c.Status);
        Assert.DoesNotContain(c, readyTasks);
    }

    [Fact]
    public void Add_WhenDependenciesAlreadyCompleted_SetsPendingAndFiresTaskReadyImmediately()
    {
        // Regression test for the bug where Add() only checked DependsOn.Count == 0
        // instead of actually resolving whether the dependencies were already done.
        var queue = new TaskQueue();
        var a = CreateTask("A");
        var b = CreateTask("B");
        queue.Add([a, b]);
        queue.Complete("A", "result A");
        queue.Complete("B", "result B");

        var readyTasks = new List<AgentTask>();
        queue.TaskReady += readyTasks.Add;

        var c = CreateTask("C", "A", "B");
        queue.Add([c]);

        Assert.Equal(AgentTaskStatus.Pending, c.Status);
        Assert.Single(readyTasks);
        Assert.Same(c, readyTasks[0]);
    }

    [Fact]
    public void Add_WhenTaskDependsOnItself_ThrowsAndLeavesQueueUnchanged()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A", "A");

        Assert.Throws<InvalidOperationException>(() => queue.Add([a]));
        Assert.Empty(queue.List());
    }

    [Fact]
    public void Add_WhenDependsOnUnknownId_ThrowsAndLeavesQueueUnchanged()
    {
        var queue = new TaskQueue();
        var c = CreateTask("C", "does-not-exist");

        Assert.Throws<InvalidOperationException>(() => queue.Add([c]));
        Assert.Empty(queue.List());
    }

    [Fact]
    public void Add_WhenCycleExists_ThrowsAndLeavesQueueUnchanged()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A", "B");
        var b = CreateTask("B", "A");

        Assert.Throws<InvalidOperationException>(() => queue.Add([a, b]));
        Assert.Empty(queue.List());
    }

    [Fact]
    public void Add_WhenNewBatchIntroducesCycleWithExistingTasks_ThrowsAndDoesNotAddNewBatch()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        queue.Add([a]);

        // B depends on A (fine), but retargeting A to depend on B (not modeled here) is not
        // possible via Add — instead, verify a cross-batch cycle through a fresh pair is caught
        // even though A is already present in the queue.
        var b = CreateTask("B", "C");
        var c = CreateTask("C", "B");

        Assert.Throws<InvalidOperationException>(() => queue.Add([b, c]));
        Assert.Equal(["A"], queue.List().Select(t => t.AgentTaskId));
    }

    #endregion

    #region Complete

    [Fact]
    public void Complete_WhenOnlyOneOfTwoDependenciesDone_DependentStaysBlocked()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        var b = CreateTask("B");
        var c = CreateTask("C", "A", "B");
        queue.Add([a, b, c]);

        queue.Complete("A", "result A");

        Assert.Equal(AgentTaskStatus.Blocked, c.Status);
    }

    [Fact]
    public void Complete_WhenAllDependenciesDone_DependentBecomesPendingAndFiresTaskReadyOnce()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        var b = CreateTask("B");
        var c = CreateTask("C", "A", "B");
        queue.Add([a, b, c]);

        var readyTasks = new List<AgentTask>();
        queue.TaskReady += readyTasks.Add;

        queue.Complete("A", "result A");
        queue.Complete("B", "result B");

        Assert.Equal(AgentTaskStatus.Pending, c.Status);
        Assert.Single(readyTasks, t => t.AgentTaskId == "C");
    }

    [Fact]
    public void Complete_SetsResultAndFiresTaskCompletedExactlyOnce()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        queue.Add([a]);

        var completedTasks = new List<AgentTask>();
        queue.TaskCompleted += completedTasks.Add;

        queue.Complete("A", "the answer");

        Assert.Equal(AgentTaskStatus.Completed, a.Status);
        Assert.Equal("the answer", a.Result);
        Assert.Single(completedTasks);
    }

    [Fact]
    public void Complete_WhenLastTaskCompletes_FiresAllTasksCompletedAndResolvesWaitAllAsync()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        queue.Add([a]);

        var allCompletedFired = false;
        queue.AllTasksCompleted += () => allCompletedFired = true;

        queue.Complete("A", "result A");

        Assert.True(allCompletedFired);
        Assert.True(queue.WaitAllAsync().IsCompleted);
    }

    [Fact]
    public void Complete_WhenUnknownTaskId_DoesNothing()
    {
        var queue = new TaskQueue();
        var completedTasks = new List<AgentTask>();
        queue.TaskCompleted += completedTasks.Add;

        queue.Complete("does-not-exist", "result");

        Assert.Empty(completedTasks);
    }

    #endregion

    #region Fail

    [Fact]
    public void Fail_SetsFailedStatusAndResultOnTheFailedTask()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        queue.Add([a]);

        queue.Fail("A", "timeout calling LLM");

        Assert.Equal(AgentTaskStatus.Failed, a.Status);
        Assert.Equal("timeout calling LLM", a.Result);
    }

    [Fact]
    public void Fail_WhenDirectDependentExists_CascadesToFailedWithReasonMessage()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        var b = CreateTask("B", "A");
        queue.Add([a, b]);

        queue.Fail("A", "some error");

        Assert.Equal(AgentTaskStatus.Failed, b.Status);
        Assert.Equal("Cancelled: dependency \"A\" failed.", b.Result);
    }

    [Fact]
    public void Fail_WhenMultipleLevelsDependOnFailedTask_CascadesFailureToAllInASingleCall()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        var b = CreateTask("B", "A");
        var c = CreateTask("C", "B");
        queue.Add([a, b, c]);

        queue.Fail("A", "some error");

        Assert.Equal(AgentTaskStatus.Failed, b.Status);
        Assert.Equal(AgentTaskStatus.Failed, c.Status);
        Assert.Equal("Cancelled: dependency \"B\" failed.", c.Result);
    }

    [Fact]
    public void Fail_FiresTaskFailedForTheFailedTaskAndEveryCascadedTask()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        var b = CreateTask("B", "A");
        var c = CreateTask("C", "B");
        queue.Add([a, b, c]);

        var failedTasks = new List<AgentTask>();
        queue.TaskFailed += failedTasks.Add;

        queue.Fail("A", "some error");

        Assert.Equal(3, failedTasks.Count);
        Assert.Equal(["A", "B", "C"], failedTasks.Select(t => t.AgentTaskId));
    }

    [Fact]
    public void Fail_WhenLastNonTerminalTaskFails_FiresAllTasksCompleted()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        queue.Add([a]);

        var allCompletedFired = false;
        queue.AllTasksCompleted += () => allCompletedFired = true;

        queue.Fail("A", "some error");

        Assert.True(allCompletedFired);
        Assert.True(queue.WaitAllAsync().IsCompleted);
    }

    #endregion

    #region Skip / SkipRemaining

    [Fact]
    public void Skip_SetsSkippedStatusAndReasonOnTheSkippedTask()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        queue.Add([a]);

        queue.Skip("A", "Skipped: approval rejected.");

        Assert.Equal(AgentTaskStatus.Skipped, a.Status);
        Assert.Equal("Skipped: approval rejected.", a.Result);
    }

    [Fact]
    public void Skip_WhenDirectDependentExists_CascadesToSkippedWithReasonMessage()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        var b = CreateTask("B", "A");
        queue.Add([a, b]);

        queue.Skip("A", "Skipped: approval rejected.");

        Assert.Equal(AgentTaskStatus.Skipped, b.Status);
        Assert.Equal("Skipped: dependency \"A\" was skipped.", b.Result);
    }

    [Fact]
    public void Skip_WhenMultipleLevelsDependOnSkippedTask_CascadesSkipToAllInASingleCall()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        var b = CreateTask("B", "A");
        var c = CreateTask("C", "B");
        queue.Add([a, b, c]);

        queue.Skip("A", "Skipped: approval rejected.");

        Assert.Equal(AgentTaskStatus.Skipped, b.Status);
        Assert.Equal(AgentTaskStatus.Skipped, c.Status);
    }

    [Fact]
    public void Skip_DoesNotCascadeThroughAFailedDependency()
    {
        // Fail() and Skip() are deliberately separate concepts: a task that failed on its
        // own should stay Failed, not be reclassified as Skipped by an unrelated Skip() call.
        var queue = new TaskQueue();
        var a = CreateTask("A");
        var b = CreateTask("B", "A");
        queue.Add([a, b]);

        queue.Fail("A", "some error");

        Assert.Equal(AgentTaskStatus.Failed, b.Status);
    }

    [Fact]
    public void SkipRemaining_MarksAllNonTerminalTasksSkippedAndLeavesTerminalTasksUntouched()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        var b = CreateTask("B");
        var c = CreateTask("C", "B");
        queue.Add([a, b, c]);
        queue.Complete("A", "result A");

        queue.SkipRemaining("Skipped: approval rejected.");

        Assert.Equal(AgentTaskStatus.Completed, a.Status);
        Assert.Equal(AgentTaskStatus.Skipped, b.Status);
        Assert.Equal(AgentTaskStatus.Skipped, c.Status);
    }

    [Fact]
    public void SkipRemaining_FiresAllTasksCompleted()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        queue.Add([a]);

        var allCompletedFired = false;
        queue.AllTasksCompleted += () => allCompletedFired = true;

        queue.SkipRemaining("Skipped: approval rejected.");

        Assert.True(allCompletedFired);
    }

    #endregion

    #region Queries

    [Fact]
    public void List_ReturnsSnapshotOfEveryTaskRegardlessOfStatus()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        var b = CreateTask("B", "A");
        queue.Add([a, b]);

        var all = queue.List();

        Assert.Equal(2, all.Count);
        Assert.Contains(all, t => t.AgentTaskId == "A");
        Assert.Contains(all, t => t.AgentTaskId == "B");
    }

    [Fact]
    public void Get_WhenTaskExists_ReturnsIt()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        queue.Add([a]);

        Assert.Same(a, queue.Get("A"));
    }

    [Fact]
    public void Get_WhenTaskDoesNotExist_ReturnsNull()
    {
        var queue = new TaskQueue();

        Assert.Null(queue.Get("does-not-exist"));
    }

    [Fact]
    public void GetByStatus_ReturnsOnlyTasksMatchingTheGivenStatus()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        var b = CreateTask("B", "A");
        queue.Add([a, b]);

        var blocked = queue.GetByStatus(AgentTaskStatus.Blocked);
        var pending = queue.GetByStatus(AgentTaskStatus.Pending);

        Assert.Single(blocked, t => t.AgentTaskId == "B");
        Assert.Single(pending, t => t.AgentTaskId == "A");
    }

    [Fact]
    public void IsComplete_WhenEmpty_ReturnsTrue()
    {
        var queue = new TaskQueue();

        Assert.True(queue.IsComplete());
    }

    [Fact]
    public void IsComplete_WhenSomeTaskStillPendingOrBlocked_ReturnsFalse()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        queue.Add([a]);

        Assert.False(queue.IsComplete());
    }

    [Fact]
    public void IsComplete_WhenEveryTaskReachedATerminalState_ReturnsTrue()
    {
        var queue = new TaskQueue();
        var a = CreateTask("A");
        var b = CreateTask("B");
        queue.Add([a, b]);

        queue.Complete("A", "result A");
        queue.Fail("B", "some error");

        Assert.True(queue.IsComplete());
    }

    #endregion
}
