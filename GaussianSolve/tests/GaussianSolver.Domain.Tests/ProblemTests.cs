using GaussianSolver.Domain.Entities;
using GaussianSolver.Domain.Enums;
using GaussianSolver.Domain.Exceptions;

namespace GaussianSolver.Domain.Tests;

public sealed class ProblemTests
{
    [Fact]
    public void Save_RequiresACompletedRun()
    {
        var problem = new Problem("Example", ProblemInputType.Matrix);
        problem.StartRun(SolverMethod.GaussianElimination).Cancel();

        Assert.Throws<DomainRuleException>(problem.Save);
        Assert.False(problem.IsSaved);
    }

    [Fact]
    public void Save_SucceedsAfterACompletedRun()
    {
        var problem = new Problem("  Example  ", ProblemInputType.Equations);
        problem.StartRun(SolverMethod.GaussJordan).Complete("Unique solution");

        problem.Save();

        Assert.True(problem.IsSaved);
        Assert.Equal("Example", problem.Title);
        Assert.Equal(SolutionRunStatus.Completed, Assert.Single(problem.Runs).Status);
    }

    [Fact]
    public void Run_RejectsChangesAfterTerminalState()
    {
        var run = new Problem("Example", ProblemInputType.Matrix)
            .StartRun(SolverMethod.GaussianElimination);
        run.Fail("Singular matrix");

        Assert.Throws<DomainRuleException>(() => run.Complete("Done"));
    }

    [Fact]
    public void Run_RequiresSequentialStepNumbers()
    {
        var run = new Problem("Example", ProblemInputType.Matrix)
            .StartRun(SolverMethod.GaussJordan);
        var step = new SolutionStep(2, "row-operation", "Scale row", "Normalize the pivot row.");

        Assert.Throws<DomainRuleException>(() => run.AddStep(step));
    }
}
