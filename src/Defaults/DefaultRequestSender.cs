using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using LoomKit.Requests.Abstracts;
using LoomKit.Requests.Contracts;
using LoomKit.Requests.Telemetry;
using Microsoft.Extensions.DependencyInjection;

namespace LoomKit.Requests.Defaults;

public class DefaultRequestSender : RequestSender<DefaultRequestSenderOptions>
{
    // Pipeline "plans" (which handler/middleware types to close and how to build them) only
    // depend on the request/response types and on the options instance, never on a specific
    // request value, so they can be computed once and reused for every SendAsync call instead
    // of re-running reflection (GetMethod/MakeGenericType/MakeGenericMethod) each time.
    // Keyed on the options instance (reference equality) rather than globally, so two
    // differently configured senders of this same concrete type don't share a cache entry.
    private static readonly ConcurrentDictionary<(RequestSenderOptions Options, Type RequestType), RequestPlan> _requestPlanCache = new();
    private static readonly ConcurrentDictionary<(RequestSenderOptions Options, Type RequestType, Type ResponseType), RequestResponsePlan> _requestResponsePlanCache = new();
    private static readonly ConcurrentDictionary<(Type RequestType, Type ResponseType), MethodInfo> _innerRequestResponseSendAsyncMethodCache = new();

    private static readonly MethodInfo _innerRequestResponseSendAsyncDefinition =
        typeof(DefaultRequestSender).GetMethod(nameof(InnerRequestResponseSendAsync), BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new InvalidOperationException($"Could not locate method {nameof(InnerRequestResponseSendAsync)}.");

    private readonly IServiceProvider _serviceProvider;

    public DefaultRequestSender(DefaultRequestSenderOptions requestSenderOptions, IServiceProvider serviceProvider) : base(requestSenderOptions)
    {
        // deps
        ArgumentNullException.ThrowIfNull(serviceProvider);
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

        // the sender only knows TResponse at compile time, not the concrete TRequest, so we
        // still need a reflection call here - but the closed MethodInfo itself is cached so we
        // pay MakeGenericMethod's cost once per (requestType, responseType) pair, not per call.
        var closedMethodInfo = _innerRequestResponseSendAsyncMethodCache.GetOrAdd(
            (requestType, responseType),
            static (key, definition) => definition.MakeGenericMethod(key.RequestType, key.ResponseType),
            _innerRequestResponseSendAsyncDefinition);

        //
        var sendTask = (Task<TResponse?>)closedMethodInfo.Invoke(this, [request, cancellationToken])!;

        //
        var response = await sendTask;

        //
        return response!;
    }

    protected virtual async Task InnerRequestSendAsync<TRequest>(TRequest request, CancellationToken cancellationToken = default)
        where TRequest : IRequest
    {
        // get request type
        var requestType = typeof(TRequest);

        // get (or build once) the plan describing which handler/middleware types to close and how to construct them
        var plan = _requestPlanCache.GetOrAdd((_requestSenderOptions, requestType), static key =>
        {
            // build concrete handler type
            var (options, requestType) = key;
            var handlerType = typeof(IRequestHandler<>).MakeGenericType(requestType);

            // built in reverse so the first-registered middleware ends up outermost (executes first)
            var middlewareFactories = options.RequestMiddlewareTypes
                .Reverse()
                .Select(middlewareType => ActivatorUtilities.CreateFactory(middlewareType.MakeGenericType(requestType), [handlerType]))
                .ToArray();

            return new RequestPlan(handlerType, middlewareFactories);
        });

        // get request handler instance
        var requestHandlerClosedInstance = (IRequestHandler<TRequest>)_serviceProvider.GetRequiredService(plan.HandlerType);

        // create the middleware pipeline from the cached factories
        var currentHandler = requestHandlerClosedInstance;
        var handlerType = requestHandlerClosedInstance!.GetType();

        // 
        using var sendActivity = RequestsActivitySource.Source.StartActivity($"request.send {requestType.Name}", ActivityKind.Internal);
        sendActivity?.SetTag("request.type", requestType.FullName);
        sendActivity?.SetTag("handler.type", handlerType.FullName);

        foreach (var middlewareFactory in plan.MiddlewareFactories)
        {
            currentHandler = (IRequestHandler<TRequest>)middlewareFactory(_serviceProvider, [currentHandler]);
        }

        try
        {
            await currentHandler.HandleAsync(request, cancellationToken);
        }
        catch (Exception exception)
        {
            RecordException(sendActivity, exception);
            throw;
        }
    }

    protected virtual async Task<TResponse?> InnerRequestResponseSendAsync<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken = default)
        where TRequest : IRequest<TResponse>
    {
        // get request and response types
        var requestType = typeof(TRequest);
        var responseType = typeof(TResponse);

        // get (or build once) the plan describing which handler/middleware types to close and how to construct them
        var plan = _requestResponsePlanCache.GetOrAdd((_requestSenderOptions, requestType, responseType), static key =>
        {
            var (options, reqType, respType) = key;
            var handlerType = typeof(IRequestHandler<,>).MakeGenericType(reqType, respType);

            // built in reverse so the first-registered middleware ends up outermost (executes first)
            var middlewareFactories = options.RequestResponseMiddlewareTypes
                .Reverse()
                .Select(middlewareType => ActivatorUtilities.CreateFactory(middlewareType.MakeGenericType(reqType, respType), [handlerType]))
                .ToArray();

            return new RequestResponsePlan(handlerType, middlewareFactories);
        });

        // get request handler
        var requestHandlerClosedInstance = (IRequestHandler<TRequest, TResponse>)_serviceProvider.GetRequiredService(plan.HandlerType);

        // create the middleware pipeline from the cached factories
        var currentHandler = requestHandlerClosedInstance;
        var handlerType = requestHandlerClosedInstance!.GetType();

        foreach (var middlewareFactory in plan.MiddlewareFactories)
        {
            currentHandler = (IRequestHandler<TRequest, TResponse>)middlewareFactory(_serviceProvider, [currentHandler]);
        }

        using var sendActivity = RequestsActivitySource.Source.StartActivity($"request.send {requestType.Name}", ActivityKind.Internal);
        sendActivity?.SetTag("request.type", requestType.FullName);
        sendActivity?.SetTag("response.type", responseType.FullName);
        sendActivity?.SetTag("handler.type", handlerType.FullName);

        try
        {
            return await currentHandler.HandleAsync(request, cancellationToken);
        }
        catch (Exception ex)
        {
            RecordException(sendActivity, ex);
            throw;
        }
    }

    // Records the exception on the Activity using the framework's own OpenTelemetry-conformant
    // helper instead of hand-building tags. Note for consumers: this attaches the full exception
    // (including its Message and stack trace) to the Activity, so it will flow to whatever
    // tracing backend/exporter is configured - avoid throwing exceptions that carry secrets or
    // PII in their Message from request handlers if that telemetry pipeline isn't access-controlled
    // the same way your application logs are.
    private static void RecordException(Activity? activity, Exception exception)
    {
        if (activity is null)
            return;

        activity.SetStatus(ActivityStatusCode.Error, exception.Message);
        activity.AddException(exception);
    }


    private sealed record RequestPlan(Type HandlerType, ObjectFactory[] MiddlewareFactories);

    private sealed record RequestResponsePlan(Type HandlerType, ObjectFactory[] MiddlewareFactories);
}
