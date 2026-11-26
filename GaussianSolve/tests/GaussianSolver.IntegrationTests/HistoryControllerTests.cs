using GaussianSolver.Application.History;
using GaussianSolver.MathEngine.Expressions;
using GaussianSolver.MathEngine.LinearAlgebra;
using GaussianSolver.MathEngine.Numbers;
using GaussianSolver.Web.Controllers;
using GaussianSolver.Web.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace GaussianSolver.IntegrationTests;

public sealed class HistoryControllerTests
{
    [Fact]
    public async Task MatrixIsPersistedOnlyAfterSuccessfulSolveAndIssuesHttpOnlySessionCookie()
    {
        var history = new InMemoryHistoryService();
        var controller = new HomeController(new GaussianEliminationSolver<Fraction>(FractionNumeric.Instance),
            new LinearEquationSystemParser(), history);
        var context = new DefaultHttpContext();
        controller.ControllerContext = new ControllerContext { HttpContext = context };
        var model = new LinearSolverInputViewModel
        {
            SaveToHistory = true,
            ProblemTitle = "Example",
            Values = [["1", "1", "5"], ["1", "-1", "1"]]
        };

        var result = Assert.IsType<ViewResult>(await controller.Solve(model));
        var returned = Assert.IsType<LinearSolverInputViewModel>(result.Model);

        Assert.NotNull(history.SavedDraft);
        Assert.Equal("Example", history.SavedDraft.Title);
        Assert.Equal("Matrix", history.SavedDraft.InputType);
        Assert.Equal("1", history.SavedDraft.Matrix![0][0].NumeratorText);
        Assert.NotEmpty(history.SavedDraft.Steps);
        Assert.NotNull(returned.SavedProblemId);
        Assert.Contains("gaussian-solver-session", context.Response.Headers.SetCookie.ToString());
        Assert.Contains("httponly", context.Response.Headers.SetCookie.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task InvalidInputIsNotPersistedAsACompletedProblem()
    {
        var history = new InMemoryHistoryService();
        var controller = new HomeController(new GaussianEliminationSolver<Fraction>(FractionNumeric.Instance),
            new LinearEquationSystemParser(), history);
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
        var model = new LinearSolverInputViewModel { SaveToHistory = true, Values = [["not-a-number", "1", "2"], ["1", "1", "3"]] };

        await controller.Solve(model);

        Assert.Null(history.SavedDraft);
        Assert.Null(model.SavedProblemId);
        Assert.NotNull(model.ErrorMessage);
    }

    private sealed class InMemoryHistoryService : IProblemHistoryService
    {
        public CompletedProblemDraft? SavedDraft { get; private set; }

        public Task<HistoryResult<Guid>> SaveCompletedAsync(string? token, CompletedProblemDraft draft, CancellationToken cancellationToken = default)
        {
            SavedDraft = draft;
            return Task.FromResult(new HistoryResult<Guid>("opaque-session-token", Guid.Parse("f56c8d75-97a5-4d1e-a602-2443e23e98bb")));
        }

        public Task<HistoryResult<IReadOnlyList<SavedProblemListItem>>> GetHistoryAsync(string? token, CancellationToken cancellationToken = default) =>
            Task.FromResult(new HistoryResult<IReadOnlyList<SavedProblemListItem>>(token ?? "", []));

        public Task<HistoryResult<SavedProblemDetails?>> GetDetailsAsync(string? token, Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(new HistoryResult<SavedProblemDetails?>(token ?? "", null));

        public Task<bool> DeleteAsync(string token, Guid id, CancellationToken cancellationToken = default) => Task.FromResult(false);
    }
}
