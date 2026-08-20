using LoomKit.Requests.Contracts;
using LoomKit.Requests.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;

namespace LoomKit.Requests.Tests;

public class DependencyInjectionTests
{
    [Fact]
    public async Task AddRequestHandlersFromAssemblies_RegistersHandlers_ResolvableEndToEnd()
    {
        var services = new ServiceCollection();
        services.AddRequestHandlersFromAssemblies(ServiceLifetime.Scoped, typeof(PingRequestHandler).Assembly);
        services.AddDefaultRequestSender(_ => { });

        using var provider = services.BuildServiceProvider();
        var sender = provider.GetRequiredService<IRequestSender>();

        var ping = new PingRequest();
        await sender.SendAsync(ping);
        Assert.Equal(["handler"], ping.Trace);

        var trace = new TraceRequest();
        var response = await sender.SendAsync(trace);
        Assert.Same(trace.Trace, response);
    }

    [Fact]
    public void AddRequestHandlersFromAssemblies_DoesNotRegister_OpenGenericMiddlewareClasses()
    {
        var services = new ServiceCollection();
        services.AddRequestHandlersFromAssemblies(ServiceLifetime.Scoped, typeof(PingRequestHandler).Assembly);

        // FirstMiddleware<>/SecondMiddleware<> also implement IRequestHandler<TRequest>, but as open
        // generics they must never be picked up by the scan and registered as if they were handlers.
        Assert.DoesNotContain(services, d => d.ImplementationType == typeof(FirstMiddleware<>));
        Assert.DoesNotContain(services, d => d.ImplementationType == typeof(SecondMiddleware<>));
    }

    [Fact]
    public void AddRequestHandlersFromAssemblies_DoesNotDuplicate_WhenCalledTwiceOrGivenOverlappingAssemblies()
    {
        var services = new ServiceCollection();
        var assembly = typeof(PingRequestHandler).Assembly;

        services.AddRequestHandlersFromAssemblies(ServiceLifetime.Scoped, assembly, assembly);
        services.AddRequestHandlersFromAssemblies(ServiceLifetime.Scoped, assembly);

        var pingRegistrations = services.Count(d => d.ServiceType == typeof(IRequestHandler<PingRequest>) && d.ImplementationType == typeof(PingRequestHandler));

        Assert.Equal(1, pingRegistrations);
    }

    [Fact]
    public void AddRequestHandlersFromAssemblies_RespectsRequestedServiceLifetime()
    {
        var services = new ServiceCollection();
        services.AddRequestHandlersFromAssemblies(ServiceLifetime.Singleton, typeof(PingRequestHandler).Assembly);

        var descriptor = services.Single(d => d.ServiceType == typeof(IRequestHandler<PingRequest>));

        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }

    [Fact]
    public void AddRequestHandlersFromAssemblies_ThrowsArgumentNullException_WhenAssembliesIsNull()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentNullException>(() => services.AddRequestHandlersFromAssemblies(ServiceLifetime.Scoped, (System.Reflection.Assembly[])null!));
    }
}
