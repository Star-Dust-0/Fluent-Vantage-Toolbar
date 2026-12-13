using System.Net.Http;

namespace FluentLegionToolbar;

/// <summary>Shared HttpClient instances with connection pooling to avoid socket exhaustion.</summary>
static class SharedHttp
{
    static readonly SocketsHttpHandler Handler = new()
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        AutomaticDecompression = System.Net.DecompressionMethods.All
    };

    public static readonly HttpClient Default = new(Handler, disposeHandler: false)
    {
        Timeout = TimeSpan.FromSeconds(20)
    };

    public static readonly HttpClient Download = new(Handler, disposeHandler: false)
    {
        Timeout = Timeout.InfiniteTimeSpan
    };

    public static string AppUserAgent =>
        "FluentVantageToolbar/" + (typeof(SharedHttp).Assembly.GetName().Version?.ToString(3) ?? "0.0.0");
}
