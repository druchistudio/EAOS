using System.Diagnostics;
using EAOS.SaaSManagement.AppConfiguration;

namespace EAOS.SaaSManagement.Host.AppConfiguration;

public sealed class HttpRequestCorrelationContext : IRequestCorrelationContext
{
    private readonly IHttpContextAccessor _http;

    public HttpRequestCorrelationContext(IHttpContextAccessor http) => _http = http;

    public string CorrelationId => _http.HttpContext?.Items["eaos.correlationId"] as string ?? "unspecified";

    public string TraceId => Activity.Current?.TraceId.ToString() ?? _http.HttpContext?.TraceIdentifier ?? "unspecified";
}
