namespace GaussianSolver.Application.History;

public sealed record MatrixCellDraft(string NumeratorText, string DenominatorText);

public sealed record SolutionStepDraft(
    int Number,
    string OperationType,
    string Description,
    string Explanation,
    IReadOnlyList<int> AffectedRows,
    string? MatrixSnapshotJson);

public sealed record SolutionIterationDraft(
    int Number,
    string EstimateJson,
    double Residual,
    double ErrorEstimate,
    string Description);

public sealed record CompletedProblemDraft(
    string Title,
    string InputType,
    string SolverMethod,
    string ResultSummary,
    string ResultJson,
    IReadOnlyList<string> Equations,
    IReadOnlyList<string> Variables,
    IReadOnlyList<IReadOnlyList<MatrixCellDraft>>? Matrix,
    IReadOnlyList<SolutionStepDraft> Steps,
    IReadOnlyList<SolutionIterationDraft> Iterations);

public sealed record SavedProblemListItem(Guid Id, string Title, string InputType, DateTime CreatedAtUtc, string ResultSummary);

public sealed record SavedProblemDetails(
    Guid Id,
    string Title,
    string InputType,
    DateTime CreatedAtUtc,
    string SolverMethod,
    string ResultSummary,
    string ResultJson,
    IReadOnlyList<string> Equations,
    IReadOnlyList<string> Variables,
    IReadOnlyList<IReadOnlyList<MatrixCellDraft>>? Matrix,
    IReadOnlyList<SolutionStepDraft> Steps,
    IReadOnlyList<SolutionIterationDraft> Iterations);

public sealed record HistoryResult<T>(string SessionToken, T Value);

public interface IProblemHistoryService
{
    Task<HistoryResult<Guid>> SaveCompletedAsync(string? sessionToken, CompletedProblemDraft draft, CancellationToken cancellationToken = default);
    Task<HistoryResult<IReadOnlyList<SavedProblemListItem>>> GetHistoryAsync(string? sessionToken, CancellationToken cancellationToken = default);
    Task<HistoryResult<SavedProblemDetails?>> GetDetailsAsync(string? sessionToken, Guid problemId, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string sessionToken, Guid problemId, CancellationToken cancellationToken = default);
}
