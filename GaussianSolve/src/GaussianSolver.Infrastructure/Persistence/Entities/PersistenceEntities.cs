namespace GaussianSolver.Infrastructure.Persistence.Entities;

public sealed class AnonymousSessionRecord
{
    public Guid Id { get; set; }
    public byte[] TokenHash { get; set; } = [];
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public ICollection<ProblemRecord> Problems { get; set; } = new List<ProblemRecord>();
}

public sealed class ProblemRecord
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string InputType { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public bool IsSaved { get; set; }
    public AnonymousSessionRecord Session { get; set; } = null!;
    public ICollection<ProblemEquationRecord> Equations { get; set; } = new List<ProblemEquationRecord>();
    public ICollection<ProblemVariableRecord> Variables { get; set; } = new List<ProblemVariableRecord>();
    public ProblemMatrixRecord? Matrix { get; set; }
    public ICollection<SolutionRunRecord> Runs { get; set; } = new List<SolutionRunRecord>();
    public ICollection<UploadedFileRecord> UploadedFiles { get; set; } = new List<UploadedFileRecord>();
}

public sealed class ProblemEquationRecord
{
    public Guid Id { get; set; }
    public Guid ProblemId { get; set; }
    public int Order { get; set; }
    public string OriginalText { get; set; } = string.Empty;
    public ProblemRecord Problem { get; set; } = null!;
}

public sealed class ProblemVariableRecord
{
    public Guid Id { get; set; }
    public Guid ProblemId { get; set; }
    public int Order { get; set; }
    public string Name { get; set; } = string.Empty;
    public ProblemRecord Problem { get; set; } = null!;
}

public sealed class ProblemMatrixRecord
{
    public Guid Id { get; set; }
    public Guid ProblemId { get; set; }
    public int Rows { get; set; }
    public int Columns { get; set; }
    public ProblemRecord Problem { get; set; } = null!;
    public ICollection<MatrixCellRecord> Cells { get; set; } = new List<MatrixCellRecord>();
}

public sealed class MatrixCellRecord
{
    public Guid Id { get; set; }
    public Guid MatrixId { get; set; }
    public int RowIndex { get; set; }
    public int ColumnIndex { get; set; }
    public string NumeratorText { get; set; } = "0";
    public string DenominatorText { get; set; } = "1";
    public ProblemMatrixRecord Matrix { get; set; } = null!;
}

public sealed class SolutionRunRecord
{
    public Guid Id { get; set; }
    public Guid ProblemId { get; set; }
    public string Method { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? ResultSummary { get; set; }
    public string? ResultJson { get; set; }
    public ProblemRecord Problem { get; set; } = null!;
    public ICollection<SolutionStepRecord> Steps { get; set; } = new List<SolutionStepRecord>();
    public ICollection<SolutionIterationRecord> Iterations { get; set; } = new List<SolutionIterationRecord>();
}

public sealed class SolutionStepRecord
{
    public Guid Id { get; set; }
    public Guid SolutionRunId { get; set; }
    public int Number { get; set; }
    public string OperationType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;
    public string? AffectedRowsJson { get; set; }
    public string? PivotJson { get; set; }
    public string? MatrixSnapshotJson { get; set; }
    public SolutionRunRecord SolutionRun { get; set; } = null!;
}

public sealed class SolutionIterationRecord
{
    public Guid Id { get; set; }
    public Guid SolutionRunId { get; set; }
    public int Number { get; set; }
    public string EstimateJson { get; set; } = "[]";
    public double Residual { get; set; }
    public double ErrorEstimate { get; set; }
    public string Description { get; set; } = string.Empty;
    public SolutionRunRecord SolutionRun { get; set; } = null!;
}

public sealed class UploadedFileRecord
{
    public Guid Id { get; set; }
    public Guid? ProblemId { get; set; }
    public string StoragePath { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long Length { get; set; }
    public string ReviewStatus { get; set; } = "PendingReview";
    public DateTime UploadedAtUtc { get; set; }
    public ProblemRecord? Problem { get; set; }
}

/// <summary>Independent outbox row: intentionally has no Problem foreign key so deletion survives.</summary>
public sealed class FileDeletionJobRecord
{
    public Guid Id { get; set; }
    public Guid DeletedProblemId { get; set; }
    public string StoragePath { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public int Attempts { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime NextAttemptAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? LastError { get; set; }
}
