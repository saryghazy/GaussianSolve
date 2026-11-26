using GaussianSolver.MathEngine.Expressions;
using GaussianSolver.MathEngine.LinearAlgebra;
using GaussianSolver.MathEngine.Numbers;
using GaussianSolver.Web.Controllers;
using GaussianSolver.Web.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace GaussianSolver.IntegrationTests;

public sealed class NonlinearControllerTests
{
    private static HomeController CreateController() => new(
        new GaussianEliminationSolver<Fraction>(FractionNumeric.Instance),
        new LinearEquationSystemParser());

    [Fact]
    public async Task NewtonPageSolvesSingleVariableEquationAndShowsIterations()
    {
        var model = new NonlinearSolverInputViewModel
        {
            Equations = "x^2 = 2",
            Method = "Newton",
            InitialGuess = "1"
        };

        var result = Assert.IsType<ViewResult>(await CreateController().SolveNonlinear(model));
        var solved = Assert.IsType<NonlinearSolverInputViewModel>(result.Model);

        Assert.Null(solved.ErrorMessage);
        Assert.NotNull(solved.Result);
        Assert.Contains("1.414", solved.Result.Estimate);
        Assert.Equal("تقارب", solved.Result.Status);
        Assert.NotEmpty(solved.Result.Iterations);
    }

    [Fact]
    public async Task MultivariableNewtonSolvesSquareSystem()
    {
        var model = new NonlinearSolverInputViewModel
        {
            Equations = "x^2 + y^2 = 5\nx - y = 1",
            Method = "MultivariableNewton",
            InitialValues = "1, 1"
        };

        var result = Assert.IsType<ViewResult>(await CreateController().SolveNonlinear(model));
        var solved = Assert.IsType<NonlinearSolverInputViewModel>(result.Model);

        Assert.Null(solved.ErrorMessage);
        Assert.NotNull(solved.Result);
        Assert.Equal("تقارب", solved.Result.Status);
        Assert.Contains("x ≈ 2", solved.Result.Estimate);
        Assert.Contains("y ≈ 1", solved.Result.Estimate);
    }

    [Fact]
    public async Task BisectionRejectsIntervalWithoutSignChange()
    {
        var model = new NonlinearSolverInputViewModel
        {
            Equations = "x^2 + 1 = 0",
            Method = "Bisection",
            InitialGuess = "0",
            SecondGuess = "2"
        };

        var result = Assert.IsType<ViewResult>(await CreateController().SolveNonlinear(model));
        var solved = Assert.IsType<NonlinearSolverInputViewModel>(result.Model);

        Assert.Null(solved.Result);
        Assert.Contains("opposite signs", solved.ErrorMessage);
    }

    [Fact]
    public async Task EnglishCookieLocalizesNumericalResult()
    {
        var controller = CreateController();
        var context = new DefaultHttpContext();
        context.Request.Headers.Cookie = "gaussian-solver-language=en";
        controller.ControllerContext = new ControllerContext { HttpContext = context };
        var model = new NonlinearSolverInputViewModel { Equations = "x^2 = 2", Method = "Newton", InitialGuess = "1" };

        var result = Assert.IsType<ViewResult>(await controller.SolveNonlinear(model));
        var solved = Assert.IsType<NonlinearSolverInputViewModel>(result.Model);

        Assert.Equal("Converged", solved.Result!.Status);
        Assert.Equal("تقارب", solved.Result.StatusArabic);
        Assert.Contains("x ≈", solved.Result.Estimate);
    }

    [Fact]
    public async Task LinearResultCarriesBothLanguageLabels()
    {
        var controller = CreateController();
        var context = new DefaultHttpContext();
        context.Request.Headers.Cookie = "gaussian-solver-language=en";
        controller.ControllerContext = new ControllerContext { HttpContext = context };
        var model = new LinearSolverInputViewModel
        {
            Rows = 2,
            Variables = 2,
            Values = [["1", "1", "5"], ["1", "-1", "1"]]
        };

        var result = Assert.IsType<ViewResult>(await controller.Solve(model));
        var solved = Assert.IsType<LinearSolverInputViewModel>(result.Model);

        Assert.Equal("Unique solution", solved.Result!.Classification);
        Assert.Equal("حل وحيد", solved.Result.ClassificationArabic);
        Assert.Equal("Gaussian elimination (REF)", solved.Result.MethodEnglish);
    }
}
