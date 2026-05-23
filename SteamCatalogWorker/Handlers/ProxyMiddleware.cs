using System.Net;
using SteamCatalogWorker.Models;

namespace SteamCatalogWorker.Handlers;

public class ProxyMiddleware : DelegatingHandler
{
    private readonly ProxyInfo? _proxy;
    private readonly ILogger<ProxyMiddleware> _logger;

    public ProxyMiddleware(ProxyInfo? proxy, ILogger<ProxyMiddleware> logger)
    {
        _proxy = proxy;
        _logger = logger;

        if (_proxy != null)
        {
            var webProxy = CreateWebProxy(_proxy);
            InnerHandler = new HttpClientHandler
            {
                Proxy = webProxy,
                UseProxy = true
            };
        }
        else
        {
            InnerHandler = new HttpClientHandler();
        }
    }

    private static WebProxy CreateWebProxy(ProxyInfo proxy)
    {
        var address = $"{proxy.Protocol}://{proxy.Host}:{proxy.Port}";
        var webProxy = new WebProxy(address, false);

        if (!string.IsNullOrEmpty(proxy.Username) && !string.IsNullOrEmpty(proxy.Password))
        {
            webProxy.Credentials = new NetworkCredential(proxy.Username, proxy.Password);
        }

        return webProxy;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (_proxy != null)
        {
            _logger.LogDebug("Using proxy {Host}:{Port} for {Method} {Uri}", 
                _proxy.Host, _proxy.Port, request.Method, request.RequestUri);
        }

        try
        {
            var response = await base.SendAsync(request, cancellationToken);
            
            if (_proxy != null)
            {
                // Mark success will be called by the caller based on response status
            }
            
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Request failed through proxy {Host}:{Port}", 
                _proxy?.Host ?? "direct", _proxy?.Port ?? 0);
            throw;
        }
    }
}
