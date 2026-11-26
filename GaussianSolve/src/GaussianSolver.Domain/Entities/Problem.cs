using GaussianSolver.Domain.Enums;
using GaussianSolver.Domain.Exceptions;

namespace GaussianSolver.Domain.Entities;

public sealed class Problem
{
    private readonly List<SolutionRun> _runs = [];

    public Guid Id { get; }
    public string Title { get; private set; }
    public ProblemInputType InputType { get; }
    public DateTime CreatedAtUtc { get; }
    public bool IsSaved { get; private set; }
    public IReadOnlyList<SolutionRun> Runs => _runs.AsReadOnly();

    public Problem(string title, ProblemInputType inputType, DateTime? createdAtUtc = null, Guid? id = null)
    {
        if (!Enum.IsDefined(inputType)) throw new ArgumentOutOfRangeException(nameof(inputType));
        Title = ValidateTitle(title);
        InputType = inputType;
        CreatedAtUtc = EnsureUtc(createdAtUtc ?? DateTime.UtcNow);
        Id = id ?? Guid.NewGuid();
    }

    public void Rename(string title) => Title = ValidateTitle(title);

    public SolutionRun StartRun(SolverMethod method, DateTime? startedAtUtc = null)
    {
        var run = new SolutionRun(method, startedAtUtc);
        _runs.Add(run);
        return run;
    }

    public void Save()
    {
        if (!_runs.Any(run => run.Status == SolutionRunStatus.Completed))
        {
            throw new DomainRuleException("A problem can be saved only after a completed solution run.");
        }

        IsSaved = true;
    }

    private static string ValidateTitle(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        var normalized = title.Trim();
        if (normalized.Length > 200)
            throw new ArgumentOutOfRangeException(nameof(title), "A problem title cannot exceed 200 characters.");
        return normalized;
    }

    private static DateTime EnsureUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
