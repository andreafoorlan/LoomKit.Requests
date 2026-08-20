using LoomKit.Requests.Contracts;
using LoomKit.Requests.Defaults;
using Microsoft.Extensions.DependencyInjection;

namespace LoomKit.Requests.Tests.Fixtures;

internal static class TestServiceProviderFactory
{
    public static ServiceProvider Build(Action<DefaultRequestSenderOptionsBuilder>? configure = null)
    {
        var services = new ServiceCollection();

        services.AddScoped<IRequestHandler<PingRequest>, PingRequestHandler>();
        services.AddScoped<IRequestHandler<TraceRequest, List<string>>, TraceRequestHandler>();

        services.AddDefaultRequestSender(configure ?? (_ => { }));

        return services.BuildServiceProvider();
    }
}
