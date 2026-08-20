using LoomKit.Requests.Abstracts;
using LoomKit.Requests.Contracts;

namespace LoomKit.Requests.Tests.Fixtures;

public sealed class PingRequest : IRequest
{
    public List<string> Trace { get; } = [];

    public CancellationToken ObservedToken { get; set; }
}

public sealed class PingRequestHandler : IRequestHandler<PingRequest>
{
    public Task HandleAsync(PingRequest request, CancellationToken cancellationToken = default)
    {
        request.Trace.Add("handler");
        request.ObservedToken = cancellationToken;

        return Task.CompletedTask;
    }
}

public sealed class FirstMiddleware<TRequest> : RequestMiddleware<TRequest>
    where TRequest : IRequest
{
    public FirstMiddleware(IRequestHandler<TRequest> nextHandler) : base(nextHandler) { }

    public override async Task HandleAsync(TRequest request, CancellationToken cancellationToken = default)
    {
        if (request is PingRequest ping) ping.Trace.Add("first:before");

        await _nextHandler.HandleAsync(request, cancellationToken);

        if (request is PingRequest pingAfter) pingAfter.Trace.Add("first:after");
    }
}

public sealed class SecondMiddleware<TRequest> : RequestMiddleware<TRequest>
    where TRequest : IRequest
{
    public SecondMiddleware(IRequestHandler<TRequest> nextHandler) : base(nextHandler) { }

    public override async Task HandleAsync(TRequest request, CancellationToken cancellationToken = default)
    {
        if (request is PingRequest ping) ping.Trace.Add("second:before");

        await _nextHandler.HandleAsync(request, cancellationToken);

        if (request is PingRequest pingAfter) pingAfter.Trace.Add("second:after");
    }
}
