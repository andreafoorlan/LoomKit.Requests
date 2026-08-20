using System.Diagnostics;
using LoomKit.Requests.Abstracts;
using LoomKit.Requests.Contracts;
using LoomKit.Requests.Telemetry;
using Microsoft.Extensions.DependencyInjection;

namespace LoomKit.Requests.Defaults;

public class DefaultRequestSender : RequestSender<DefaultRequestSenderOptions>
{
    private readonly IServiceProvider _serviceProvider;

    public DefaultRequestSender(DefaultRequestSenderOptions requestSenderOptions, IServiceProvider serviceProvider) : base(requestSenderOptions)
    {
        // deps
        _serviceProvider = serviceProvider;
    }

    public override async Task SendAsync<TRequest>(TRequest request, CancellationToken cancellationToken = default)
    {
        //
        await InnerRequestSendAsync(request, cancellationToken);
    }

    public override async Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        // get request and response types
        var requestType = request.GetType();
        var responseType = typeof(TResponse);

        //
        var methodInfo = this.GetType().GetMethod(nameof(InnerRequestResponseSendAsync), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var closedMethodInfo = methodInfo!.MakeGenericMethod(requestType, responseType);

        //
        var sendTask = (Task<TResponse?>)closedMethodInfo?.Invoke(this, [request, cancellationToken])!;

        //
        var response = await sendTask;

        //
        return response!;
    }

    protected virtual async Task InnerRequestSendAsync<TRequest>(TRequest request, CancellationToken? cancellationToken = null)
        where TRequest : IRequest
    {
        // get request type
        var requestType = typeof(TRequest);

        // get request handler
        var requestHandlerClosedType = typeof(IRequestHandler<>).MakeGenericType(requestType);
        var requestHandlerClosedInstance = (IRequestHandler<TRequest>)_serviceProvider.GetRequiredService(requestHandlerClosedType);

        // create the middleware pipeline from middleware types
        var currentRequestHandler = requestHandlerClosedInstance;

        foreach (var requestMiddlewareType in _requestSenderOptions.RequestMiddlewareTypes.AsEnumerable().Reverse())
        {
            var requestMiddlewareClosedType = requestMiddlewareType.MakeGenericType(requestType);
            var requestMiddlewareClosedInstance = (IRequestHandler<TRequest>)ActivatorUtilities.CreateInstance(_serviceProvider, requestMiddlewareClosedType, currentRequestHandler);

            currentRequestHandler = requestMiddlewareClosedInstance;
        }

        using var activity = RequestsActivitySource.Source.StartActivity($"Send {requestType.Name}", ActivityKind.Internal);
        activity?.SetTag("request.type", requestType.FullName);

        try
        {
            await currentRequestHandler.HandleAsync(request);
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            activity?.AddEvent(new ActivityEvent("exception", tags: new ActivityTagsCollection
            {
                ["exception.type"] = ex.GetType().FullName!,
                ["exception.message"] = ex.Message,
                ["exception.stacktrace"] = ex.StackTrace ?? ""
            }));
            throw;
        }
    }

    protected virtual async Task<TResponse?> InnerRequestResponseSendAsync<TRequest, TResponse>(TRequest request, CancellationToken? cancellationToken = null)
        where TRequest : IRequest<TResponse>
    {
        // get request and response types
        var requestType = typeof(TRequest);
        var responseType = typeof(TResponse);

        // get request handler
        var requestHandlerClosedType = typeof(IRequestHandler<,>).MakeGenericType(requestType, responseType);
        var requestHandlerClosedInstance = (IRequestHandler<TRequest, TResponse>)_serviceProvider.GetRequiredService(requestHandlerClosedType);

        // create the middleware pipeline from middleware types
        var currentRequestHandler = requestHandlerClosedInstance;

        foreach (var requestMiddlewareType in _requestSenderOptions.RequestResponseMiddlewareTypes.AsEnumerable().Reverse())
        {
            var requestMiddlewareClosedType = requestMiddlewareType.MakeGenericType(requestType, responseType);
            var requestMiddlewareClosedInstance = (IRequestHandler<TRequest, TResponse>)ActivatorUtilities.CreateInstance(_serviceProvider, requestMiddlewareClosedType, currentRequestHandler);

            currentRequestHandler = requestMiddlewareClosedInstance;
        }

        using var activity = RequestsActivitySource.Source.StartActivity($"Send {requestType.Name}", ActivityKind.Internal);
        activity?.SetTag("request.type", requestType.FullName);
        activity?.SetTag("response.type", responseType.FullName);

        try
        {
            var response = await currentRequestHandler.HandleAsync(request);

            return response;
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            activity?.AddEvent(new ActivityEvent("exception", tags: new ActivityTagsCollection
            {
                ["exception.type"] = ex.GetType().FullName!,
                ["exception.message"] = ex.Message,
                ["exception.stacktrace"] = ex.StackTrace ?? ""
            }));
            throw;
        }
    }
}