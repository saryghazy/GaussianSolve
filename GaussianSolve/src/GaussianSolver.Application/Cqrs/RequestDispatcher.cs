namespace GaussianSolver.Application.Cqrs;

/// <summary>Resolves one custom CQRS handler from the application's DI scope.</summary>
public sealed class RequestDispatcher(IServiceProvider services) : IRequestDispatcher
{
    public Task<TResult> SendAsync<TRequest, TResult>(
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : IRequest<TResult>
    {
        ArgumentNullException.ThrowIfNull(request);
        var handlerType = typeof(IRequestHandler<TRequest, TResult>);
        var handler = services.GetService(handlerType)
            ?? throw new InvalidOperationException($"No handler is registered for {typeof(TRequest).Name}.");

        return ((IRequestHandler<TRequest, TResult>)handler).HandleAsync(request, cancellationToken);
    }
}
