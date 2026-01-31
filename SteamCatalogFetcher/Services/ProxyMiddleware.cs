using System.Net;

namespace SteamCatalogFetcher.Services
{
    public class ProxyMiddleware : DelegatingHandler
    {
        private readonly ProxyRotator _proxyRotator;
        private readonly ILogger<ProxyMiddleware> _logger;
        private readonly IConfiguration _configuration;

        public ProxyMiddleware(HttpMessageHandler innerHandler, ProxyRotator proxyRotator, 
            ILogger<ProxyMiddleware> logger, IConfiguration configuration) 
            : base(innerHandler)
        {
            _proxyRotator = proxyRotator;
            _logger = logger;
            _configuration = configuration;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, 
            CancellationToken cancellationToken)
        {
            var useProxy = _configuration.GetValue<bool>("Proxy:Enabled", true);

            if (!useProxy)
            {
                _logger.LogDebug("Proxy disabled, using direct connection for {Url}", request.RequestUri);
                return await base.SendAsync(request, cancellationToken);
            }

            var proxy = _proxyRotator.GetNextProxy();
            
            if (proxy == null)
            {
                _logger.LogWarning("No available proxy, attempting direct connection for {Url}", request.RequestUri);
                return await base.SendAsync(request, cancellationToken);
            }

            try
            {
                var webProxy = new WebProxy(proxy.GetConnectionString());

                // Create a new HttpClientHandler with the proxy
                var handler = new HttpClientHandler
                {
                    Proxy = webProxy,
                    UseProxy = true
                };

                // If the base handler is HttpClientHandler, we need to replace it
                var newRequest = new HttpRequestMessage(request.Method, request.RequestUri)
                {
                    Content = request.Content
                };

                foreach (var header in request.Headers)
                {
                    newRequest.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }

                // Set up timeout
                using var httpClient = new HttpClient(handler)
                {
                    Timeout = TimeSpan.FromSeconds(_configuration.GetValue<int>("SteamApi:TimeoutSeconds", 30))
                };

                _logger.LogDebug("Using proxy {Host}:{Port} for request {Url}", 
                    proxy.Host, proxy.Port, request.RequestUri);

                var response = await httpClient.SendAsync(newRequest, cancellationToken);
                
                _proxyRotator.MarkProxySuccess(proxy);
                
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Proxy {Host}:{Port} failed for request {Url}", 
                    proxy.Host, proxy.Port, request.RequestUri);
                
                _proxyRotator.MarkProxyFailure(proxy);
                
                // Try again with another proxy if available
                var fallbackProxy = _proxyRotator.GetNextProxy();
                if (fallbackProxy != null && fallbackProxy.Id != proxy.Id)
                {
                    _logger.LogDebug("Trying fallback proxy {Host}:{Port}", fallbackProxy.Host, fallbackProxy.Port);
                    
                    try
                    {
                        var webProxy = new WebProxy(fallbackProxy.GetConnectionString());
                        var handler = new HttpClientHandler
                        {
                            Proxy = webProxy,
                            UseProxy = true
                        };

                        using var httpClient = new HttpClient(handler)
                        {
                            Timeout = TimeSpan.FromSeconds(_configuration.GetValue<int>("SteamApi:TimeoutSeconds", 30))
                        };

                        var response = await httpClient.SendAsync(request, cancellationToken);
                        
                        _proxyRotator.MarkProxySuccess(fallbackProxy);
                        
                        return response;
                    }
                    catch (Exception fallbackEx)
                    {
                        _logger.LogError(fallbackEx, "Fallback proxy {Host}:{Port} also failed", 
                            fallbackProxy.Host, fallbackProxy.Port);
                        _proxyRotator.MarkProxyFailure(fallbackProxy);
                    }
                }

                // If all proxies failed, try direct connection as last resort
                _logger.LogWarning("All proxies failed, trying direct connection for {Url}", request.RequestUri);
                return await base.SendAsync(request, cancellationToken);
            }
        }
    }
}