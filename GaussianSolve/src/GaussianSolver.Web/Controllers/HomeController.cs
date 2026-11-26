using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using GaussianSolver.Application.History;
using GaussianSolver.MathEngine.LinearAlgebra;
using GaussianSolver.MathEngine.Matrices;
using GaussianSolver.MathEngine.Numbers;
using GaussianSolver.MathEngine.Expressions;
using GaussianSolver.MathEngine.Numerical;
using GaussianSolver.Web.Models;
using GaussianSolver.Web.ViewModels;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace GaussianSolver.Web.Controllers;

public class HomeController : Controller
{
    private static bool IsEnglish => true;

    private readonly GaussianEliminationSolver<Fraction> _solver;
    private readonly LinearEquationSystemParser _equationSystemParser;
    private readonly EquationParser _equationParser = new();
    private readonly ExpressionEvaluator _expressionEvaluator = new();
    private readonly IProblemHistoryService? _historyService;
    private readonly IWebHostEnvironment? _environment;
    private const long MaxPdfLength = 20 * 1024 * 1024;

    public HomeController(
        GaussianEliminationSolver<Fraction> solver,
        LinearEquationSystemParser equationSystemParser,
        IProblemHistoryService? historyService = null,
        IWebHostEnvironment? environment = null)
    {
        _solver = solver;
        _equationSystemParser = equationSystemParser;
        _historyService = historyService;
        _environment = environment;
    }

    public IActionResult Index()
    {
        return View(new LinearSolverInputViewModel { ProblemTitle = "Linear system" });
    }

    [HttpGet]
    public IActionResult Dashboard() => View();

    [HttpGet]
    public IActionResult NewProblem() => View();

    [HttpGet]
    public IActionResult MethodGuide() => View();

    [HttpGet]
    public IActionResult Settings() => View();

