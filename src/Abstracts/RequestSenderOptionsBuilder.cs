using System.Collections.Immutable;
using Microsoft.Extensions.DependencyInjection;

namespace LoomKit.Requests.Abstracts;

public abstract class RequestSenderOptionsBuilder<TRequestSenderOptions>
    where TRequestSenderOptions : RequestSenderOptions, new()
{
    private readonly LinkedList<Type> _requestMiddlewareTypes;
    private readonly LinkedList<Type> _requestResponseMiddlewareTypes;

    public RequestSenderOptionsBuilder()
    {
        // inits
        _requestMiddlewareTypes = new LinkedList<Type>();
        _requestResponseMiddlewareTypes = new LinkedList<Type>();
    }

    public RequestSenderOptionsBuilder<TRequestSenderOptions> ClearRequestMiddlewares()
    {
        // clear
        _requestMiddlewareTypes.Clear();

        // 
        return this;
    }

    public RequestSenderOptionsBuilder<TRequestSenderOptions> ClearRequestResponseMiddlewares()
    {
        // clear
        _requestResponseMiddlewareTypes.Clear();

        //
        return this;
    }

    public RequestSenderOptionsBuilder<TRequestSenderOptions> UseRequestMiddleware(Type requestMiddlewareType)
    {
        // check type is null
        if (requestMiddlewareType is null)
            throw new ArgumentNullException(nameof(requestMiddlewareType));

        // check if middlewareType is open generic type
        if (!requestMiddlewareType.IsGenericTypeDefinition)
        {
            throw new ArgumentException("Middleware type must be an open generic type", nameof(requestMiddlewareType));
        }

        // check if middlewareType implements JobMiddleware<>
        var implements = requestMiddlewareType
            .GetInterfaces()
            .Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(RequestMiddleware<>));

        if (!implements)
            throw new ArgumentException("Middleware type must implement RequestMiddleware<>", nameof(requestMiddlewareType));

        // add as last to list
        _requestMiddlewareTypes.AddLast(requestMiddlewareType);

        //
        return this;
    }

    public RequestSenderOptionsBuilder<TRequestSenderOptions> UseRequestResponseMiddleware(Type requestResponseMiddlewareType)
    {
        // check type is null
        if (requestResponseMiddlewareType is null)
            throw new ArgumentNullException(nameof(requestResponseMiddlewareType));

        // check if middlewareType is open generic type
        if (!requestResponseMiddlewareType.IsGenericTypeDefinition)
        {
            throw new ArgumentException("Middleware type must be an open generic type", nameof(requestResponseMiddlewareType));
        }

        // check if middlewareType implements JobMiddleware<>
        var baseTypes = new List<Type>();

        var currentBaseType = requestResponseMiddlewareType;

        while (currentBaseType.BaseType is not null)
        {
            // add to list
            baseTypes.Add(currentBaseType.BaseType);

            // move to next
            currentBaseType = currentBaseType.BaseType;
        }

        var isValidMiddleware = baseTypes
            .Any(bt => bt.IsGenericType && bt.GetGenericTypeDefinition() == typeof(RequestMiddleware<,>));


        if (!isValidMiddleware)
            throw new ArgumentException("Middleware type must implement RequestMiddleware<,>", nameof(requestResponseMiddlewareType));

        // add as last to list
        _requestResponseMiddlewareTypes.AddLast(requestResponseMiddlewareType);

        //
        return this;
    }

    public virtual RequestSenderOptions Build()
    {
        //
        return new TRequestSenderOptions()
        {
            ServiceLifetime = ServiceLifetime.Scoped,
            RequestMiddlewareTypes = _requestMiddlewareTypes.ToImmutableList(),
            RequestResponseMiddlewareTypes = _requestResponseMiddlewareTypes.ToImmutableList()
        };
    }
}