using Microsoft.Extensions.DependencyInjection;

namespace LoomKit.Requests.Abstracts;

public abstract class RequestSenderOptions
{
    /*
    * The lifetime of the RequestSender service in the DI
    */
    public ServiceLifetime ServiceLifetime { get; init; } = ServiceLifetime.Singleton;

    /*
    * Read-Only lists of middlewares executed on each request, can be modified earlier using builder
    */
    public IReadOnlyList<Type> RequestMiddlewareTypes { get; init; } = [];
    public IReadOnlyList<Type> RequestResponseMiddlewareTypes { get; init; } = [];
}