using GaussianSolver.Application.Cqrs;

namespace GaussianSolver.Application.Tests;

public sealed class RequestDispatcherTests
{
    [Fact]
    public async Task SendAsync_UsesTheHandlerResolvedFromItsScope()
    {
        var handler = new AddHandler();
        var dispatcher = new RequestDispatcher(new SingleServiceProvider(handler));

        var result = await dispatcher.SendAsync<AddRequest, int>(new AddRequest(4, 7));

        Assert.Equal(11, result);
    }

    [Fact]
    public async Task SendAsync_ExplainsWhenAHandlerIsNotRegistered()
    {
        var dispatcher = new RequestDispatcher(new SingleServiceProvider(null));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => dispatcher.SendAsync<AddRequest, int>(new AddRequest(1, 2)));

        Assert.Contains(nameof(AddRequest), exception.Message);
    }

    private sealed record AddRequest(int Left, int Right) : IRequest<int>;

    private sealed class AddHandler : IRequestHandler<AddRequest, int>
    {
        public Task<int> HandleAsync(AddRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(request.Left + request.Right);
    }

    private sealed class SingleServiceProvider(object? service) : IServiceProvider
    {
        public object? GetService(Type serviceType) =>
            serviceType == typeof(IRequestHandler<AddRequest, int>) ? service : null;
    }
}
