# Project status

This is an implementation snapshot, not a claim that every item in the project brief is finished.

## Implemented

- .NET 10 solution with Domain, MathEngine, Application, Infrastructure, Web, and four test projects.
- Exact fraction arithmetic, generic matrices, Gaussian elimination and Gauss-Jordan reduction, solution classification, and recorded row steps.
- Equation lexer, parser, evaluator, and linear-system conversion.
- Bisection, secant, scalar Newton-Raphson, and multivariable Newton-Raphson algorithms with convergence and iteration records.
- Arabic MVC pages for matrix input, linear equations, and nonlinear solving.
- Arabic/English UI switching with remembered language, matching RTL/LTR direction, bilingual result messages, and black/yellow styling.
- Reduced instructional copy in the solver screens while retaining form labels and validation feedback.
- Print-friendly solution output that users can send to the browser's Save as PDF destination.
- Interactive previous/next/show-all/final controls for linear-elimination steps.
- Matrix editor undo and redo.
- Initial EF Core SQL Server model for the eleven requested persistence tables, relationships, indexes, JSON snapshots, and an independent file-deletion outbox table.
- Anonymous browser session tokens with HttpOnly cookies, random token generation, SHA-256 token-hash storage, and session-scoped history reads/deletes.
- Save completed linear/nonlinear results, history list/details pages, ownership-filtered deletion, and a transactional file-deletion outbox row on problem deletion.
- Unit and controller tests for math, domain, application dispatch, persistence model shape, nonlinear MVC workflows, and completed-result save behavior.

## Still required

- Add EF migrations/schema versioning and test the save/history/delete flows against a running SQL Server. The schema is currently created lazily with `EnsureCreated` on first history use.
- Add CQRS commands/queries for history, session expiry cleanup, and integration tests against a database.
- Complete CQRS commands and queries and use the dispatcher in the Web layer.
- Add matrix editing history tests and end-to-end integration coverage.
- Add secure upload validation/storage, actual OCR provider integration, and an explicit OCR review/confirmation workflow.
- Implement PDF export and background file deletion/retry plus temporary-upload cleanup.
- Add the remaining solver configuration, interactive-step, history, details, and export screens; localization, RTL/LTR switching, and theme support.
- Write and verify SRS/UML/database/architecture/API documentation and deployment guidance.

## Verification

- `dotnet build GaussianSolve.slnx --no-restore`: latest local build succeeded with no errors or warnings.
- The current test suite has 60 passing tests. The IntegrationTests project includes eight MVC, save-flow, and persistence-model tests; actual SQL Server, file, and full HTTP end-to-end tests are still outstanding.
