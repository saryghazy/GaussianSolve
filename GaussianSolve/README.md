# Gaussian Solver

This repository is an in-progress .NET 10 implementation of Gaussian Solver. The MVC app supports matrix and linear-equation input wired to exact Gaussian/Gauss-Jordan solving, including solution classification and row-operation steps. The matrix editor has undo/redo. A nonlinear-solving page exposes bisection, secant, single-variable Newton, and multivariable Newton with tolerances, starting values, convergence status, and iteration history. The interface switches between Arabic/RTL and English/LTR and uses a black/yellow theme. Completed results can be saved to an anonymous browser session; history, details, and ownership-checked deletion are implemented. The session token is random, held in an HttpOnly cookie, and stored in the database only as a SHA-256 hash. EF Core creates the SQL Server schema on first history use. Solutions have a print-friendly view that can be saved as PDF from the browser print dialog. Database migrations and live SQL Server verification remain outstanding. OCR, upload workflow, background deletion processing, direct PDF generation, CQRS history handlers, and remaining UI work are still to be built.

## Open the project

Open **`GaussianSolve.slnx`** from this repository root in Visual Studio. It includes all five source projects and all four test projects. The old `GaussianSolve/` folder is the original Console `Hello, World!` starter and is not part of the active solution.

The MVC application is `src/GaussianSolver.Web/`. Its entry point is `Program.cs`; MVC controllers are in `Controllers/`, Razor pages are in `Views/`, and static CSS/JavaScript plus the Bootstrap assets are in `wwwroot/`.

The linear solver accepts an augmented matrix or a set of linear equations and returns a unique/no/infinite classification, pivot and free variable indexes, a particular solution, a nullspace basis for infinite solutions, and a snapshot for each row operation. Fraction calculations remain exact; floating-point callers can supply a zero tolerance. Nonlinear engine methods return convergence status, residual, error estimate, and iteration records. The current linear workflow is exposed through a responsive Arabic interface.

## Prerequisites

- .NET SDK 10.0.404 (pinned by `global.json`)
- SQL Server will be needed when persistence is implemented.

## Build

From this directory, run:

```powershell
dotnet --version
dotnet restore GaussianSolve.slnx
dotnet build GaussianSolve.slnx --no-restore
```

## Run the MVC application

```powershell
dotnet run --project src/GaussianSolver.Web/GaussianSolver.Web.csproj
```

The Web project uses ASP.NET Core's built-in dependency injection container. MVC services are registered in `Program.cs`; application and infrastructure services will be registered as their use cases and adapters are introduced.

## Solution layout

```text
src/
  GaussianSolver.Domain/          Business entities and rules
  GaussianSolver.MathEngine/      Independent mathematical algorithms
  GaussianSolver.Application/     Use cases, CQRS, and application contracts
  GaussianSolver.Infrastructure/  Persistence and external adapters
  GaussianSolver.Web/             ASP.NET Core MVC application
tests/
  GaussianSolver.Domain.Tests/
  GaussianSolver.MathEngine.Tests/
  GaussianSolver.Application.Tests/
  GaussianSolver.IntegrationTests/
docs/
  SRS/ UML/ Database/ Architecture/ API/
```
