using LoomKit.Requests.Contracts;

namespace LoomKit.Requests.Abstracts;

public abstract class RequestSender<TRequestSenderOptions> : IRequestSender
    where TRequestSenderOptions : RequestSenderOptions
{
    protected readonly TRequestSenderOptions _requestSenderOptions;

    public RequestSender(TRequestSenderOptions requestSenderOptions)
    {
        // deps
        ArgumentNullException.ThrowIfNull(requestSenderOptions);
        _requestSenderOptions = requestSenderOptions;
    }

    public abstract Task SendAsync<TRequest>(TRequest request, CancellationToken cancellationToken = default) 
        where TRequest : IRequest;
        
    public abstract Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);
}