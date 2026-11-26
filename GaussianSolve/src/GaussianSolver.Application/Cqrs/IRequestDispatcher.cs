namespace GaussianSolver.Application.Cqrs;

public interface IRequestDispatcher
{
    Task<TResult> SendAsync<TRequest, TResult>(
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : IRequest<TResult>;
}
