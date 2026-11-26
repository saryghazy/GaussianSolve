using GaussianSolver.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GaussianSolver.IntegrationTests;

public sealed class PersistenceModelTests
{
    [Fact]
    public void SqlServerModelContainsAllRequiredTablesAndKeepsDeletionJobsIndependent()
    {
        var options = new DbContextOptionsBuilder<GaussianSolverDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=ModelOnly;Trusted_Connection=True")
            .Options;
        using var context = new GaussianSolverDbContext(options);

        var entityTypes = context.Model.GetEntityTypes().ToArray();
        var tableNames = entityTypes.Select(entity => entity.GetTableName()).ToHashSet(StringComparer.Ordinal);
        var expected = new[]
        {
            "AnonymousSessions", "Problems", "ProblemEquations", "ProblemVariables", "ProblemMatrices",
            "MatrixCells", "SolutionRuns", "SolutionSteps", "SolutionIterations", "UploadedFiles", "FileDeletionJobs"
        };

        Assert.All(expected, table => Assert.Contains(table, tableNames));
        var deletionJob = entityTypes.Single(entity => entity.GetTableName() == "FileDeletionJobs");
        Assert.Empty(deletionJob.GetForeignKeys());

        var matrixCell = entityTypes.Single(entity => entity.GetTableName() == "MatrixCells");
        Assert.Equal(typeof(string), matrixCell.FindProperty("NumeratorText")!.ClrType);
        Assert.Equal(typeof(string), matrixCell.FindProperty("DenominatorText")!.ClrType);
    }
}
