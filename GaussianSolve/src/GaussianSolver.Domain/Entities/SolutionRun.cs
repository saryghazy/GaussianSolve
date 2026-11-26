using GaussianSolver.Domain.Enums;
using GaussianSolver.Domain.Exceptions;

namespace GaussianSolver.Domain.Entities;

public sealed class SolutionRun
{
    private readonly List<SolutionStep> _steps = [];

    public Guid Id { get; }
    public SolverMethod Method { get; }
    public SolutionRunStatus Status { get; private set; }
    public DateTime StartedAtUtc { get; }
    public DateTime? CompletedAtUtc { get; private set; }
    public string? ResultSummary { get; private set; }
    public IReadOnlyList<SolutionStep> Steps => _steps.AsReadOnly();

    internal SolutionRun(SolverMethod method, DateTime? startedAtUtc = null, Guid? id = null)
    {
        if (!Enum.IsDefined(method)) throw new ArgumentOutOfRangeException(nameof(method));
        Method = method;
        Id = id ?? Guid.NewGuid();
        StartedAtUtc = ToUtc(startedAtUtc ?? DateTime.UtcNow);
        Status = SolutionRunStatus.Running;
    }

    public void AddStep(SolutionStep step)
    {
        EnsureRunning();
        ArgumentNullException.ThrowIfNull(step);
        if (_steps.Count > 0 && step.Number != _steps[^1].Number + 1)
            throw new DomainRuleException("Solution step numbers must be sequential, starting at one.");
        if (_steps.Count == 0 && step.Number != 1)
            throw new DomainRuleException("The first solution step must be numbered one.");
        _steps.Add(step);
    }

    public void Complete(string resultSummary, DateTime? completedAtUtc = null)
    {
        EnsureRunning();
        ArgumentException.ThrowIfNullOrWhiteSpace(resultSummary);
        var completed = ToUtc(completedAtUtc ?? DateTime.UtcNow);
        if (completed < StartedAtUtc)
            throw new DomainRuleException("A solution run cannot complete before it starts.");
        ResultSummary = resultSummary.Trim();
        CompletedAtUtc = completed;
        Status = SolutionRunStatus.Completed;
    }

    public void Fail(string? reason = null, DateTime? completedAtUtc = null)
    {
        EnsureRunning();
        ResultSummary = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        SetTerminalStatus(SolutionRunStatus.Failed, completedAtUtc);
    }

    public void Cancel(DateTime? completedAtUtc = null)
    {
        EnsureRunning();
        SetTerminalStatus(SolutionRunStatus.Cancelled, completedAtUtc);
    }

    private void SetTerminalStatus(SolutionRunStatus status, DateTime? completedAtUtc)
    {
        var completed = ToUtc(completedAtUtc ?? DateTime.UtcNow);
        if (completed < StartedAtUtc)
            throw new DomainRuleException("A solution run cannot end before it starts.");
        CompletedAtUtc = completed;
        Status = status;
    }

    private void EnsureRunning()
    {
        if (Status != SolutionRunStatus.Running)
            throw new DomainRuleException("Only a running solution can be changed or completed.");
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
