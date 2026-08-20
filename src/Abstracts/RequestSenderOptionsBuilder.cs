using System.Collections.Immutable;
using Microsoft.Extensions.DependencyInjection;

namespace LoomKit.Requests.Abstracts;

public abstract class RequestSenderOptionsBuilder<TRequestSenderOptions>
    where TRequestSenderOptions : RequestSenderOptions, new()
{
    private ServiceLifetime _serviceLifeTime = ServiceLifetime.Scoped;
    private readonly LinkedList<Type> _requestMiddlewareTypes;
    private readonly LinkedList<Type> _requestResponseMiddlewareTypes;

    public RequestSenderOptionsBuilder()
    {
        // inits
        _requestMiddlewareTypes = new LinkedList<Type>();
        _requestResponseMiddlewareTypes = new LinkedList<Type>();
    }

    public RequestSenderOptionsBuilder<TRequestSenderOptions> WithLifetime(ServiceLifetime serviceLifetime)
    {
        _serviceLifeTime = serviceLifetime;

        return this;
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

        // check if middlewareType derives from RequestMiddleware<>
        if (!DerivesFromOpenGeneric(requestMiddlewareType, typeof(RequestMiddleware<>)))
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

        // check if middlewareType derives from RequestMiddleware<,>
        if (!DerivesFromOpenGeneric(requestResponseMiddlewareType, typeof(RequestMiddleware<,>)))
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
            ServiceLifetime = _serviceLifeTime,
            RequestMiddlewareTypes = _requestMiddlewareTypes.ToImmutableList(),
            RequestResponseMiddlewareTypes = _requestResponseMiddlewareTypes.ToImmutableList()
        };
    }

    // Walks the base-type chain (not GetInterfaces(), since RequestMiddleware<> and
    // RequestMiddleware<,> are abstract classes, not interfaces) looking for a base type
    // closing the given open generic definition.
    private static bool DerivesFromOpenGeneric(Type type, Type openGenericBaseType)
    {
        for (var currentBaseType = type.BaseType; currentBaseType is not null; currentBaseType = currentBaseType.BaseType)
        {
            if (currentBaseType.IsGenericType && currentBaseType.GetGenericTypeDefinition() == openGenericBaseType)
                return true;
        }

        return false;
    }
}