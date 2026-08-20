using LoomKit.Requests.Contracts;

namespace LoomKit.Requests.Abstracts;

public abstract class RequestMiddleware<TRequest> : IRequestHandler<TRequest>
    where TRequest : IRequest
{
    protected readonly IRequestHandler<TRequest> _nextHandler;

    public RequestMiddleware(IRequestHandler<TRequest> nextHandler)
    {
        // deps
        ArgumentNullException.ThrowIfNull(nextHandler);
        _nextHandler = nextHandler;
    }

    public abstract Task HandleAsync(TRequest request, CancellationToken cancellationToken = default);
}

public abstract class RequestMiddleware<TRequest, TResponse> : IRequestHandler<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    protected readonly IRequestHandler<TRequest, TResponse> _nextHandler;

    public RequestMiddleware(IRequestHandler<TRequest, TResponse> nextHandler)
    {
        // deps
        ArgumentNullException.ThrowIfNull(nextHandler);
        _nextHandler = nextHandler;
    }

    public abstract Task<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken = default);
}