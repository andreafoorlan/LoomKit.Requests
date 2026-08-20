using LoomKit.Requests.Abstracts;
using LoomKit.Requests.Contracts;

namespace LoomKit.Requests.Tests.Fixtures;

public sealed class TraceRequest : IRequest<List<string>>
{
    public List<string> Trace { get; } = [];

    public CancellationToken ObservedToken { get; set; }
}

public sealed class TraceRequestHandler : IRequestHandler<TraceRequest, List<string>>
{
    public Task<List<string>> HandleAsync(TraceRequest request, CancellationToken cancellationToken = default)
    {
        request.Trace.Add("handler");
        request.ObservedToken = cancellationToken;

        return Task.FromResult(request.Trace);
    }
}

public sealed class FirstResponseMiddleware<TRequest, TResponse> : RequestMiddleware<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public FirstResponseMiddleware(IRequestHandler<TRequest, TResponse> nextHandler) : base(nextHandler) { }

    public override async Task<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken = default)
    {
        if (request is TraceRequest trace) trace.Trace.Add("first:before");

        var response = await _nextHandler.HandleAsync(request, cancellationToken);

        if (request is TraceRequest traceAfter) traceAfter.Trace.Add("first:after");

        return response;
    }
}

public sealed class SecondResponseMiddleware<TRequest, TResponse> : RequestMiddleware<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public SecondResponseMiddleware(IRequestHandler<TRequest, TResponse> nextHandler) : base(nextHandler) { }

    public override async Task<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken = default)
    {
        if (request is TraceRequest trace) trace.Trace.Add("second:before");

        var response = await _nextHandler.HandleAsync(request, cancellationToken);

        if (request is TraceRequest traceAfter) traceAfter.Trace.Add("second:after");

        return response;
    }
}
