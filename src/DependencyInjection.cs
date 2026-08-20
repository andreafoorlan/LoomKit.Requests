using LoomKit.Requests.Abstracts;
using LoomKit.Requests.Contracts;
using LoomKit.Requests.Defaults;
using Microsoft.Extensions.DependencyInjection;

namespace LoomKit.Requests;

public static class DependencyInjection
{
    public static IServiceCollection AddRequestSender<TRequestSender, TRequestSenderOptionsBuilder, TRequestSenderOptions>(this IServiceCollection services, Action<TRequestSenderOptionsBuilder> optionsBuilder)
        where TRequestSender : RequestSender<TRequestSenderOptions>
        where TRequestSenderOptionsBuilder : RequestSenderOptionsBuilder<TRequestSenderOptions>, new()
        where TRequestSenderOptions : RequestSenderOptions, new()
    {
        // create option builder
        var requestSenderOptionsBuilder = new TRequestSenderOptionsBuilder();

        // invoke build action
        optionsBuilder.Invoke(requestSenderOptionsBuilder);

        // build request options from builder
        var requestSenderOptions = requestSenderOptionsBuilder.Build();

        // define instace builder
        Func<IServiceProvider, IRequestSender> instanceBuilder = (serviceProvider) =>
        {
            return (IRequestSender)ActivatorUtilities.CreateInstance(serviceProvider, typeof(TRequestSender), requestSenderOptions);
        };

        // add request sender to DI
        _ = requestSenderOptions.ServiceLifetime switch
        {
            ServiceLifetime.Singleton => services.AddSingleton<IRequestSender>(serviceProvider => instanceBuilder(serviceProvider)),
            ServiceLifetime.Scoped => services.AddScoped<IRequestSender>(serviceProvider => instanceBuilder(serviceProvider)),
            ServiceLifetime.Transient => services.AddTransient<IRequestSender>(serviceProvider => instanceBuilder(serviceProvider)),
            _ => throw new NotImplementedException()
        };

        //
        return services;
    }

    // TODO: implement default
    public static IServiceCollection AddDefaultRequestSender(this IServiceCollection services, Action<DefaultRequestSenderOptionsBuilder> optionsBuilder)
    {
        // call generic add method
        return AddRequestSender<DefaultRequestSender, DefaultRequestSenderOptionsBuilder, DefaultRequestSenderOptions>(services, optionsBuilder);
    }
}