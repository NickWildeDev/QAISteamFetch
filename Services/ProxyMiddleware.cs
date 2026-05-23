using System.Net;
using Serilog;

namespace SteamCatalogFetcher.Services
{
    public class ProxyMiddleware : DelegatingHandler
    {
        private readonly IProxyRotator _proxyRotator;
        private readonly ILogger _logger;

        public ProxyMiddleware(IProxyRotator proxyRotator, ILogger logger, HttpMessageHandler? innerHandler = null) 
            : base(innerHandler ?? new HttpClientHandler())
        {
            _proxyRotator = proxyRotator;
            _logger = logger;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var proxy = _proxyRotator.GetNextProxy();
            
            if (proxy != null)
            {
                var httpClientHandler = InnerHandler as HttpClientHandler;
                
                if (httpClientHandler != null)
                {
                    // Configure proxy
                    var webProxy = new WebProxy($"http://{proxy.Host}:{proxy.Port}");
                    
                    if (!string.IsNullOrEmpty(proxy.Username) && !string.IsNullOrEmpty(proxy.Password))
                    {
                        webProxy.Credentials = new NetworkCredential(proxy.Username, proxy.Password);
                    }
                    
                    httpClientHandler.Proxy = webProxy;
                    httpClientHandler.UseProxy = true;
                    
                    _logger.Debug("Using proxy: {Host}:{Port} for request to {Uri}", 
                        proxy.Host, proxy.Port, request.RequestUri?.ToString());
                }
            }
            else
            {
                _logger.Warning("No proxy available, using direct connection for {Uri}", request.RequestUri?.ToString());
            }

            HttpResponseMessage response;
            try
            {
                response = await base.SendAsync(request, cancellationToken);
                
                if (proxy != null)
                {
                    _proxyRotator.MarkProxySuccess(proxy);
                }
                
                return response;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error occurred during HTTP request with proxy");
                
                if (proxy != null)
                {
                    _proxyRotator.MarkProxyFailure(proxy);
                }
                
                throw;
            }
        }
    }
}