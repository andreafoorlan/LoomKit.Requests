using LoomKit.Requests.Defaults;
using LoomKit.Requests.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;

namespace LoomKit.Requests.Tests;

public class RequestSenderOptionsBuilderTests
{
    [Fact]
    public void UseRequestMiddleware_ThrowsArgumentNullException_WhenTypeIsNull()
    {
        var builder = new DefaultRequestSenderOptionsBuilder();

        Assert.Throws<ArgumentNullException>(() => builder.UseRequestMiddleware(null!));
    }

    [Fact]
    public void UseRequestMiddleware_ThrowsArgumentException_WhenTypeIsNotOpenGeneric()
    {
        var builder = new DefaultRequestSenderOptionsBuilder();

        Assert.Throws<ArgumentException>(() => builder.UseRequestMiddleware(typeof(FirstMiddleware<PingRequest>)));
    }

    [Fact]
    public void UseRequestMiddleware_ThrowsArgumentException_WhenTypeDoesNotImplementRequestMiddleware()
    {
        var builder = new DefaultRequestSenderOptionsBuilder();

        Assert.Throws<ArgumentException>(() => builder.UseRequestMiddleware(typeof(List<>)));
    }

    [Fact]
    public void UseRequestResponseMiddleware_ThrowsArgumentNullException_WhenTypeIsNull()
    {
        var builder = new DefaultRequestSenderOptionsBuilder();

        Assert.Throws<ArgumentNullException>(() => builder.UseRequestResponseMiddleware(null!));
    }

    [Fact]
    public void UseRequestResponseMiddleware_ThrowsArgumentException_WhenTypeDoesNotImplementRequestMiddleware()
    {
        var builder = new DefaultRequestSenderOptionsBuilder();

        Assert.Throws<ArgumentException>(() => builder.UseRequestResponseMiddleware(typeof(Dictionary<,>)));
    }

    [Fact]
    public void ClearRequestMiddlewares_RemovesPreviouslyAddedMiddlewares()
    {
        var builder = new DefaultRequestSenderOptionsBuilder()
            .UseRequestMiddleware(typeof(FirstMiddleware<>))
            .ClearRequestMiddlewares();

        var options = builder.Build();

        Assert.Empty(options.RequestMiddlewareTypes);
    }

    [Fact]
    public void Build_DefaultsToScopedServiceLifetime()
    {
        var builder = new DefaultRequestSenderOptionsBuilder();

        var options = builder.Build();

        Assert.Equal(ServiceLifetime.Scoped, options.ServiceLifetime);
    }

    [Theory]
    [InlineData(ServiceLifetime.Singleton)]
    [InlineData(ServiceLifetime.Scoped)]
    [InlineData(ServiceLifetime.Transient)]
    public void WithLifetime_OverridesServiceLifetime_OnBuiltOptions(ServiceLifetime lifetime)
    {
        var builder = new DefaultRequestSenderOptionsBuilder()
            .WithLifetime(lifetime);

        var options = builder.Build();

        Assert.Equal(lifetime, options.ServiceLifetime);
    }
}
