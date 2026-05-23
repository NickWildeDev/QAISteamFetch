using Microsoft.Extensions.Logging;
using SteamCatalogFetcher.Models;

namespace SteamCatalogFetcher.Services.Proxy
{
    public class ProxyMiddleware : DelegatingHandler
    {
        private readonly ILogger<ProxyMiddleware> _logger;
        private readonly IProxyRotator _proxyRotator;

        public ProxyMiddleware(HttpMessageHandler innerHandler, ILogger<ProxyMiddleware> logger, IProxyRotator proxyRotator)
            : base(innerHandler)
        {
            _logger = logger;
            _proxyRotator = proxyRotator;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var originalProxy = GetProxyFromHandler();
            var proxy = await _proxyRotator.SelectProxyAsync();
            
            // If we have a proxy, configure the handler to use it
            if (proxy != null)
            {
                var handler = GetOrCreateHttpClientHandler();
                
                if (handler != null)
                {
                    var webProxy = new WebProxy();
                    
                    if (proxy.Protocol?.ToLower().Contains("socks") == true)
                    {
                        // For simplicity, treating as HTTP proxy
                        webProxy.Address = new Uri($"{proxy.Protocol.ToLower()}://{proxy.Host}:{proxy.Port}");
                    }
                    else
                    {
                        webProxy.Address = new Uri($"http://{proxy.Host}:{proxy.Port}");
                    }
                    
                    if (!string.IsNullOrEmpty(proxy.Username) && !string.IsNullOrEmpty(proxy.Password))
                    {
                        webProxy.Credentials = new NetworkCredential(proxy.Username, proxy.Password);
                    }
                    
                    handler.Proxy = webProxy;
                    
                    _logger.LogDebug("Using proxy {host}:{port} for request to {url}", proxy.Host, proxy.Port, request.RequestUri);
                }
            }
            else
            {
                // Use direct connection, reset proxy if previously set
                var handler = GetOrCreateHttpClientHandler();
                if (handler != null)
                {
                    handler.Proxy = null;
                    _logger.LogDebug("Using direct connection for request to {url}", request.RequestUri);
                }
            }

            try
            {
                var response = await base.SendAsync(request, cancellationToken);
                
                // Mark proxy success if we used one
                if (proxy != null)
                {
                    await _proxyRotator.NotifyProxySuccessAsync(proxy.Id);
                }
                
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Request failed with proxy {host}:{port}", proxy?.Host, proxy?.Port);
                
                // Mark proxy failure if we used one
                if (proxy != null)
                {
                    await _proxyRotator.NotifyProxyFailureAsync(proxy.Id);
                }
                
                throw;
            }
        }

        private HttpClientHandler? GetOrCreateHttpClientHandler()
        {
            var currentHandler = InnerHandler;
            while (currentHandler != null)
            {
                if (currentHandler is HttpClientHandler httpClientHandler)
                {
                    return httpClientHandler;
                }
                
                currentHandler = currentHandler.InnerHandler;
            }
            
            return null;
        }

        private WebProxy? GetProxyFromHandler()
        {
            var handler = GetOrCreateHttpClientHandler();
            return handler?.Proxy as WebProxy;
        }
    }
}