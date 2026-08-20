using System.Reflection;
using LoomKit.Requests.Abstracts;
using LoomKit.Requests.Contracts;
using LoomKit.Requests.Defaults;
using Microsoft.Extensions.DependencyInjection;

namespace LoomKit.Requests;

public static class DependencyInjection
{
    private static readonly Type[] _requestHandlerOpenGenericTypes = [typeof(IRequestHandler<>), typeof(IRequestHandler<,>)];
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

    public static IServiceCollection AddDefaultRequestSender(this IServiceCollection services, Action<DefaultRequestSenderOptionsBuilder> optionsBuilder)
    {
        // call generic add method
        return AddRequestSender<DefaultRequestSender, DefaultRequestSenderOptionsBuilder, DefaultRequestSenderOptions>(services, optionsBuilder);
    }

    // convenience overload, defaults to the same lifetime RequestSenderOptions defaults to
    public static IServiceCollection AddRequestHandlersFromAssemblies(this IServiceCollection services, params Assembly[] assemblies)
    {
        return AddRequestHandlersFromAssemblies(services, ServiceLifetime.Scoped, assemblies);
    }

    // Scans the given assemblies for concrete, closed IRequestHandler<>/IRequestHandler<,> implementations
    // and registers each one against the interface(s) it implements. Open-generic handlers (rare) are not
    // discovered - register those manually with services.AddScoped(typeof(IRequestHandler<>), typeof(MyHandler<>)).
    public static IServiceCollection AddRequestHandlersFromAssemblies(this IServiceCollection services, ServiceLifetime lifetime, params Assembly[] assemblies)
    {
        // check args
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(assemblies);

        foreach (var assembly in assemblies)
            ArgumentNullException.ThrowIfNull(assembly, nameof(assemblies));

        // track (interface, implementation) pairs already registered so overlapping assemblies,
        // or calling this method more than once against the same IServiceCollection, don't produce
        // duplicate registrations - seeded from what's already in `services` (including registrations
        // from an earlier call to this method, or a handler registered manually beforehand)
        var registered = new HashSet<(Type HandlerInterface, Type ImplementationType)>(
            services
                .Where(d => d.ImplementationType is not null)
                .Select(d => (d.ServiceType, d.ImplementationType!)));

        foreach (var assembly in assemblies)
        {
            foreach (var type in GetLoadableTypes(assembly))
            {
                // only concrete, closed classes can be instantiated as-is; open-generic handlers are out of scope here
                if (!type.IsClass || type.IsAbstract || type.IsGenericTypeDefinition)
                    continue;

                foreach (var handlerInterface in GetClosedRequestHandlerInterfaces(type))
                {
                    if (registered.Add((handlerInterface, type)))
                    {
                        services.Add(ServiceDescriptor.Describe(handlerInterface, type, lifetime));
                    }
                }
            }
        }

        //
        return services;
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            // some types in the assembly could not be loaded (e.g. missing dependency) - use the ones that could
            return ex.Types.Where(t => t is not null)!;
        }
    }

    private static IEnumerable<Type> GetClosedRequestHandlerInterfaces(Type type)
    {
        return type
            .GetInterfaces()
            .Where(i => i.IsGenericType && _requestHandlerOpenGenericTypes.Contains(i.GetGenericTypeDefinition()));
    }
}