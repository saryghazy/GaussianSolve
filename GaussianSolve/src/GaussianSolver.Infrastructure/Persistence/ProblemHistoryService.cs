using System.Security.Cryptography;
using System.Text;
using GaussianSolver.Application.History;
using GaussianSolver.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace GaussianSolver.Infrastructure.Persistence;

public sealed class ProblemHistoryService(GaussianSolverDbContext db) : IProblemHistoryService
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(180);

    public async Task<HistoryResult<Guid>> SaveCompletedAsync(
        string? sessionToken,
        CompletedProblemDraft draft,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.Title);
        if (draft.Title.Trim().Length > 200) throw new ArgumentOutOfRangeException(nameof(draft), "Problem titles cannot exceed 200 characters.");
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.ResultSummary);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.ResultJson);
        await db.Database.EnsureCreatedAsync(cancellationToken);
        var (session, token) = await GetOrCreateSessionAsync(sessionToken, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var problem = new ProblemRecord
        {
            Id = Guid.NewGuid(),
            SessionId = session.Id,
            Title = draft.Title.Trim(),
            InputType = draft.InputType,
            CreatedAtUtc = DateTime.UtcNow,
            IsSaved = true,
            Equations = draft.Equations.Select((text, index) => new ProblemEquationRecord
            {
                Id = Guid.NewGuid(), Order = index, OriginalText = text
            }).ToList(),
            Variables = draft.Variables.Select((name, index) => new ProblemVariableRecord
            {
                Id = Guid.NewGuid(), Order = index, Name = name
            }).ToList()
        };

        if (draft.Matrix is not null)
        {
            var matrix = new ProblemMatrixRecord
            {
                Id = Guid.NewGuid(), Rows = draft.Matrix.Count,
                Columns = draft.Matrix.Count == 0 ? 0 : draft.Matrix[0].Count,
                Cells = draft.Matrix.SelectMany((row, rowIndex) => row.Select((cell, columnIndex) => new MatrixCellRecord
                {
                    Id = Guid.NewGuid(), RowIndex = rowIndex, ColumnIndex = columnIndex,
                    NumeratorText = cell.NumeratorText, DenominatorText = cell.DenominatorText
                })).ToList()
            };
            problem.Matrix = matrix;
        }

        var run = new SolutionRunRecord
        {
            Id = Guid.NewGuid(), Method = draft.SolverMethod, Status = "Completed",
            StartedAtUtc = DateTime.UtcNow, CompletedAtUtc = DateTime.UtcNow,
            ResultSummary = draft.ResultSummary, ResultJson = draft.ResultJson,
            Steps = draft.Steps.Select(step => new SolutionStepRecord
            {
                Id = Guid.NewGuid(), Number = step.Number, OperationType = step.OperationType,
                Description = step.Description, Explanation = step.Explanation,
                AffectedRowsJson = System.Text.Json.JsonSerializer.Serialize(step.AffectedRows),
                MatrixSnapshotJson = step.MatrixSnapshotJson
            }).ToList(),
            Iterations = draft.Iterations.Select(iteration => new SolutionIterationRecord
            {
                Id = Guid.NewGuid(), Number = iteration.Number, EstimateJson = iteration.EstimateJson,
                Residual = iteration.Residual, ErrorEstimate = iteration.ErrorEstimate,
                Description = iteration.Description
            }).ToList()
        };
        problem.Runs.Add(run);
        db.Problems.Add(problem);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new HistoryResult<Guid>(token, problem.Id);
    }

    public async Task<HistoryResult<IReadOnlyList<SavedProblemListItem>>> GetHistoryAsync(
        string? sessionToken,
        CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);
        var (session, token) = await GetOrCreateSessionAsync(sessionToken, cancellationToken);
        var problems = await db.Problems.AsNoTracking()
            .Where(problem => problem.SessionId == session.Id && problem.IsSaved)
            .OrderByDescending(problem => problem.CreatedAtUtc)
            .Select(problem => new SavedProblemListItem(
                problem.Id, problem.Title, problem.InputType, problem.CreatedAtUtc,
                problem.Runs.OrderByDescending(run => run.StartedAtUtc).Select(run => run.ResultSummary ?? "").FirstOrDefault() ?? ""))
            .ToListAsync(cancellationToken);
        return new HistoryResult<IReadOnlyList<SavedProblemListItem>>(token, problems);
    }

    public async Task<HistoryResult<SavedProblemDetails?>> GetDetailsAsync(
        string? sessionToken,
        Guid problemId,
        CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);
        var (session, token) = await GetOrCreateSessionAsync(sessionToken, cancellationToken);
        var problem = await db.Problems.AsNoTracking()
            .Where(item => item.Id == problemId && item.SessionId == session.Id && item.IsSaved)
            .Include(item => item.Equations)
            .Include(item => item.Variables)
            .Include(item => item.Matrix!).ThenInclude(matrix => matrix.Cells)
            .Include(item => item.Runs).ThenInclude(run => run.Steps)
            .Include(item => item.Runs).ThenInclude(run => run.Iterations)
            .SingleOrDefaultAsync(cancellationToken);
        if (problem is null) return new HistoryResult<SavedProblemDetails?>(token, null);

        var run = problem.Runs.OrderByDescending(item => item.StartedAtUtc).FirstOrDefault();
        var cells = problem.Matrix is null ? null : Enumerable.Range(0, problem.Matrix.Rows)
            .Select(row => (IReadOnlyList<MatrixCellDraft>)problem.Matrix.Cells.Where(cell => cell.RowIndex == row)
                .OrderBy(cell => cell.ColumnIndex).Select(cell => new MatrixCellDraft(cell.NumeratorText, cell.DenominatorText)).ToArray()).ToArray();
        var details = new SavedProblemDetails(
            problem.Id, problem.Title, problem.InputType, problem.CreatedAtUtc,
            run?.Method ?? "", run?.ResultSummary ?? "", run?.ResultJson ?? "{}",
            problem.Equations.OrderBy(item => item.Order).Select(item => item.OriginalText).ToArray(),
            problem.Variables.OrderBy(item => item.Order).Select(item => item.Name).ToArray(), cells,
            run?.Steps.OrderBy(item => item.Number).Select(item => new SolutionStepDraft(
                item.Number, item.OperationType, item.Description, item.Explanation,
                System.Text.Json.JsonSerializer.Deserialize<int[]>(item.AffectedRowsJson ?? "[]") ?? [], item.MatrixSnapshotJson)).ToArray() ?? [],
            run?.Iterations.OrderBy(item => item.Number).Select(item => new SolutionIterationDraft(
                item.Number, item.EstimateJson, item.Residual, item.ErrorEstimate, item.Description)).ToArray() ?? []);
        return new HistoryResult<SavedProblemDetails?>(token, details);
    }

    public async Task<bool> DeleteAsync(string sessionToken, Guid problemId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionToken)) return false;
        await db.Database.EnsureCreatedAsync(cancellationToken);
        var hash = HashToken(sessionToken);
        var session = await db.AnonymousSessions.AsNoTracking()
            .SingleOrDefaultAsync(item => item.TokenHash == hash && item.ExpiresAtUtc > DateTime.UtcNow, cancellationToken);
        if (session is null) return false;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var problem = await db.Problems.Include(item => item.UploadedFiles)
            .SingleOrDefaultAsync(item => item.Id == problemId && item.SessionId == session.Id && item.IsSaved, cancellationToken);
        if (problem is null) return false;

        var now = DateTime.UtcNow;
        foreach (var file in problem.UploadedFiles)
        {
            db.FileDeletionJobs.Add(new FileDeletionJobRecord
            {
                Id = Guid.NewGuid(), DeletedProblemId = problem.Id, StoragePath = file.StoragePath,
                Status = "Pending", Attempts = 0, CreatedAtUtc = now, NextAttemptAtUtc = now
            });
        }
        db.Problems.Remove(problem);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private async Task<(AnonymousSessionRecord Session, string Token)> GetOrCreateSessionAsync(
        string? candidateToken,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(candidateToken))
        {
            var candidateHash = HashToken(candidateToken);
            var existing = await db.AnonymousSessions.SingleOrDefaultAsync(
                item => item.TokenHash == candidateHash && item.ExpiresAtUtc > DateTime.UtcNow, cancellationToken);
            if (existing is not null) return (existing, candidateToken);
        }

        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var now = DateTime.UtcNow;
        var session = new AnonymousSessionRecord
        {
            Id = Guid.NewGuid(), TokenHash = HashToken(token), CreatedAtUtc = now,
            ExpiresAtUtc = now.Add(SessionLifetime)
        };
        db.AnonymousSessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);
        return (session, token);
    }

    private static byte[] HashToken(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}
