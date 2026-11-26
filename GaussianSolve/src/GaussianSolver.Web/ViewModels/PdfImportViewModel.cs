using GaussianSolver.MathEngine.LinearAlgebra;

namespace GaussianSolver.Web.ViewModels;

public sealed class PdfImportViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public int PageCount { get; set; }
    public string ExtractedText { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public EliminationForm Form { get; set; } = EliminationForm.RowEchelonForm;
}

internal sealed record PdfImportManifest(string FileName, int PageCount, string ExtractedText, DateTime UploadedAtUtc);