    [HttpGet]
    public IActionResult UploadPdf() => View(new PdfImportViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxPdfLength)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxPdfLength)]
    public async Task<IActionResult> UploadPdf(IFormFile? file)
    {
        var model = new PdfImportViewModel();
        if (file is null || file.Length == 0)
        {
            model.ErrorMessage = "Choose a PDF file to upload.";
            return View(model);
        }
        if (file.Length > MaxPdfLength)
        {
            model.ErrorMessage = "The PDF exceeds the 20 MB upload limit.";
            return View(model);
        }
        if (!string.Equals(Path.GetExtension(file.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
        {
            model.ErrorMessage = "Only PDF files are supported.";
            return View(model);
        }

        byte[] bytes;
        await using (var buffer = new MemoryStream())
        {
            await file.CopyToAsync(buffer, HttpContext.RequestAborted);
            bytes = buffer.ToArray();
        }
        if (bytes.Length < 5 || !bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8))
        {
            model.ErrorMessage = "This file is not a valid PDF document.";
            return View(model);
        }

        try
        {
            using var document = PdfDocument.Open(bytes);
            var extractedText = string.Join(Environment.NewLine + Environment.NewLine,
                document.GetPages().Select(page => ContentOrderTextExtractor.GetText(page, true))).Trim();
            var id = Guid.NewGuid();
            var directory = PdfImportDirectory;
            Directory.CreateDirectory(directory);
            RemoveExpiredPdfImports(directory);
            var safeName = Path.GetFileName(file.FileName);
            if (safeName.Length > 255) safeName = safeName[^255..];
            await System.IO.File.WriteAllBytesAsync(PdfPath(id), bytes, HttpContext.RequestAborted);
            var manifest = new PdfImportManifest(safeName, document.NumberOfPages, extractedText, DateTime.UtcNow);
            await System.IO.File.WriteAllTextAsync(ManifestPath(id), JsonSerializer.Serialize(manifest), HttpContext.RequestAborted);
            return RedirectToAction(nameof(ReviewPdf), new { id });
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return new EmptyResult();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            model.ErrorMessage = "The PDF could not be opened. Check that it is not damaged or password protected.";
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> ReviewPdf(Guid id)
    {
        var manifest = await ReadPdfManifestAsync(id, HttpContext.RequestAborted);
        if (manifest is null) return NotFound();
        return View(new PdfImportViewModel
        {
            Id = id.ToString("N"), FileName = manifest.FileName,
            PageCount = manifest.PageCount, ExtractedText = manifest.ExtractedText
        });
    }

    [HttpGet]
    public IActionResult UploadedPdf(Guid id)
    {
        var path = PdfPath(id);
        if (!System.IO.File.Exists(path)) return NotFound();
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.ContentDisposition = "inline";
        return PhysicalFile(path, "application/pdf", enableRangeProcessing: true);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Solve(LinearSolverInputViewModel model)
    {
        if (model.Rows is < 1 or > 10 || model.Variables is < 1 or > 10)
        {
            model.ErrorMessage = "Rows and variables must be between 1 and 10.";
            return View("Index", model);
        }

        if (model.Values is null || model.Values.Count != model.Rows
            || model.Values.Any(row => row is null || row.Count != model.Variables + 1))
        {
            model.ErrorMessage = "Matrix dimensions do not match the selected row and variable counts.";
            return View("Index", model);
        }

        if (!Enum.IsDefined(model.Form))
        {
            model.ErrorMessage = "Select a valid solver method.";
            model.Form = EliminationForm.RowEchelonForm;
            return View("Index", model);
        }

        try
        {
            var values = new Fraction[model.Rows, model.Variables + 1];
            for (var row = 0; row < model.Rows; row++)
            for (var column = 0; column <= model.Variables; column++)
                values[row, column] = Fraction.Parse(model.Values[row][column]);

            var solution = _solver.Solve(
                new Matrix<Fraction>(values, FractionNumeric.Instance), model.Form);
            model.Result = CreateResult(solution,
                Enumerable.Range(1, model.Variables).Select(index => $"x{index}").ToArray(), model.Form, IsEnglish);
            if (model.SaveToHistory)
                await SaveProblemAsync(model, new CompletedProblemDraft(
                    model.ProblemTitle, "Matrix", model.Result.Method, model.Result.Classification,
                    JsonSerializer.Serialize(model.Result), [], Enumerable.Range(1, model.Variables).Select(i => $"x{i}").ToArray(),
                    Enumerable.Range(0, model.Rows).Select(row => (IReadOnlyList<MatrixCellDraft>)Enumerable.Range(0, model.Variables + 1)
                        .Select(column => new MatrixCellDraft(values[row, column].Numerator.ToString(CultureInfo.InvariantCulture),
                            values[row, column].Denominator.ToString(CultureInfo.InvariantCulture))).ToArray()).ToArray(),
                    ToStepDrafts(solution.Steps), []));
        }
        catch (Exception exception) when (exception is FormatException or DivideByZeroException or OverflowException)
        {
            model.ErrorMessage = $"{"Check the entered values"}: {exception.Message}";
        }

        return View("Index", model);
    }

    public IActionResult Equations() => View(new EquationSolverInputViewModel
    { ProblemTitle = "Linear equations" });

    public IActionResult Nonlinear() => View(new NonlinearSolverInputViewModel
    { ProblemTitle = "Nonlinear equations" });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SolveNonlinear(NonlinearSolverInputViewModel model)
    {
        var methods = new[] { "Bisection", "Secant", "Newton", "MultivariableNewton" };
        if (!methods.Contains(model.Method, StringComparer.Ordinal))
        {
            model.ErrorMessage = "Select a valid solver method.";
            return View("Nonlinear", model);
        }

        try
        {
            var equationLines = model.Equations.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (equationLines.Length == 0) throw new ArgumentException("Enter at least one equation.");
            var equations = equationLines.Select(_equationParser.Parse).ToArray();
            var names = equations.SelectMany(_expressionEvaluator.GetVariables).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
            if (names.Length == 0) throw new ArgumentException("Each equation must contain at least one variable.");
            var options = new NonlinearSolverOptions(model.Tolerance, model.MaximumIterations);
            options.Validate();
            if (model.MaximumIterations > 10_000) throw new ArgumentOutOfRangeException(nameof(model.MaximumIterations), "The maximum allowed is 10,000 iterations.");

            if (model.Method == "MultivariableNewton")
            {
                if (equations.Length != names.Length) throw new ArgumentException("Multivariable Newton requires the same number of equations and variables.");
                var starts = model.InitialValues.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(ParseFiniteNumber).ToArray();
                if (starts.Length != names.Length) throw new ArgumentException($"Enter {names.Length} initial values in this order: {string.Join(", ", names)}.");
                var functions = equations.Select(equation => (Func<IReadOnlyList<double>, double>)(values =>
                {
                    var map = names.Select((name, index) => (name, values[index])).ToDictionary(pair => pair.name, pair => pair.Item2, StringComparer.Ordinal);
                    return _expressionEvaluator.EvaluateResidual(equation, map);
                })).ToArray();
                var result = new MultivariableNewtonRaphsonSolver().Solve(functions, starts, options);
                model.Result = new NonlinearSolverResultViewModel
                {
                    Status = LocalizeStatus(result.Status),
                    StatusArabic = StatusArabic(result.Status),
                    StatusEnglish = result.Status.ToString(),
                    Estimate = string.Join("; ", names.Select((name, index) => $"{name} ≈ {result.Estimate[index]:G12}")),
                    Residual = result.ResidualNorm.ToString("G6"), ErrorEstimate = result.ErrorEstimate.ToString("G6"),
                    Iterations = result.Iterations.Select(item => new NonlinearIterationViewModel
                    { Number = item.Number, Estimate = string.Join(", ", item.Estimate.Select(value => value.ToString("G8"))), Residual = item.ResidualNorm.ToString("G6"), ErrorEstimate = item.ErrorEstimate.ToString("G6"), Description = IsEnglish ? item.Description : IterationArabic(item.Description), DescriptionArabic = IterationArabic(item.Description), DescriptionEnglish = item.Description }).ToArray()
                };
                if (model.SaveToHistory)
                    await SaveProblemAsync(model, new CompletedProblemDraft(
                        model.ProblemTitle, "Equations", model.Method, model.Result.Status,
                        JsonSerializer.Serialize(model.Result), equationLines, names, null, [],
                        result.Iterations.Select(item => new SolutionIterationDraft(item.Number,
                            JsonSerializer.Serialize(item.Estimate), item.ResidualNorm, item.ErrorEstimate, item.Description)).ToArray()));
                return View("Nonlinear", model);
            }

            if (equations.Length != 1 || names.Length != 1)
                throw new ArgumentException("Single-equation methods require one equation with one variable. Use multivariable Newton for systems.");
            var residualExpression = equations[0].ToResidualExpression();
            double Function(double x) => _expressionEvaluator.Evaluate(residualExpression, new Dictionary<string, double> { [names[0]] = x });
            var first = ParseFiniteNumber(model.InitialGuess);
            var resultScalar = model.Method switch
            {
                "Bisection" => new BisectionSolver().Solve(Function, first, ParseFiniteNumber(model.SecondGuess), options),
                "Secant" => new SecantSolver().Solve(Function, first, ParseFiniteNumber(model.SecondGuess), options),
                "Newton" => new NewtonRaphsonSolver().Solve(Function,
                    x => (Function(x + 1e-6 * Math.Max(1d, Math.Abs(x))) - Function(x - 1e-6 * Math.Max(1d, Math.Abs(x)))) / (2e-6 * Math.Max(1d, Math.Abs(x))), first, options),
                _ => throw new ArgumentException("The selected solver method is not supported.")
            };
            model.Result = new NonlinearSolverResultViewModel
            {
                Status = LocalizeStatus(resultScalar.Status), Estimate = $"{names[0]} ≈ {resultScalar.Estimate:G12}",
                StatusArabic = StatusArabic(resultScalar.Status),
                StatusEnglish = resultScalar.Status.ToString(),
                Residual = resultScalar.Residual.ToString("G6"), ErrorEstimate = resultScalar.ErrorEstimate.ToString("G6"),
                Iterations = resultScalar.Iterations.Select(item => new NonlinearIterationViewModel
                { Number = item.Number, Estimate = item.Estimate.ToString("G10"), Residual = Math.Abs(item.FunctionValue).ToString("G6"), ErrorEstimate = item.ErrorEstimate.ToString("G6"), Description = IsEnglish ? item.Description : IterationArabic(item.Description), DescriptionArabic = IterationArabic(item.Description), DescriptionEnglish = item.Description }).ToArray()
            };
            if (model.SaveToHistory)
                await SaveProblemAsync(model, new CompletedProblemDraft(
                    model.ProblemTitle, "Equations", model.Method, model.Result.Status,
                    JsonSerializer.Serialize(model.Result), equationLines, names, null, [],
                    resultScalar.Iterations.Select(item => new SolutionIterationDraft(item.Number,
                        JsonSerializer.Serialize(item.Estimate), Math.Abs(item.FunctionValue), item.ErrorEstimate, item.Description)).ToArray()));
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException or ArithmeticException or KeyNotFoundException or OverflowException)
        {
            model.ErrorMessage = $"{"Unable to solve"}: {exception.Message}";
        }

        return View("Nonlinear", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SolveEquations(EquationSolverInputViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Equations))
        {
            model.ErrorMessage = "Enter at least one equation.";
            return View("Equations", model);
        }

        if (!Enum.IsDefined(model.Form))
        {
            model.ErrorMessage = "Select a valid solver method.";
            model.Form = EliminationForm.RowEchelonForm;
            return View("Equations", model);
        }

        try
        {
            var equations = model.Equations.Split(["\r\n", "\n"], StringSplitOptions.None);
            var parsed = _equationSystemParser.Parse(equations);
            var solution = _solver.Solve(parsed.AugmentedMatrix, model.Form);
            model.Result = CreateResult(solution, parsed.Variables, model.Form, IsEnglish);
            if (model.SaveToHistory)
                await SaveProblemAsync(model, new CompletedProblemDraft(
                    model.ProblemTitle, "Equations", model.Result.Method, model.Result.Classification,
                    JsonSerializer.Serialize(model.Result), equations, parsed.Variables,
                    null, ToStepDrafts(solution.Steps), []));
        }
        catch (Exception exception) when (exception is FormatException or DivideByZeroException or ArgumentException)
        {
            model.ErrorMessage = $"{"Check the entered equations"}: {exception.Message}";
        }

        return View("Equations", model);
    }

    [HttpGet]
    public async Task<IActionResult> History()
    {
        var model = new ProblemHistoryViewModel();
        if (_historyService is null)
        {
            model.ErrorMessage = "History is unavailable.";
            return View(model);
        }

        try
        {
            var history = await _historyService.GetHistoryAsync(SessionToken, HttpContext.RequestAborted);
            SetSessionCookie(history.SessionToken);
            model.Problems = history.Value;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            model.ErrorMessage = "Could not connect to the database. Start SQL Server and try again.";
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return new EmptyResult();
        }
        catch (OperationCanceledException)
        {
            model.ErrorMessage = "The history request was canceled before it completed. Try again.";
        }
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Problem(Guid id)
    {
        if (_historyService is null) return NotFound();
        try
        {
            var result = await _historyService.GetDetailsAsync(SessionToken, id, HttpContext.RequestAborted);
            SetSessionCookie(result.SessionToken);
            return result.Value is null ? NotFound() : View(new ProblemDetailsViewModel { Problem = result.Value });
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return View("History", new ProblemHistoryViewModel
            { ErrorMessage = "Could not connect to the database. Start SQL Server and try again." });
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return new EmptyResult();
        }
        catch (OperationCanceledException)
        {
            return View("History", new ProblemHistoryViewModel
            { ErrorMessage = "The problem request was canceled before it completed. Try again." });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProblem(Guid id)
    {
        if (_historyService is null || string.IsNullOrWhiteSpace(SessionToken)) return NotFound();
        try
        {
            var deleted = await _historyService.DeleteAsync(SessionToken!, id, HttpContext.RequestAborted);
            return deleted ? RedirectToAction(nameof(History)) : NotFound();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return RedirectToAction(nameof(History));
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return new EmptyResult();
        }
        catch (OperationCanceledException)
        {
            return RedirectToAction(nameof(History));
        }
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    private static string FormatExpression(LinearSolution<Fraction> solution, int variableIndex)
    {
        var terms = new List<string>();
        var constant = solution.ParticularSolution[variableIndex];
        if (constant != Fraction.Zero) terms.Add(constant.ToString());

        for (var parameterIndex = 0; parameterIndex < solution.NullspaceBasis.Count; parameterIndex++)
        {
            var coefficient = solution.NullspaceBasis[parameterIndex][variableIndex];
            if (coefficient == Fraction.Zero) continue;

            var parameter = $"t{parameterIndex + 1}";
            var magnitude = coefficient.Numerator.Sign < 0 ? -coefficient : coefficient;
            var term = magnitude == Fraction.One ? parameter : $"{magnitude}·{parameter}";
            if (terms.Count == 0)
                terms.Add(coefficient.Numerator.Sign < 0 ? $"−{term}" : term);
            else
                terms.Add(coefficient.Numerator.Sign < 0 ? $"− {term}" : $"+ {term}");
        }

        return terms.Count == 0 ? "0" : string.Join(" ", terms);
    }

    private string PdfImportDirectory => Path.Combine(
        _environment?.ContentRootPath ?? AppContext.BaseDirectory, "App_Data", "PdfImports");

    private string PdfPath(Guid id) => Path.Combine(PdfImportDirectory, $"{id:N}.pdf");

    private string ManifestPath(Guid id) => Path.Combine(PdfImportDirectory, $"{id:N}.json");

    private async Task<PdfImportManifest?> ReadPdfManifestAsync(Guid id, CancellationToken cancellationToken)
    {
        var path = ManifestPath(id);
        if (!System.IO.File.Exists(path)) return null;
        try
        {
            var json = await System.IO.File.ReadAllTextAsync(path, cancellationToken);
            return JsonSerializer.Deserialize<PdfImportManifest>(json);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or JsonException)
        {
            return null;
        }
    }

    private static void RemoveExpiredPdfImports(string directory)
    {
        var cutoff = DateTime.UtcNow.AddDays(-1);
        foreach (var pdfPath in Directory.EnumerateFiles(directory, "*.pdf"))
        {
            try
            {
                if (System.IO.File.GetLastWriteTimeUtc(pdfPath) >= cutoff) continue;
                System.IO.File.Delete(pdfPath);
                System.IO.File.Delete(Path.ChangeExtension(pdfPath, ".json"));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private string? SessionToken => ControllerContext?.HttpContext?.Request?.Cookies["gaussian-solver-session"];

    private void SetSessionCookie(string token) => Response.Cookies.Append("gaussian-solver-session", token, new CookieOptions
    {
        HttpOnly = true,
        Secure = Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        IsEssential = true,
        Expires = DateTimeOffset.UtcNow.AddDays(180)
    });

    private async Task SaveProblemAsync(object model, CompletedProblemDraft draft)
    {
        var target = model switch
        {
            LinearSolverInputViewModel matrix => (matrix.ProblemTitle, (Action<Guid>)(id => matrix.SavedProblemId = id), (Action<string>)(message => matrix.SaveMessage = message)),
            EquationSolverInputViewModel equations => (equations.ProblemTitle, (Action<Guid>)(id => equations.SavedProblemId = id), (Action<string>)(message => equations.SaveMessage = message)),
            NonlinearSolverInputViewModel nonlinear => (nonlinear.ProblemTitle, (Action<Guid>)(id => nonlinear.SavedProblemId = id), (Action<string>)(message => nonlinear.SaveMessage = message)),
            _ => throw new ArgumentOutOfRangeException(nameof(model))
        };
        if (_historyService is null)
        {
            target.Item3("Problem history is unavailable.");
            return;
        }
        if (string.IsNullOrWhiteSpace(target.ProblemTitle) || target.ProblemTitle.Trim().Length > 200)
        {
            target.Item3("Enter a title between 1 and 200 characters.");
            return;
        }

        try
        {
            var result = await _historyService.SaveCompletedAsync(
                ControllerContext?.HttpContext?.Request?.Cookies["gaussian-solver-session"],
                draft with { Title = target.ProblemTitle }, HttpContext.RequestAborted);
            target.Item2(result.Value);
            Response.Cookies.Append("gaussian-solver-session", result.SessionToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                IsEssential = true,
                Expires = DateTimeOffset.UtcNow.AddDays(180)
            });
            target.Item3("Solution saved to history.");
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            // The browser disconnected while the optional history write was in flight.
        }
        catch (OperationCanceledException)
        {
            target.Item3("Saving to history was canceled. The calculated result is still available.");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            target.Item3("Save failed. Make sure SQL Server is available.");
        }
    }

    private static IReadOnlyList<SolutionStepDraft> ToStepDrafts(IEnumerable<EliminationStep<Fraction>> steps) =>
        steps.Select(step => new SolutionStepDraft(
            step.Number, step.Operation.ToString(), step.Description, step.Explanation,
            step.AffectedRows,
            JsonSerializer.Serialize(Enumerable.Range(0, step.MatrixSnapshot.RowCount)
                .Select(row => Enumerable.Range(0, step.MatrixSnapshot.ColumnCount)
                    .Select(column => step.MatrixSnapshot[row, column].ToString()).ToArray()).ToArray())))
            .ToArray();

    private static string IterationArabic(string text)
    {
        if (text.StartsWith("Halve [", StringComparison.Ordinal)) return "احسبي منتصف المجال الحالي وقيّمي الدالة عنده.";
        if (text.StartsWith("Use the secant", StringComparison.Ordinal)) return "استخدمي القاطع المار بآخر تقديرين لحساب التقدير التالي.";
        if (text.StartsWith("Apply xₙ₊₁", StringComparison.Ordinal)) return "طبّقي صيغة نيوتن–رافسون لحساب التقدير التالي.";
        if (text.StartsWith("Solve J(x)", StringComparison.Ordinal)) return "احسبي تصحيح نيوتن باستخدام مصفوفة يعقوبي ثم حدّثي التقدير.";
        return text;
    }

    private string LocalizeStatus(NonlinearConvergenceStatus status) => !IsEnglish ? status switch
    {
        NonlinearConvergenceStatus.Converged => "تقارب",
        NonlinearConvergenceStatus.MaximumIterationsReached => "تم بلوغ الحد الأقصى للتكرارات",
        NonlinearConvergenceStatus.ZeroDerivative => "المشتقة تساوي صفرًا",
        NonlinearConvergenceStatus.ZeroSecantDenominator => "مقام القاطع يساوي صفرًا",
        NonlinearConvergenceStatus.SingularJacobian => "مصفوفة يعقوبي مفردة",
        NonlinearConvergenceStatus.NoProgress => "لا يوجد تقدم",
        NonlinearConvergenceStatus.NumericalInstability => "عدم استقرار عددي",
        _ => status.ToString()
    } : status.ToString();

    private static string StatusArabic(NonlinearConvergenceStatus status) => status switch
    {
        NonlinearConvergenceStatus.Converged => "تقارب",
        NonlinearConvergenceStatus.MaximumIterationsReached => "تم بلوغ الحد الأقصى للتكرارات",
        NonlinearConvergenceStatus.ZeroDerivative => "المشتقة تساوي صفرًا",
        NonlinearConvergenceStatus.ZeroSecantDenominator => "مقام القاطع يساوي صفرًا",
        NonlinearConvergenceStatus.SingularJacobian => "مصفوفة يعقوبي مفردة",
        NonlinearConvergenceStatus.NoProgress => "لا يوجد تقدم",
        NonlinearConvergenceStatus.NumericalInstability => "عدم استقرار عددي",
        _ => status.ToString()
    };

    private double ParseFiniteNumber(string text)
    {
        var value = double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        if (!double.IsFinite(value)) throw new FormatException("Enter a finite numeric value.");
        return value;
    }

    private static LinearSolverResultViewModel CreateResult(
        LinearSolution<Fraction> solution,
        IReadOnlyList<string> variableNames,
        EliminationForm form,
        bool english) => new()
        {
            Classification = english ? ClassificationEnglish(solution.Kind) : ClassificationArabic(solution.Kind),
            ClassificationArabic = ClassificationArabic(solution.Kind),
            ClassificationEnglish = ClassificationEnglish(solution.Kind),
            Method = english ? MethodEnglish(form) : MethodArabic(form),
            MethodArabic = MethodArabic(form),
            MethodEnglish = MethodEnglish(form),
            PivotVariables = solution.PivotVariables.Select(index => variableNames[index]).ToArray(),
            FreeVariables = solution.FreeVariables.Select(index => variableNames[index]).ToArray(),
            VariableExpressions = solution.Kind == LinearSolutionKind.None
                ? []
                : Enumerable.Range(0, variableNames.Count)
                    .Select(index => $"{variableNames[index]} = {FormatExpression(solution, index)}")
                    .ToArray(),
            Steps = solution.Steps.Select(step => new LinearSolverStepViewModel
            {
                Number = step.Number,
                Operation = step.Description,
                Explanation = english ? step.Explanation : step.Operation switch
                {
                    RowOperationKind.SwapRows => "بدّلي الصفوف لنقل أكبر محور متاح إلى موضعه في هذا العمود.",
                    RowOperationKind.AddRowMultiple when step.Description.Contains("R", StringComparison.Ordinal)
                        => "استخدمي عملية صفية لإزالة العنصر بالنسبة إلى المحور.",
                    RowOperationKind.ScaleRow => "اضربي صف المحور في قيمة تجعل عنصر المحور يساوي واحدًا.",
                    _ => step.Explanation
                },
                Matrix = step.MatrixSnapshot.ToString()
            }).ToArray()
        };

    private static string ClassificationArabic(LinearSolutionKind kind) => kind switch
    {
        LinearSolutionKind.Unique => "حل وحيد",
        LinearSolutionKind.None => "لا يوجد حل",
        LinearSolutionKind.Infinite => "حلول لا نهائية",
        _ => throw new InvalidOperationException("تصنيف حل غير معروف.")
    };

    private static string ClassificationEnglish(LinearSolutionKind kind) => kind switch
    {
        LinearSolutionKind.Unique => "Unique solution",
        LinearSolutionKind.None => "No solution",
        LinearSolutionKind.Infinite => "Infinite solutions",
        _ => throw new InvalidOperationException("Unknown solution classification.")
    };

    private static string MethodArabic(EliminationForm form) => form == EliminationForm.RowEchelonForm
        ? "الحذف الغاوسي (REF)" : "غاوس–جوردان (RREF)";

    private static string MethodEnglish(EliminationForm form) => form == EliminationForm.RowEchelonForm
        ? "Gaussian elimination (REF)" : "Gauss–Jordan (RREF)";
}
