namespace GaussianSolver.Domain.Entities;

/// <summary>One immutable, displayable step in a solution run.</summary>
public sealed record SolutionStep
{
    public int Number { get; }
    public string OperationType { get; }
    public string Description { get; }
    public string Explanation { get; }
    public IReadOnlyList<int> AffectedRows { get; }
    public string? MatrixSnapshotJson { get; }

    public SolutionStep(
        int number,
        string operationType,
        string description,
        string explanation,
        IEnumerable<int>? affectedRows = null,
        string? matrixSnapshotJson = null)
    {
        if (number < 1) throw new ArgumentOutOfRangeException(nameof(number));
        ArgumentException.ThrowIfNullOrWhiteSpace(operationType);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentException.ThrowIfNullOrWhiteSpace(explanation);

        Number = number;
        OperationType = operationType.Trim();
        Description = description.Trim();
        Explanation = explanation.Trim();
        AffectedRows = (affectedRows ?? []).ToArray();
        MatrixSnapshotJson = matrixSnapshotJson;
    }
}
