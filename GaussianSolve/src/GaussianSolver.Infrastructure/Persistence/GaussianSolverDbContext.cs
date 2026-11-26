using GaussianSolver.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace GaussianSolver.Infrastructure.Persistence;

public sealed class GaussianSolverDbContext(DbContextOptions<GaussianSolverDbContext> options) : DbContext(options)
{
    public DbSet<AnonymousSessionRecord> AnonymousSessions => Set<AnonymousSessionRecord>();
    public DbSet<ProblemRecord> Problems => Set<ProblemRecord>();
    public DbSet<ProblemEquationRecord> ProblemEquations => Set<ProblemEquationRecord>();
    public DbSet<ProblemVariableRecord> ProblemVariables => Set<ProblemVariableRecord>();
    public DbSet<ProblemMatrixRecord> ProblemMatrices => Set<ProblemMatrixRecord>();
    public DbSet<MatrixCellRecord> MatrixCells => Set<MatrixCellRecord>();
    public DbSet<SolutionRunRecord> SolutionRuns => Set<SolutionRunRecord>();
    public DbSet<SolutionStepRecord> SolutionSteps => Set<SolutionStepRecord>();
    public DbSet<SolutionIterationRecord> SolutionIterations => Set<SolutionIterationRecord>();
    public DbSet<UploadedFileRecord> UploadedFiles => Set<UploadedFileRecord>();
    public DbSet<FileDeletionJobRecord> FileDeletionJobs => Set<FileDeletionJobRecord>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<AnonymousSessionRecord>(entity =>
        {
            entity.ToTable("AnonymousSessions");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.TokenHash).HasMaxLength(32).IsRequired();
            entity.HasIndex(item => item.TokenHash).IsUnique();
            entity.HasIndex(item => item.ExpiresAtUtc);
        });

        model.Entity<ProblemRecord>(entity =>
        {
            entity.ToTable("Problems");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Title).HasMaxLength(200).IsRequired();
            entity.Property(item => item.InputType).HasMaxLength(40).IsRequired();
            entity.HasIndex(item => new { item.SessionId, item.CreatedAtUtc });
            entity.HasOne(item => item.Session).WithMany(item => item.Problems)
                .HasForeignKey(item => item.SessionId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<ProblemEquationRecord>(entity =>
        {
            entity.ToTable("ProblemEquations");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.OriginalText).HasMaxLength(4000).IsRequired();
            entity.HasIndex(item => new { item.ProblemId, item.Order }).IsUnique();
            entity.HasOne(item => item.Problem).WithMany(item => item.Equations)
                .HasForeignKey(item => item.ProblemId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<ProblemVariableRecord>(entity =>
        {
            entity.ToTable("ProblemVariables");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Name).HasMaxLength(100).IsRequired();
            entity.HasIndex(item => new { item.ProblemId, item.Order }).IsUnique();
            entity.HasOne(item => item.Problem).WithMany(item => item.Variables)
                .HasForeignKey(item => item.ProblemId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<ProblemMatrixRecord>(entity =>
        {
            entity.ToTable("ProblemMatrices");
            entity.HasKey(item => item.Id);
            entity.HasIndex(item => item.ProblemId).IsUnique();
            entity.HasOne(item => item.Problem).WithOne(item => item.Matrix)
                .HasForeignKey<ProblemMatrixRecord>(item => item.ProblemId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<MatrixCellRecord>(entity =>
        {
            entity.ToTable("MatrixCells");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.NumeratorText).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(item => item.DenominatorText).HasColumnType("nvarchar(max)").IsRequired();
            entity.HasIndex(item => new { item.MatrixId, item.RowIndex, item.ColumnIndex }).IsUnique();
            entity.HasOne(item => item.Matrix).WithMany(item => item.Cells)
                .HasForeignKey(item => item.MatrixId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<SolutionRunRecord>(entity =>
        {
            entity.ToTable("SolutionRuns");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Method).HasMaxLength(50).IsRequired();
            entity.Property(item => item.Status).HasMaxLength(30).IsRequired();
            entity.Property(item => item.ResultSummary).HasMaxLength(4000);
            entity.Property(item => item.ResultJson).HasColumnType("nvarchar(max)");
            entity.HasIndex(item => new { item.ProblemId, item.StartedAtUtc });
            entity.HasOne(item => item.Problem).WithMany(item => item.Runs)
                .HasForeignKey(item => item.ProblemId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<SolutionStepRecord>(entity =>
        {
            entity.ToTable("SolutionSteps");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.OperationType).HasMaxLength(80).IsRequired();
            entity.Property(item => item.Description).HasMaxLength(1000).IsRequired();
            entity.Property(item => item.Explanation).HasMaxLength(4000).IsRequired();
            entity.Property(item => item.AffectedRowsJson).HasColumnType("nvarchar(max)");
            entity.Property(item => item.PivotJson).HasColumnType("nvarchar(max)");
            entity.Property(item => item.MatrixSnapshotJson).HasColumnType("nvarchar(max)");
            entity.HasIndex(item => new { item.SolutionRunId, item.Number }).IsUnique();
            entity.HasOne(item => item.SolutionRun).WithMany(item => item.Steps)
                .HasForeignKey(item => item.SolutionRunId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<SolutionIterationRecord>(entity =>
        {
            entity.ToTable("SolutionIterations");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.EstimateJson).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(item => item.Description).HasMaxLength(1000).IsRequired();
            entity.HasIndex(item => new { item.SolutionRunId, item.Number }).IsUnique();
            entity.HasOne(item => item.SolutionRun).WithMany(item => item.Iterations)
                .HasForeignKey(item => item.SolutionRunId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<UploadedFileRecord>(entity =>
        {
            entity.ToTable("UploadedFiles");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.StoragePath).HasMaxLength(1000).IsRequired();
            entity.Property(item => item.OriginalFileName).HasMaxLength(255).IsRequired();
            entity.Property(item => item.ContentType).HasMaxLength(150).IsRequired();
            entity.Property(item => item.ReviewStatus).HasMaxLength(40).IsRequired();
            entity.HasIndex(item => item.ProblemId);
            entity.HasOne(item => item.Problem).WithMany(item => item.UploadedFiles)
                .HasForeignKey(item => item.ProblemId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<FileDeletionJobRecord>(entity =>
        {
            entity.ToTable("FileDeletionJobs");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.StoragePath).HasMaxLength(1000).IsRequired();
            entity.Property(item => item.Status).HasMaxLength(30).IsRequired();
            entity.Property(item => item.LastError).HasMaxLength(2000);
            entity.HasIndex(item => new { item.Status, item.NextAttemptAtUtc });
            // No FK to Problems: this outbox must remain after the problem transaction commits.
        });
    }
}
