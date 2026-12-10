using Microsoft.AspNetCore.Components;

namespace WebBlazor.Client.Services
{
    /// <summary>
    /// WASM 在浏览器中运行时，确保相对 API 路径使用当前页面 origin，而不是 file:///。
    /// </summary>
    public class BrowserOriginHandler : DelegatingHandler
    {
        private readonly NavigationManager _navigationManager;

        public BrowserOriginHandler(NavigationManager navigationManager)
        {
            _navigationManager = navigationManager;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var origin = new Uri(_navigationManager.BaseUri);

            if (request.RequestUri == null)
                return base.SendAsync(request, cancellationToken);

            if (!request.RequestUri.IsAbsoluteUri)
            {
                request.RequestUri = new Uri(origin, request.RequestUri.ToString().TrimStart('/'));
            }
            else if (request.RequestUri.Scheme == Uri.UriSchemeFile)
            {
                request.RequestUri = new Uri(origin, request.RequestUri.AbsolutePath.TrimStart('/'));
            }

            return base.SendAsync(request, cancellationToken);
        }
    }
}
