using LoomKit.Requests.Contracts;
using LoomKit.Requests.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;

namespace LoomKit.Requests.Tests;

public class DefaultRequestSenderTests
{
    [Fact]
    public async Task SendAsync_PropagatesCancellationToken_ToHandler()
    {
        using var provider = TestServiceProviderFactory.Build();
        var sender = provider.GetRequiredService<IRequestSender>();

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var request = new PingRequest();
        await sender.SendAsync(request, cts.Token);

        Assert.True(request.ObservedToken.IsCancellationRequested);
    }

    [Fact]
    public async Task SendAsync_WithResponse_PropagatesCancellationToken_ToHandler()
    {
        using var provider = TestServiceProviderFactory.Build();
        var sender = provider.GetRequiredService<IRequestSender>();

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var request = new TraceRequest();
        await sender.SendAsync(request, cts.Token);

        Assert.True(request.ObservedToken.IsCancellationRequested);
    }

    [Fact]
    public async Task SendAsync_ExecutesRequestMiddleware_InRegistrationOrder()
    {
        using var provider = TestServiceProviderFactory.Build(builder => builder
            .UseRequestMiddleware(typeof(FirstMiddleware<>))
            .UseRequestMiddleware(typeof(SecondMiddleware<>)));
        var sender = provider.GetRequiredService<IRequestSender>();

        var request = new PingRequest();
        await sender.SendAsync(request);

        Assert.Equal(
            ["first:before", "second:before", "handler", "second:after", "first:after"],
            request.Trace);
    }

    [Fact]
    public async Task SendAsync_WithResponse_ExecutesMiddleware_InRegistrationOrder_AndReturnsResponse()
    {
        using var provider = TestServiceProviderFactory.Build(builder => builder
            .UseRequestResponseMiddleware(typeof(FirstResponseMiddleware<,>))
            .UseRequestResponseMiddleware(typeof(SecondResponseMiddleware<,>)));
        var sender = provider.GetRequiredService<IRequestSender>();

        var request = new TraceRequest();
        var response = await sender.SendAsync(request);

        var expectedTrace = new[] { "first:before", "second:before", "handler", "second:after", "first:after" };
        Assert.Equal(expectedTrace, request.Trace);
        Assert.Same(request.Trace, response);
    }

    [Fact]
    public async Task SendAsync_ReusesCachedPipelinePlan_AcrossMultipleIndependentCalls()
    {
        using var provider = TestServiceProviderFactory.Build(builder => builder
            .UseRequestMiddleware(typeof(FirstMiddleware<>)));
        var sender = provider.GetRequiredService<IRequestSender>();

        var first = new PingRequest();
        var second = new PingRequest();

        await sender.SendAsync(first);
        await sender.SendAsync(second);

        Assert.Equal(["first:before", "handler", "first:after"], first.Trace);
        Assert.Equal(["first:before", "handler", "first:after"], second.Trace);
    }
}
