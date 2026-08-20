using System.Diagnostics;
using System.Reflection;

namespace LoomKit.Requests.Telemetry;

internal static class RequestsActivitySource
{
    private static readonly AssemblyName AssemblyName = typeof(RequestsActivitySource).Assembly.GetName();

    internal static readonly ActivitySource Source = new(
        AssemblyName.Name ?? "LoomKit.Requests",
        AssemblyName.Version?.ToString() ?? "1.0.0");
}