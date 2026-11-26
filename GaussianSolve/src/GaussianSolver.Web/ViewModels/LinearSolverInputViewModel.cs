using GaussianSolver.MathEngine.LinearAlgebra;

namespace GaussianSolver.Web.ViewModels;

public sealed class LinearSolverInputViewModel
{
    public int Rows { get; set; } = 3;
    public int Variables { get; set; } = 3;
    public EliminationForm Form { get; set; } = EliminationForm.RowEchelonForm;
    public List<List<string>> Values { get; set; } =
    [
        ["2", "1", "-1", "8"],
        ["-3", "-1", "2", "-11"],
        ["-2", "1", "2", "-3"]
    ];
    public string? ErrorMessage { get; set; }
    public LinearSolverResultViewModel? Result { get; set; }
    public bool SaveToHistory { get; set; }
    public string ProblemTitle { get; set; } = "Linear system";
    public string? SaveMessage { get; set; }
    public Guid? SavedProblemId { get; set; }
}

public sealed class EquationSolverInputViewModel
{
    public string Equations { get; set; } = "x + y = 5\nx - y = 1";
    public EliminationForm Form { get; set; } = EliminationForm.RowEchelonForm;
    public string? ErrorMessage { get; set; }
    public LinearSolverResultViewModel? Result { get; set; }
    public bool SaveToHistory { get; set; }
    public string ProblemTitle { get; set; } = "Linear equations";
    public string? SaveMessage { get; set; }
    public Guid? SavedProblemId { get; set; }
}

public sealed class LinearSolverResultViewModel
{
    public required string Classification { get; init; }
    public required string Method { get; init; }
    public required string ClassificationArabic { get; init; }
    public required string ClassificationEnglish { get; init; }
    public required string MethodArabic { get; init; }
    public required string MethodEnglish { get; init; }
    public required IReadOnlyList<string> PivotVariables { get; init; }
    public required IReadOnlyList<string> FreeVariables { get; init; }
    public required IReadOnlyList<string> VariableExpressions { get; init; }
    public required IReadOnlyList<LinearSolverStepViewModel> Steps { get; init; }
}

public sealed class LinearSolverStepViewModel
{
    public required int Number { get; init; }
    public required string Operation { get; init; }
    public required string Explanation { get; init; }
    public required string Matrix { get; init; }
}

public sealed class NonlinearSolverInputViewModel
{
    public string Equations { get; set; } = "x^2 - 2 = 0";
    public string Method { get; set; } = "Newton";
    public string InitialGuess { get; set; } = "1";
    public string SecondGuess { get; set; } = "2";
    public string InitialValues { get; set; } = "1, 1";
    public double Tolerance { get; set; } = 1e-8;
    public int MaximumIterations { get; set; } = 100;
    public string? ErrorMessage { get; set; }
    public NonlinearSolverResultViewModel? Result { get; set; }
    public bool SaveToHistory { get; set; }
    public string ProblemTitle { get; set; } = "Nonlinear equations";
    public string? SaveMessage { get; set; }
    public Guid? SavedProblemId { get; set; }
}

public sealed class NonlinearSolverResultViewModel
{
    public required string Status { get; init; }
    public required string StatusArabic { get; init; }
    public required string StatusEnglish { get; init; }
    public required string Estimate { get; init; }
    public required string Residual { get; init; }
    public required string ErrorEstimate { get; init; }
    public required IReadOnlyList<NonlinearIterationViewModel> Iterations { get; init; }
}

public sealed class NonlinearIterationViewModel
{
    public required int Number { get; init; }
    public required string Estimate { get; init; }
    public required string Residual { get; init; }
    public required string ErrorEstimate { get; init; }
    public required string Description { get; init; }
    public required string DescriptionArabic { get; init; }
    public required string DescriptionEnglish { get; init; }
}

public sealed class ProblemHistoryViewModel
{
    public IReadOnlyList<GaussianSolver.Application.History.SavedProblemListItem> Problems { get; set; } = [];
    public string? ErrorMessage { get; set; }
}

public sealed class ProblemDetailsViewModel
{
    public required GaussianSolver.Application.History.SavedProblemDetails Problem { get; init; }
    public string? ErrorMessage { get; set; }
}
